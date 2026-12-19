using System.Data;
using Npgsql;

namespace Experiment.Postgres
{
    public enum BookingResult
    {
        BOOKED = 0,
        SOLD,
    }

    public record BookingOutcome(BookingResult Result, int Attempts);

    public class DmlConcurrency(NpgsqlDataSource dataSource)
    {
        public const int MaxRetries = 5;

        private static class Sql
        {
            public const string AvailableSeats = """
                select v.capacity - coalesce((select sum(seats) from stagepass.booking where eventid = $1), 0)
                from stagepass.event e
                join stagepass.venue v using (venueid)
                where e.eventid = $1
                """;

            public const string InsertBooking = """
                insert into stagepass.booking (eventid, userid, seats) values ($1, $2, $3)
                """;

            public const string BookedTotals = """
                select coalesce(sum(seats), 0), count(*) from stagepass.booking where eventid = $1
                """;

            public const string TestUsers = """
                select userid from stagepass.users order by userid limit $1
                """;

            // venueid has no identity, so take the next free id
            public const string InsertTestVenue = """
                insert into stagepass.venue (venueid, name, city, capacity, opened)
                select coalesce(max(venueid), 0) + 1, 'm6 retry test', 'test', $1, 2000 from stagepass.venue
                returning venueid
                """;

            public const string InsertTestEvent = """
                insert into stagepass.event (venueid, organizer, title, starts_at)
                values ($1, $2, 'm6 retry test', now() + interval '30 days')
                returning eventid
                """;
        }

        /// <summary>
        /// One booking attempt at Serializable. Throws PostgresException with
        /// SqlState 40001 (from the insert or from commit) on a serialization
        /// failure; the caller is expected to retry.
        /// </summary>
        public async Task<BookingResult> BookOnce(long eventId, long userId, int seats)
        {
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var transaction = await connection.BeginTransactionAsync(
                IsolationLevel.Serializable
            );

            // Read on the same transaction so SSI tracks it as a dependency.
            await using var read = Command(Sql.AvailableSeats, connection, transaction, eventId);
            var available =
                await read.ExecuteScalarAsync() as long?
                ?? throw new InvalidOperationException($"event {eventId} not found");

            if (available < seats)
            {
                await transaction.RollbackAsync();
                return BookingResult.SOLD;
            }

            await using var insert = Command(
                Sql.InsertBooking,
                connection,
                transaction,
                eventId,
                userId,
                seats
            );
            await insert.ExecuteNonQueryAsync();

            await transaction.CommitAsync(); // 40001 can surface here too
            return BookingResult.BOOKED;
        }

