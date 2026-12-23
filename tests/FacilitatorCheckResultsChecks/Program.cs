using x402.Core.Models.Facilitator;
using x402dev.Services;
using x402dev.Services.Models;

int checks = 0;
void Check(bool value, string desc)
{
    if (!value) throw new Exception("FAIL " + desc);
    checks++;
    Console.WriteLine("PASS " + desc);
}

FacilitatorData F(string name, string? comments = null) =>
    new() { Name = name, Url = $"https://{name.ToLowerInvariant()}.example/", Comments = comments };

// What TestFacilitators does: copy the cached list and record check results on the copies.
List<FacilitatorData> RunChecks(List<FacilitatorData> cached)
{
    var copies = cached.Select(f => f with { }).ToList();
    foreach (var f in copies)
    {
        f.Checked = DateTimeOffset.UtcNow;
        f.NextCheck = DateTimeOffset.UtcNow.AddMinutes(15);
        f.Kinds = new() { new FacilitatorKind { Network = "base" } };
        f.SupportsDiscovery = true;
        f.HasError = f.Name == "Beta";
        f.ErrorCount = f.HasError ? 1 : 0;
        f.ErrorMessage = f.HasError ? "down" : null;
    }
    return copies;
}

// 1. No refresh during the run: the checked list is cached, as before.
{
    var cached = new List<FacilitatorData> { F("Alpha"), F("Beta") };
    var results = RunChecks(cached);
    var stored = FacilitatorCheckResults.Apply(cached, cached, results);
    Check(ReferenceEquals(stored, results), "no refresh: the checked list is stored");
}

// 2. A content refresh replaced the cached list while the checks ran.
{
    var cached = new List<FacilitatorData> { F("Alpha"), F("Beta"), F("Gamma") };
    var results = RunChecks(cached);

    // Refreshed content: Alpha has new comments, Beta stays, Gamma was removed, Delta was added.
    var refreshed = new List<FacilitatorData> { F("Alpha", "updated"), F("Beta"), F("Delta") };
    var stored = FacilitatorCheckResults.Apply(refreshed, cached, results);

    var names = string.Join(",", stored.Select(f => f.Name));
    Check(names == "Alpha,Beta,Delta", $"refresh during run: refreshed list is kept (got {names})");
    Check(stored.All(f => f.Name != "Gamma"), "refresh during run: removed facilitator is not brought back");
    var alpha = stored.Single(f => f.Name == "Alpha");
    Check(alpha.Comments == "updated", "refresh during run: refreshed content of an existing facilitator is kept");
    Check(alpha.Checked != null && alpha.NextCheck != null && alpha.Kinds.Count == 1 && alpha.SupportsDiscovery,
        "refresh during run: check results are carried over to an existing facilitator");
    var beta = stored.Single(f => f.Name == "Beta");
    Check(beta.HasError && beta.ErrorCount == 1 && beta.ErrorMessage == "down", "refresh during run: error state is carried over");
    var delta = stored.Single(f => f.Name == "Delta");
    Check(delta.NextCheck == null && delta.Checked == null, "refresh during run: new facilitator stays due for the next check");
    Check(refreshed[0].Checked == null, "refresh during run: the refreshed list itself is not mutated");
}

// 3. A facilitator whose URL changed in the refresh does not get the old URL's results.
{
    var cached = new List<FacilitatorData> { F("Alpha") };
    var results = RunChecks(cached);
    var moved = F("Alpha");
    moved.Url = "https://alpha-new.example/";
    var stored = FacilitatorCheckResults.Apply(new List<FacilitatorData> { moved }, cached, results);
    Check(stored.Single().Url == "https://alpha-new.example/" && stored.Single().Checked == null,
        "changed URL: new URL kept and left due for a check");
}

// 4. Cache entry gone (evicted): the checked list is stored.
{
    var cached = new List<FacilitatorData> { F("Alpha") };
    var results = RunChecks(cached);
    Check(ReferenceEquals(FacilitatorCheckResults.Apply(null, cached, results), results), "empty cache: the checked list is stored");
}

Console.WriteLine($"PASS ALL {checks} facilitator check result checks");
