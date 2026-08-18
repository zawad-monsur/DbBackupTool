namespace DbBackupTool
{
    // One instance per running job (not a static/global logger) - since jobs run
    // concurrently (Task.WhenAll in Program.cs) and each writes to its OWN
    // BackupFolder\backup.log, a single shared logger couldn't route lines to the
    // right file. Every line is tagged with the job's Label so interleaved console
    // output from several jobs running at once is still readable. The file write
    // itself is guarded by a shared lock so two jobs finishing at the same instant
    // can't corrupt each other's log file via unsynchronized concurrent writes.
    public class JobLog
    {
        private static readonly object FileLock = new();

        private readonly string _tag;
        private readonly string _logFile;

        public JobLog(string tag, string logFile)
        {
            _tag = tag;
            _logFile = logFile;
        }

        public void Info(string message) => Write("INFO", message, Console.Out);

        public void Error(string message) => Write("ERROR", message, Console.Error);

        private void Write(string level, string message, TextWriter console)
        {
            var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] [{_tag}] {message}";
            console.WriteLine(line);
            lock (FileLock)
            {
                try { File.AppendAllText(_logFile, line + Environment.NewLine); }
                catch { /* logging must never be why a backup run fails */ }
            }
        }
    }
}