        /// <summary>
        /// Calls BookOnce and retries on serialization failure (40001) up to
        /// MaxRetries times, with exponential backoff plus full jitter.
        /// </summary>
        public async Task<BookingOutcome> BookSeats(long eventId, long userId, int seats)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return new(await BookOnce(eventId, userId, seats), attempt);
                }
                catch (PostgresException ex)
                    when (IsSerializationFailure(ex) && attempt <= MaxRetries)
                {
                    // full jitter: sleep a random time in [0, 10ms * 2^attempt)
                    await Task.Delay(Random.Shared.Next(10 << attempt));
                }
            }
        }

        /// <summary>
        /// M6 step 7: create a venue of the given capacity and an event there,
        /// fire `parallel` concurrent BookSeats calls, then check
        /// sum(seats) &lt;= capacity. Repeats `rounds` times and cleans up the
        /// rows it created.
        /// </summary>
        public async Task RunParallelBookingTest(
            int parallel = 50,
            int capacity = 10,
            int rounds = 1
        )
        {
            for (var round = 1; round <= rounds; round++)
            {
                var (venueId, eventId, userIds) = await CreateTestEvent(capacity, parallel);
                try
                {
                    await RunRound(round, eventId, userIds, parallel, capacity);
                }
                finally
                {
                    await DeleteTestEvent(venueId, eventId);
                }
            }
        }

        private async Task RunRound(
            int round,
            long eventId,
            List<long> userIds,
            int parallel,
            int capacity
        )
        {
            var tasks = Enumerable
                .Range(0, parallel)
                .Select(i =>
                    Task.Run(() =>
                        BookSeats(
                            eventId,
                            userIds[i % userIds.Count],
                            seats: Random.Shared.Next(1, 4)
                        )
                    )
                )
                .ToList();

            var outcomes = new List<BookingOutcome>();
            var gaveUp = 0;
            foreach (var task in tasks)
            {
                try
                {
                    outcomes.Add(await task);
                }
                catch (PostgresException ex) when (IsSerializationFailure(ex))
                {
                    gaveUp++;
                }
            }

            var (booked, rows) = await ReadBookedTotals(eventId);
            var ok = booked <= capacity;

            Console.WriteLine(
                $"round {round}: booked {booked}/{capacity} seats in {rows} bookings | "
                    + $"BOOKED={outcomes.Count(o => o.Result == BookingResult.BOOKED)} "
                    + $"SOLD={outcomes.Count(o => o.Result == BookingResult.SOLD)} "
                    + $"gave-up={gaveUp} | retries={outcomes.Sum(o => o.Attempts - 1)} "
                    + $"max-attempts={outcomes.Select(o => o.Attempts).DefaultIfEmpty(0).Max()} | "
                    + (ok ? "OK" : "OVERBOOKED")
            );

            if (!ok)
                throw new InvalidOperationException($"overbooked: {booked} > {capacity}");
        }

        private async Task<(long Seats, long Rows)> ReadBookedTotals(long eventId)
        {
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = Command(Sql.BookedTotals, connection, null, eventId);
            await using var reader = await command.ExecuteReaderAsync();
            await reader.ReadAsync();
            return (reader.GetInt64(0), reader.GetInt64(1));
        }

        private async Task<(long VenueId, long EventId, List<long> UserIds)> CreateTestEvent(
            int capacity,
            int userCount
        )
        {
            await using var connection = await dataSource.OpenConnectionAsync();

            var userIds = new List<long>();
            await using (var users = Command(Sql.TestUsers, connection, null, userCount))
            await using (var reader = await users.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                    userIds.Add(reader.GetInt64(0));
            }
            if (userIds.Count == 0)
                throw new InvalidOperationException("stagepass.users is empty; seed it first");

            await using var venue = Command(Sql.InsertTestVenue, connection, null, capacity);
            var venueId = (long)(await venue.ExecuteScalarAsync())!;

            await using var ev = Command(
                Sql.InsertTestEvent,
                connection,
                null,
                venueId,
                userIds[0]
            );
            var eventId = (long)(await ev.ExecuteScalarAsync())!;

            return (venueId, eventId, userIds);
        }

        private async Task DeleteTestEvent(long venueId, long eventId)
        {
            await using var batch = dataSource.CreateBatch();
            batch.BatchCommands.Add(
                BatchCommand("delete from stagepass.booking where eventid = $1", eventId)
            );
            batch.BatchCommands.Add(
                BatchCommand("delete from stagepass.event where eventid = $1", eventId)
            );
            batch.BatchCommands.Add(
                BatchCommand("delete from stagepass.venue where venueid = $1", venueId)
            );
            await batch.ExecuteNonQueryAsync();
        }

        private static bool IsSerializationFailure(PostgresException ex) =>
            ex.SqlState == PostgresErrorCodes.SerializationFailure;

        /// <summary>A command with positional ($1, $2, ...) parameters.</summary>
        private static NpgsqlCommand Command(
            string sql,
            NpgsqlConnection connection,
            NpgsqlTransaction? transaction,
            params object[] args
        )
        {
            var command = new NpgsqlCommand(sql, connection, transaction);
            foreach (var arg in args)
                command.Parameters.Add(new NpgsqlParameter { Value = arg });
            return command;
        }

        private static NpgsqlBatchCommand BatchCommand(string sql, params object[] args)
        {
            var command = new NpgsqlBatchCommand(sql);
            foreach (var arg in args)
                command.Parameters.Add(new NpgsqlParameter { Value = arg });
            return command;
        }
    }
}
