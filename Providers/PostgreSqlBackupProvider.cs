using DbBackupTool.Config;

namespace DbBackupTool.Providers
{
    // Uses `pg_dump` in custom format (-Fc): compressed, and restorable selectively
    // via pg_restore (choose tables/schema-only/data-only at restore time) rather
    // than a flat, all-or-nothing .sql script. Streams to a local file through the
    // client connection - same "just works remotely" shape as MySQL's mysqldump,
    // no server-side path ambiguity like SQL Server's BACKUP DATABASE.
    public class PostgreSqlBackupProvider : IBackupProvider
    {
        private readonly PostgreSqlSettings _settings;

        public PostgreSqlBackupProvider(PostgreSqlSettings settings) => _settings = settings;

        public async Task RunAsync(string backupDir, string fileBaseName, JobLog log, CancellationToken ct)
        {
            var dumpFile = Path.Combine(backupDir, $"{fileBaseName}.dump");

            // PGPASSWORD env var (not a CLI flag) is Postgres's own documented way
            // to pass a password non-interactively without it appearing in the
            // process command line - the cleanest of any provider's approach here,
            // since it needs no temp credentials file to write and delete.
            var env = new Dictionary<string, string> { ["PGPASSWORD"] = _settings.Password };

            await ProcessRunner.RunAsync(_settings.PgDumpPath, new[]
            {
                "--host", _settings.Host,
                "--port", _settings.Port.ToString(),
                "--username", _settings.Username,
                "--format", "custom",
                "--file", dumpFile,
                _settings.Database
            }, TimeSpan.FromHours(2), ct, env);

            if (!File.Exists(dumpFile) || new FileInfo(dumpFile).Length == 0)
                throw new InvalidOperationException($"pg_dump reported success but no dump file was produced at {dumpFile}.");

            log.Info($"pg_dump wrote {new FileInfo(dumpFile).Length:N0} bytes to {dumpFile}");
        }
    }
}
