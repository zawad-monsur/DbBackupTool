using DbBackupTool.Config;

namespace DbBackupTool.Providers
{
    // SQLite has no server process to talk to - the "database" is just a file. A
    // plain File.Copy of that file is tempting but risky: if something is actively
    // writing to it (especially in WAL mode, where recent data can sit in a
    // separate -wal file) a raw copy can capture an inconsistent snapshot. Instead
    // this shells to the sqlite3 CLI's own `.backup` command, which uses SQLite's
    // official online backup API - safe to run against a live database, and keeps
    // this provider consistent with every other one in this tool (shell to the
    // engine's own native tool, never hand-roll the export).
    public class SqliteBackupProvider : IBackupProvider
    {
        private readonly SqliteSettings _settings;

        public SqliteBackupProvider(SqliteSettings settings) => _settings = settings;

        public async Task RunAsync(string backupDir, string fileBaseName, JobLog log, CancellationToken ct)
        {
            if (!File.Exists(_settings.DatabasePath))
                throw new InvalidOperationException($"Sqlite:DatabasePath does not exist: {_settings.DatabasePath}");

            var destFile = Path.Combine(backupDir, $"{fileBaseName}.db");

            await ProcessRunner.RunAsync(_settings.Sqlite3Path, new[]
            {
                _settings.DatabasePath,
                $".backup \"{destFile}\""
            }, TimeSpan.FromMinutes(30), ct);

            if (!File.Exists(destFile) || new FileInfo(destFile).Length == 0)
                throw new InvalidOperationException($"sqlite3 .backup reported success but no file was produced at {destFile}.");

            log.Info($"sqlite3 .backup wrote {new FileInfo(destFile).Length:N0} bytes to {destFile}");
        }
    }
}
