using x402dev.Server.Data;

int checks = 0;
void Check(bool value, string desc)
{
    if (!value) throw new Exception("FAIL " + desc);
    checks++;
    Console.WriteLine("PASS " + desc);
}

bool Runs(Action action, string desc)
{
    try
    {
        action();
        return true;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"FAIL {desc}: {ex.GetType().Name}: {ex.Message}");
        return false;
    }
}

var originalDir = Directory.GetCurrentDirectory();
var dir = Path.Combine(Path.GetTempPath(), "x402dev-datadir-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
try
{
    Directory.SetCurrentDirectory(dir);

    // "Data Source=x402dev.db": the database lives in the current directory,
    // so there is no folder to create and startup must not throw.
    Check(Runs(() => SqliteDataDirectory.EnsureExists("x402dev.db"), "bare file name"),
        "bare file name data source does not throw");

    // "Data Source=:memory:" has no folder part either.
    Check(Runs(() => SqliteDataDirectory.EnsureExists(":memory:"), "in-memory"),
        "in-memory data source does not throw");

    // The shipped default (App_Data/x402dev.db) still gets its folder created.
    SqliteDataDirectory.EnsureExists("App_Data/x402dev.db");
    Check(Directory.Exists(Path.Combine(dir, "App_Data")), "relative folder is created");

    var nested = Path.Combine(dir, "a", "b", "app.db");
    SqliteDataDirectory.EnsureExists(nested);
    Check(Directory.Exists(Path.Combine(dir, "a", "b")), "absolute nested folder is created");

    // Calling again when the folder exists is a no-op.
    SqliteDataDirectory.EnsureExists(nested);
    Check(Directory.Exists(Path.Combine(dir, "a", "b")), "existing folder is left as is");

    SqliteDataDirectory.EnsureExists(null);
    SqliteDataDirectory.EnsureExists("");
    Check(true, "null or empty data source is ignored");
}
finally
{
    Directory.SetCurrentDirectory(originalDir);
    Directory.Delete(dir, recursive: true);
}

Console.WriteLine($"PASS ALL {checks} SQLite data directory checks, actual production helper linked");
