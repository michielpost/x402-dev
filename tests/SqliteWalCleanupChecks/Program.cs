using x402dev.Server.Data;

int checks = 0;
void Check(bool value, string desc)
{
    if (!value) throw new Exception("FAIL " + desc);
    checks++;
    Console.WriteLine("PASS " + desc);
}

var dir = Path.Combine(Path.GetTempPath(), "x402dev-wal-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
try
{
    var db = Path.Combine(dir, "app.db");
    string wal = db + "-wal", shm = db + "-shm";
    void Reset()
    {
        File.WriteAllText(db, "db");
        File.WriteAllText(wal, "wal");
        File.WriteAllText(shm, "shm");
    }

    // Database not in use: leftover sidecars are removed.
    Reset();
    SqliteWalCleanup.CleanupStaleWalFiles(db);
    Check(!File.Exists(wal), "stale -wal removed when database is free");
    Check(!File.Exists(shm), "stale -shm removed when database is free");
    Check(File.Exists(db), "database file itself is kept");

    // Database held open exclusively: the probe fails, so the sidecars must stay.
    Reset();
    using (new FileStream(db, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
    {
        SqliteWalCleanup.CleanupStaleWalFiles(db);
        Check(File.Exists(wal), "-wal kept while database is in use");
        Check(File.Exists(shm), "-shm kept while database is in use");
    }

    // Sidecars without a database file are orphans and are removed.
    File.Delete(db);
    SqliteWalCleanup.CleanupStaleWalFiles(db);
    Check(!File.Exists(wal) && !File.Exists(shm), "orphaned sidecars removed when database is missing");

    // Nothing to do for an empty path.
    SqliteWalCleanup.CleanupStaleWalFiles(null);
    SqliteWalCleanup.CleanupStaleWalFiles("");
    Check(true, "null or empty path is ignored");
}
finally
{
    Directory.Delete(dir, recursive: true);
}

Console.WriteLine($"PASS ALL {checks} SQLite WAL cleanup checks, actual production helper linked");
