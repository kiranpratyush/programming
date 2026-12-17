using System.Diagnostics;
using Npgsql;
using Npgsql.Replication.PgOutput.Messages;
using NpgsqlTypes;

namespace Experiment.Postgres
{
    public static class InsertCommands
    {
        public static string bookingInsert = $"""
            with events as (
            select eventid,starts_at from stagepass.event
            ),
            users as (
            select userid from stagepass.users
            )
            insert into stagepass.booking(eventid,userid,seats,booked_at)
            select e.eventid,u.userid,random(1,6),e.starts_at - interval '1 day'
            from events e cross join users u
            order by random
            limit ($1);
            """;
        public static string bookingInsertOneByOne = $"""
            insert into stagepass.booking(eventid,userid,seats,booked_at)
            values($1,$2,$3,$4);
            """;
    }

    public record BookingRow(long EventId, long UserId, int Seats, DateTime BookedAt);

    public class DmlInsert
    {
        private readonly NpgsqlDataSource _dataSource;

        public DmlInsert(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        // Reads event and user ids once, then builds `count` random bookings in memory.
        // A fixed seed means every insert method gets the exact same rows, so timings are comparable.
        public async Task<List<BookingRow>> GenerateBookingsAsync(int count, int seed = 42)
        {
            var events = new List<(long EventId, DateTime StartsAt)>();
            await using (
                var cmd = _dataSource.CreateCommand(
                    "select eventid, starts_at from stagepass.event"
                )
            )
            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                    events.Add((reader.GetInt64(0), reader.GetDateTime(1)));
            }

            var userIds = new List<long>();
            await using (var cmd = _dataSource.CreateCommand("select userid from stagepass.users"))
            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                    userIds.Add(reader.GetInt64(0));
            }

            if (events.Count == 0 || userIds.Count == 0)
                throw new InvalidOperationException(
                    "Seed stagepass.event and stagepass.users first."
                );

            var rng = new Random(seed);
            var rows = new List<BookingRow>(count);
            for (var i = 0; i < count; i++)
            {
                var (eventId, startsAt) = events[rng.Next(events.Count)];
                var userId = userIds[rng.Next(userIds.Count)];
                var seats = rng.Next(1, 7); // 1..6
                var bookedAt = startsAt.AddDays(-rng.Next(1, 31)); // 1..30 days before the event
                rows.Add(new BookingRow(eventId, userId, seats, bookedAt));
            }
            return rows;
        }

        public async Task OneInsertInAutocommit()
        {
            var dataRows = await GenerateBookingsAsync(100000);
            await using var cmd = _dataSource.CreateCommand(InsertCommands.bookingInsertOneByOne);
            var pEventId = new NpgsqlParameter<long>();
            var pUserId = new NpgsqlParameter<long>();
            var pSeats = new NpgsqlParameter<int>();
            var pBookedAt = new NpgsqlParameter<DateTime>();
            cmd.Parameters.Add(pEventId);
            cmd.Parameters.Add(pUserId);
            cmd.Parameters.Add(pSeats);
            cmd.Parameters.Add(pBookedAt);
            var sw = Stopwatch.StartNew();
            foreach (var row in dataRows)
            {
                pEventId.TypedValue = row.EventId;
                pUserId.TypedValue = row.UserId;
                pSeats.TypedValue = row.Seats;
                pBookedAt.TypedValue = row.BookedAt;
                await cmd.ExecuteNonQueryAsync();
            }
            sw.Stop();
            Console.WriteLine(
                $"Elapsed Time for one by one insert : {sw.Elapsed.TotalMilliseconds}"
            );
        }

        public async Task OneInsertPerRowInSingleTransaction()
        {
            var dataRows = await GenerateBookingsAsync(100000);
            await using var connection = await _dataSource.OpenConnectionAsync();
            await using var transaction = await connection.BeginTransactionAsync();
            await using var cmd = new NpgsqlCommand(
                InsertCommands.bookingInsertOneByOne,
                connection,
                transaction
            );
            var pEventId = new NpgsqlParameter<long>();
            var pUserId = new NpgsqlParameter<long>();
            var pSeats = new NpgsqlParameter<int>();
            var pBookedAt = new NpgsqlParameter<DateTime>();
            cmd.Parameters.Add(pEventId);
            cmd.Parameters.Add(pUserId);
            cmd.Parameters.Add(pSeats);
            cmd.Parameters.Add(pBookedAt);
            var sw = Stopwatch.StartNew();
            foreach (var row in dataRows)
            {
                pEventId.TypedValue = row.EventId;
                pUserId.TypedValue = row.UserId;
                pSeats.TypedValue = row.Seats;
                pBookedAt.TypedValue = row.BookedAt;
                await cmd.ExecuteNonQueryAsync();
            }
            await transaction.CommitAsync();
            sw.Stop();
            Console.WriteLine($"Elapsed Time is :{sw.ElapsedMilliseconds}ms");
        }

