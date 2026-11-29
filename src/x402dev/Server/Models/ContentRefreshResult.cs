namespace x402dev.Server.Models
{
    /// <summary>
    /// Result of a manual facilitator content refresh.
    /// </summary>
    public class ContentRefreshResult
    {
        /// <summary>
        /// True when the facilitator content changed on GitHub and the cache was replaced.
        /// </summary>
        public bool Updated { get; set; }

        /// <summary>
        /// The number of facilitators in the current (cached) list.
        /// </summary>
        public int Count { get; set; }

        /// <summary>
        /// Explanation when no refresh was performed, for example because one ran recently.
        /// </summary>
        public string? Message { get; set; }
    }
}
