using DbBackupTool.Config;

namespace DbBackupTool.Providers
{
    // Uses `mongodump`, which writes a directory of BSON files rather than a single
    // file - that directory becomes this run's whole backup subfolder content.
    //
    // Known limitation, honestly documented rather than papered over: unlike
    // Postgres (PGPASSWORD env var) or MySQL/Oracle (a temp credentials file this
    // tool writes and deletes), mongodump has no equally standard non-interactive
    // way to keep the password off the process command line across its many
    // versions - it's passed as a plain --password argument here. If that matters
    // for your setup, use a MongoDB user whose password rotates/is scoped narrowly,
    // or run this job under an account other processes on the box can't inspect.
    public class MongoDbBackupProvider : IBackupProvider
    {
        private readonly MongoDbSettings _settings;

        public MongoDbBackupProvider(MongoDbSettings settings) => _settings = settings;

        public async Task RunAsync(string backupDir, string fileBaseName, JobLog log, CancellationToken ct)
        {
            var outDir = Path.Combine(backupDir, fileBaseName);

            var args = new List<string>
            {
                "--host", _settings.Host,
                "--port", _settings.Port.ToString(),
                "--db", _settings.Database,
                "--out", outDir
            };
            if (!string.IsNullOrEmpty(_settings.Username))
            {
                args.AddRange(new[] { "--username", _settings.Username, "--password", _settings.Password, "--authenticationDatabase", _settings.AuthSource });
            }

            await ProcessRunner.RunAsync(_settings.MongodumpPath, args, TimeSpan.FromHours(2), ct);

            if (!Directory.Exists(outDir) || Directory.GetFileSystemEntries(outDir).Length == 0)
                throw new InvalidOperationException($"mongodump reported success but produced no output under {outDir}.");

            log.Info($"mongodump wrote its dump to {outDir}");
        }
    }
}