        // insert ... values ($1,$2,$3,$4),($5,$6,$7,$8),... for `rowCount` rows.
        private static string BuildMultiRowInsert(int rowCount)
        {
            var sb = new System.Text.StringBuilder(
                "insert into stagepass.booking(eventid,userid,seats,booked_at) values "
            );
            for (var i = 0; i < rowCount; i++)
            {
                var p = i * 4;
                if (i > 0)
                    sb.Append(',');
                sb.Append($"(${p + 1},${p + 2},${p + 3},${p + 4})");
            }
            return sb.ToString();
        }

        // Builds a command for `rowCount` rows with typed parameters, ready to be refilled per batch.
        private static NpgsqlCommand CreateMultiRowCommand(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int rowCount
        )
        {
            var cmd = new NpgsqlCommand(BuildMultiRowInsert(rowCount), connection, transaction);
            for (var i = 0; i < rowCount; i++)
            {
                cmd.Parameters.Add(new NpgsqlParameter<long>());
                cmd.Parameters.Add(new NpgsqlParameter<long>());
                cmd.Parameters.Add(new NpgsqlParameter<int>());
                cmd.Parameters.Add(new NpgsqlParameter<DateTime>());
            }
            return cmd;
        }

        private static void FillBatch(
            NpgsqlCommand cmd,
            List<BookingRow> rows,
            int start,
            int count
        )
        {
            for (var i = 0; i < count; i++)
            {
                var row = rows[start + i];
                var p = i * 4;
                ((NpgsqlParameter<long>)cmd.Parameters[p]).TypedValue = row.EventId;
                ((NpgsqlParameter<long>)cmd.Parameters[p + 1]).TypedValue = row.UserId;
                ((NpgsqlParameter<int>)cmd.Parameters[p + 2]).TypedValue = row.Seats;
                ((NpgsqlParameter<DateTime>)cmd.Parameters[p + 3]).TypedValue = row.BookedAt;
            }
        }

        public async Task MutliRowInsertInSingleTransaction(int batchSize = 1000)
        {
            var dataRows = await GenerateBookingsAsync(100000);
            await using var connection = await _dataSource.OpenConnectionAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            // One command for full batches; built once and reused, only values change.
            await using var fullBatchCmd = CreateMultiRowCommand(
                connection,
                transaction,
                batchSize
            );

            var sw = Stopwatch.StartNew();
            var fullBatches = dataRows.Count / batchSize;
            for (var b = 0; b < fullBatches; b++)
            {
                FillBatch(fullBatchCmd, dataRows, b * batchSize, batchSize);
                await fullBatchCmd.ExecuteNonQueryAsync();
            }

            // Leftover rows when the count isn't a multiple of batchSize.
            var remaining = dataRows.Count % batchSize;
            if (remaining > 0)
            {
                await using var tailCmd = CreateMultiRowCommand(connection, transaction, remaining);
                FillBatch(tailCmd, dataRows, fullBatches * batchSize, remaining);
                await tailCmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            sw.Stop();
            Console.WriteLine(
                $"Multi-row insert ({batchSize} rows/statement): {sw.ElapsedMilliseconds}ms"
            );
        }

        public async Task NpgSqlBinaryImport()
        {
            var dataRows = await GenerateBookingsAsync(100000);
            await using var connection = await _dataSource.OpenConnectionAsync();

            var sw = Stopwatch.StartNew();
            await using (
                var importer = await connection.BeginBinaryImportAsync(
                    "copy stagepass.booking (eventid, userid, seats, booked_at) from stdin (format binary)"
                )
            )
            {
                foreach (var row in dataRows)
                {
                    await importer.StartRowAsync();
                    await importer.WriteAsync(row.EventId, NpgsqlDbType.Bigint);
                    await importer.WriteAsync(row.UserId, NpgsqlDbType.Bigint);
                    await importer.WriteAsync(row.Seats, NpgsqlDbType.Integer);
                    await importer.WriteAsync(row.BookedAt, NpgsqlDbType.TimestampTz);
                }
                var written = await importer.CompleteAsync(); // commits the COPY; returns row count
                Console.WriteLine($"COPY wrote {written} rows");
            }
            sw.Stop();
            Console.WriteLine($"COPY binary import: {sw.ElapsedMilliseconds}ms");
        }
    }
}
