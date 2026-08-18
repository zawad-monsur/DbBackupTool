using DbBackupTool.Config;

namespace DbBackupTool.Providers
{
    // Uses `mysqldump` - it streams the schema+data dump through the client
    // connection straight to a local .sql file, so unlike SQL Server's native
    // BACKUP DATABASE, there's no "which machine's disk does this path mean"
    // ambiguity: it always means the machine running this tool. Also used for
    // MariaDb (DbType "MariaDb" maps to this same provider) since mysqldump's
    // output format is wire-compatible with MariaDB.
    public class MySqlBackupProvider : IBackupProvider
    {
        private readonly MySqlSettings _settings;

        public MySqlBackupProvider(MySqlSettings settings) => _settings = settings;

        public async Task RunAsync(string backupDir, string fileBaseName, JobLog log, CancellationToken ct)
        {
            var sqlFile = Path.Combine(backupDir, $"{fileBaseName}.sql");
            var optionFile = Path.Combine(backupDir, $"{fileBaseName}.cnf");

            // --defaults-extra-file keeps the password out of the process command
            // line, same reasoning as the Oracle provider's PARFILE.
            var options = $"[client]\nuser={_settings.Username}\npassword={_settings.Password}\nhost={_settings.Host}\nport={_settings.Port}\n";
            await File.WriteAllTextAsync(optionFile, options, ct);

            try
            {
                await ProcessRunner.RunAsync(_settings.MysqldumpPath, new[]
                {
                    $"--defaults-extra-file={optionFile}",
                    "--routines", "--triggers", "--single-transaction", "--quick",
                    "--databases", _settings.Database,
                    $"--result-file={sqlFile}"
                }, TimeSpan.FromHours(2), ct);
            }
            finally
            {
                TryDelete(optionFile);
            }

            if (!File.Exists(sqlFile) || new FileInfo(sqlFile).Length == 0)
                throw new InvalidOperationException($"mysqldump reported success but no dump file was produced at {sqlFile}.");

            log.Info($"mysqldump wrote {new FileInfo(sqlFile).Length:N0} bytes to {sqlFile}");
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { /* best effort */ }
        }
    }
}
