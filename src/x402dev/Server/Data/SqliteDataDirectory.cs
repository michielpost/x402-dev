namespace x402dev.Server.Data;

internal static class SqliteDataDirectory
{
    // Creates the folder that will hold the SQLite database file, if it is missing.
    // A data source without a folder part (e.g. "x402dev.db" or ":memory:") has an
    // empty directory name; that means the current directory, so there is nothing
    // to create (Directory.CreateDirectory("") would throw).
    public static void EnsureExists(string? dataSource)
    {
        if (string.IsNullOrEmpty(dataSource)) return;

        var directory = Path.GetDirectoryName(dataSource);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
