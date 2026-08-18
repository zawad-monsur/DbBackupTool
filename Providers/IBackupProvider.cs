namespace DbBackupTool.Providers
{
    // One implementation per DB engine. Program.cs picks one based on a job's
    // DbType - adding a new engine means adding a new provider class here, never
    // touching the orchestration/concurrency/retention logic in Program.cs.
    public interface IBackupProvider
    {
        // backupDir already exists (one fresh timestamped folder per run).
        // fileBaseName is the label+timestamp base name to build output file names
        // from. log is this job's own logger - use it instead of Console directly
        // so output stays correctly attributed when several jobs run at once.
        Task RunAsync(string backupDir, string fileBaseName, JobLog log, CancellationToken ct);
    }
}
