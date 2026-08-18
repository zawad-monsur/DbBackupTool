namespace DbBackupTool.Config
{
    // Whole appsettings.json maps onto this: a list of independent backup jobs, run
    // concurrently in one execution. Each job is entirely self-contained (its own
    // DbType, connection settings, folder, label, retention) so backing up several
    // unrelated databases - even different engines - from one Task Scheduler entry
    // is just adding another item to the list, not another config file or exe.
    public class AppConfig
    {
        public List<BackupJob> Jobs { get; set; } = new();
    }

    public class BackupJob
    {
        // Identifies this job in logs and names its backup subfolders/files, e.g.
        // "HRM" -> HRM_20260818_020000\. Must be unique across jobs sharing a
        // BackupFolder, or their retention pruning will collide.
        public string Label { get; set; } = "Backup";

        // "Oracle" | "SqlServer" | "MySql" | "MariaDb" (alias for MySql - the
        // dump format is wire-compatible) | "PostgreSql" | "MongoDb" | "Sqlite".
        // Case-insensitive.
        public string DbType { get; set; } = string.Empty;

        // Where this job's backups land ON THE MACHINE RUNNING THIS TOOL. Created
        // automatically if missing. Different jobs may share a folder (retention is
        // scoped per Label) or use separate ones.
        public string BackupFolder { get; set; } = string.Empty;

        // How many most-recent runs of THIS job to keep. Older ones are deleted
        // after every successful run. A failed run is never counted or kept.
        public int RetentionCount { get; set; } = 4;

        // Only the section matching DbType needs to be filled in; the rest can be
        // omitted or left null.
        public OracleSettings? Oracle { get; set; }
        public SqlServerSettings? SqlServer { get; set; }
        public MySqlSettings? MySql { get; set; }
        public PostgreSqlSettings? PostgreSql { get; set; }
        public MongoDbSettings? MongoDb { get; set; }
        public SqliteSettings? Sqlite { get; set; }
    }

    public class OracleSettings
    {
        // host:port/service_name, e.g. "172.16.1.5:1521/orcl"
        public string TnsConnectString { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        // Schema/owner to export - exp's OWNER= parameter.
        public string Schema { get; set; } = string.Empty;

        // exp on PATH, or a full path if it isn't. Ships with an Oracle Instant
        // Client "Tools" package or a full Oracle Client install - NOT included by
        // the managed ODP.NET driver a typical .NET app uses, so this is a separate
        // install requirement on whatever machine runs this tool. Some newer Instant
        // Client Tools packages ship only expdp/impdp (Data Pump) and dropped
        // classic exp/imp - verify `exp` actually exists before relying on this. See
        // README for why this tool uses exp, not expdp.
        public string ExpPath { get; set; } = "exp";
    }

    public class SqlServerSettings
    {
        // host or host\instance, e.g. "SQLSERVER01" or "10.0.0.5\SQLEXPRESS"
        public string Server { get; set; } = string.Empty;
        public string Database { get; set; } = string.Empty;

        // Windows/AD integrated auth (sqlcmd -E) vs SQL auth (-U/-P). Prefer
        // integrated auth when this tool runs on a domain-joined box with access -
        // avoids a plaintext credential in this file entirely.
        public bool UseWindowsAuth { get; set; } = true;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public string SqlcmdPath { get; set; } = "sqlcmd";

        // CRITICAL: BACKUP DATABASE writes this path from the SQL SERVER ENGINE's
        // own filesystem view, not from this app's machine. If SQL Server is remote
        // from wherever this tool runs, this MUST be a UNC path
        // (\\thisMachine\ShareName\...) that the SQL Server SERVICE ACCOUNT (not
        // your own login) has write access to - a local "C:\..." path here only
        // works when this tool runs ON the SQL Server box itself. See README
        // "SQL Server remote-backup caveat".
        public string ServerSideBackupPath { get; set; } = string.Empty;
    }

    public class MySqlSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 3306;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Database { get; set; } = string.Empty;
        public string MysqldumpPath { get; set; } = "mysqldump";
    }

    public class PostgreSqlSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 5432;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Database { get; set; } = string.Empty;
        public string PgDumpPath { get; set; } = "pg_dump";
    }

    public class MongoDbSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 27017;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Database { get; set; } = string.Empty;
        public string AuthSource { get; set; } = "admin";
        public string MongodumpPath { get; set; } = "mongodump";
    }

    public class SqliteSettings
    {
        // Full path to the .db/.sqlite file to back up.
        public string DatabasePath { get; set; } = string.Empty;
        public string Sqlite3Path { get; set; } = "sqlite3";
    }
}
