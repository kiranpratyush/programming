using Experiment.TxVisualizer.Models;
using Npgsql;

namespace Experiment.TxVisualizer
{
    public class TxnLabService : IAsyncDisposable
    {
        public readonly List<TimelineEntry> TimeLine = [];

        private readonly Dictionary<string, NpgsqlConnection> _connections = new Dictionary<string, NpgsqlConnection>();
        private string _connectionString = "Host=localhost;Port=5433;Username=postgres;Database=txn_lab;Password=hello";
        public async Task StartAsync(SessionState A, SessionState B)
        {
            var _connectionA = new NpgsqlConnection(_connectionString);
            var _connectionB = new NpgsqlConnection(_connectionString);
            await _connectionA.OpenAsync();
            await _connectionB.OpenAsync();
            A.BackendPid = _connectionA.ProcessID;
            B.BackendPid = _connectionB.ProcessID;
            _connections.TryAdd(A.Name, _connectionA);
            _connections.TryAdd(B.Name, _connectionB);
        }

        public async Task RunAsync(SessionState sessionState, string sqlCommand)
        {
            var timeLineEntry = new TimelineEntry
            {
                At = DateTime.Now,
                Session = sessionState.Name,
                Sql = sqlCommand,
                Status = StepStatus.Pending
            };
            TimeLine.Add(timeLineEntry);
            _connections.TryGetValue(sessionState.Name, out NpgsqlConnection? connection);
            if (connection == null)
            {
                timeLineEntry.Message = "not connected";
                timeLineEntry.Status = StepStatus.Error;
                return;
            }

            await using var command = new NpgsqlCommand(sqlCommand, connection);
            try
            {
                var result = await command.ExecuteNonQueryAsync();
                // -1 for statements with no row count (BEGIN, COMMIT, SET ...).
                if (result >= 0)
                {
                    timeLineEntry.Message = $"{result} rows";
                }
                timeLineEntry.Status = StepStatus.Executed;
            }
            catch (PostgresException ex)
            {
                timeLineEntry.Message = $"{ex.SqlState}: {ex.MessageText}";
                timeLineEntry.Status = StepStatus.Error;
            }
            catch (NpgsqlException ex)
            {
                // Connection-level failure (DB down, socket closed), not a SQL error.
                timeLineEntry.Message = ex.Message;
                timeLineEntry.Status = StepStatus.Error;
            }
        }
        public async ValueTask DisposeAsync()
        {
            foreach (var connection in _connections.Values)
            {
                await connection.DisposeAsync();
            }
        }
    }
}