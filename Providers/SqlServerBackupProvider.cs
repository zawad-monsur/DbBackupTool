using DbBackupTool.Config;

namespace DbBackupTool.Providers
{
    // Uses `sqlcmd` to run a native BACKUP DATABASE statement.
    //
    // CRITICAL DIFFERENCE FROM THE OTHER PROVIDERS: BACKUP DATABASE ... TO DISK is
    // executed BY THE SQL SERVER ENGINE, not by this tool - the path is resolved
    // against the engine's own filesystem view, on whatever machine SQL Server
    // itself runs on. If SQL Server is remote from wherever this tool runs,
    // ServerSideBackupPath MUST be a UNC path that the SQL SERVER SERVICE ACCOUNT
    // (not your own login) can write to. A local "C:\..." path here only works when
    // this tool runs ON the SQL Server box itself. Getting this wrong doesn't fail
    // loudly in an obvious way - it fails with "Cannot open backup device... Access
    // is denied" or similar, from the engine's own account's perspective, not yours.
    public class SqlServerBackupProvider : IBackupProvider
    {
        private readonly SqlServerSettings _settings;

        public SqlServerBackupProvider(SqlServerSettings settings) => _settings = settings;

        public async Task RunAsync(string backupDir, string fileBaseName, JobLog log, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(_settings.ServerSideBackupPath))
                throw new InvalidOperationException(
                    "SqlServer:ServerSideBackupPath is required - see the caveat in this file's header comment.");

            var backupPath = _settings.ServerSideBackupPath.TrimEnd('\\') + $"\\{fileBaseName}.bak";
            var sql = $"BACKUP DATABASE [{_settings.Database}] TO DISK = N'{backupPath.Replace("'", "''")}' " +
                      "WITH COMPRESSION, INIT, STATS = 10;";

            // -b: sqlcmd exits non-zero if the T-SQL itself errors, not just on a
            // connection failure - without it, a failed BACKUP DATABASE can still
            // report exit code 0.
            var args = new List<string> { "-S", _settings.Server, "-d", "master", "-b", "-Q", sql };
            if (_settings.UseWindowsAuth)
            {
                args.Add("-E");
            }
            else
            {
                args.Add("-U"); args.Add(_settings.Username);
                args.Add("-P"); args.Add(_settings.Password);
            }

            var output = await ProcessRunner.RunAsync(_settings.SqlcmdPath, args, TimeSpan.FromHours(2), ct);
            log.Info($"sqlcmd output: {output}");

            // Only verifiable from here if the path happens to also be reachable
            // from this machine (e.g. this tool runs ON the SQL Server box, or it's
            // a UNC path this machine can also see). Otherwise this check is
            // skipped; sqlcmd's own exit code (via -b above) is the real signal.
            if (File.Exists(backupPath) && new FileInfo(backupPath).Length == 0)
                throw new InvalidOperationException($"sqlcmd reported success but {backupPath} is empty.");
        }
    }
}
