using x402dev.Services.Models;

namespace x402dev.Services
{
    /// <summary>
    /// Decides which facilitator list to cache after a facilitator check run.
    /// </summary>
    public static class FacilitatorCheckResults
    {
        /// <summary>
        /// Returns the list to cache after a check run.
        /// </summary>
        /// <param name="current">The list that is in the cache now.</param>
        /// <param name="startedFrom">The cached list the check run started from.</param>
        /// <param name="results">The checked copies of <paramref name="startedFrom"/>.</param>
        /// <remarks>
        /// A content refresh can replace the cached list while the (slow) checks run. Writing the
        /// results back as-is would then bring back the old list and drop the refreshed content.
        /// In that case the refreshed list is kept and the check results are copied onto the
        /// facilitators that are still in it. New facilitators stay unchecked, so the next run picks them up.
        /// </remarks>
        public static List<FacilitatorData> Apply(List<FacilitatorData>? current, List<FacilitatorData> startedFrom, List<FacilitatorData> results)
        {
            if (current is null || ReferenceEquals(current, startedFrom))
            {
                return results;
            }

            var resultsByKey = new Dictionary<(string Name, string Url), FacilitatorData>();
            foreach (var result in results)
            {
                resultsByKey.TryAdd((result.Name, result.Url), result);
            }

            return current.Select(facilitator =>
                resultsByKey.TryGetValue((facilitator.Name, facilitator.Url), out var result)
                    ? facilitator with
                    {
                        Checked = result.Checked,
                        NextCheck = result.NextCheck,
                        Kinds = result.Kinds,
                        SupportsDiscovery = result.SupportsDiscovery,
                        HasError = result.HasError,
                        ErrorMessage = result.ErrorMessage,
                        ErrorCount = result.ErrorCount,
                    }
                    : facilitator)
                .ToList();
        }
    }
}
