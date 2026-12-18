namespace x402dev.Server.Data;

internal static class SqliteWalCleanup
{
    // Deletes a database's stale -wal/-shm sidecar files if present, but only when
    // no other process currently has the database open. Opening the main file with
    // an exclusive lock succeeds only when nothing else is using it, so any leftover
    // sidecars at that point are safe to remove (a genuine lock, e.g. a live second
    // instance, is left untouched to avoid corrupting data).
    public static void CleanupStaleWalFiles(string? dbPath)
    {
        if (string.IsNullOrEmpty(dbPath)) return;

        string[] sidecars = { dbPath + "-wal", dbPath + "-shm" };
        if (!sidecars.Any(File.Exists)) return;

        if (File.Exists(dbPath))
        {
            try
            {
                using var probe = new FileStream(dbPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException)
            {
                // The database is still in use by another process; leave the files alone.
                return;
            }
        }

        foreach (var file in sidecars)
        {
            try
            {
                if (File.Exists(file))
                    File.Delete(file);
            }
            catch (IOException)
            {
                // Transiently locked; skip and let startup continue.
            }
        }
    }
}
