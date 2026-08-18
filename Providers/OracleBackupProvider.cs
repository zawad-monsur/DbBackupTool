using System.Text;
using DbBackupTool.Config;

namespace DbBackupTool.Providers
{
    // Uses the classic `exp` (Original Export) client utility, NOT `expdp` (Data
    // Pump) - deliberately. Data Pump always writes its dump file SERVER-SIDE, into
    // whatever OS path an Oracle DIRECTORY object points to on the database
    // machine's own disk; getting that file onto a different machine (this tool's
    // backup folder) needs a network share the DB server can write to, which is a
    // separate, fragile piece of infrastructure. `exp` instead streams the dump
    // through the client connection straight into a local file on whichever machine
    // runs `exp` - exactly what's needed to pull a remote DB's backup into a local
    // folder with nothing extra to set up on the DB server.
    public class OracleBackupProvider : IBackupProvider
    {
        private readonly OracleSettings _settings;

        public OracleBackupProvider(OracleSettings settings) => _settings = settings;

        public async Task RunAsync(string backupDir, string fileBaseName, JobLog log, CancellationToken ct)
        {
            var dumpFile = Path.Combine(backupDir, $"{fileBaseName}.dmp");
            var logFile = Path.Combine(backupDir, $"{fileBaseName}.log");
            var parFile = Path.Combine(backupDir, $"{fileBaseName}.par");

            // Parameter file instead of inline USERID=user/pass@tns on the command
            // line - keeps the plaintext password out of the process command line
            // (visible to anything reading the process list while exp runs).
            var par = new StringBuilder();
            par.AppendLine($"USERID={_settings.Username}/{_settings.Password}@{_settings.TnsConnectString}");
            par.AppendLine($"FILE={dumpFile}");
            par.AppendLine($"LOG={logFile}");
            par.AppendLine($"OWNER={_settings.Schema}");
            par.AppendLine("CONSISTENT=Y");
            par.AppendLine("STATISTICS=NONE");
            await File.WriteAllTextAsync(parFile, par.ToString(), ct);

            try
            {
                var output = await ProcessRunner.RunAsync(
                    _settings.ExpPath, new[] { $"PARFILE={parFile}" }, TimeSpan.FromHours(2), ct);
                log.Info($"exp output (truncated): {Truncate(output, 500)}");
            }
            finally
            {
                // The parfile held the DB password in plain text - delete it
                // immediately regardless of success/failure, don't leave it sitting
                // next to the dump.
                TryDelete(parFile);
            }

            if (!File.Exists(dumpFile) || new FileInfo(dumpFile).Length == 0)
                throw new InvalidOperationException(
                    $"exp reported success but no dump file was produced at {dumpFile} - check {logFile}.");
        }

        private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "...";

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { /* best effort */ }
        }
    }
}
