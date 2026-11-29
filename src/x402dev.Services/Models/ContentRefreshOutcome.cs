namespace x402dev.Services.Models
{
    public enum ContentRefreshOutcome
    {
        /// <summary>New content was loaded and the cache was replaced.</summary>
        Updated,

        /// <summary>The content on GitHub is unchanged.</summary>
        NotChanged,

        /// <summary>A refresh ran recently or is already running, so nothing was fetched.</summary>
        Skipped,

        /// <summary>The content could not be fetched or parsed.</summary>
        Failed
    }
}
