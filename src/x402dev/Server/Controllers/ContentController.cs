using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;
using x402dev.Server.Models;
using x402dev.Services;
using x402dev.Services.Models;

namespace x402dev.Server.Controllers
{
    /// <summary>
    /// Maintenance endpoints for the GitHub backed content (facilitators.json).
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class ContentController(ContentService contentService,
        IConfiguration configuration,
        ILogger<ContentController> logger) : ControllerBase
    {
        /// <summary>
        /// Reloads facilitators.json from GitHub immediately instead of waiting for the periodic sync,
        /// so a facilitator change becomes live without deploying the app.
        /// Admin only: requires the secret configured under AdminApi:Secret.
        /// The API is disabled when no secret is configured.
        /// </summary>
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] AdminContentRefreshRequest request)
        {
            var configuredSecret = configuration["AdminApi:Secret"];

            if (string.IsNullOrEmpty(configuredSecret))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Admin API is not configured." });
            }

            if (request is null || string.IsNullOrWhiteSpace(request.Secret) || !SecretMatches(configuredSecret, request.Secret))
            {
                return Unauthorized(new { error = "Invalid secret." });
            }

            var outcome = await contentService.RefreshFromGithub(bypassCdnCache: true);
            var facilitators = await contentService.GetFacilitators();

            if (outcome == ContentRefreshOutcome.Failed)
            {
                logger.LogWarning("Manual facilitator content refresh failed.");
                return StatusCode(StatusCodes.Status502BadGateway, new { error = "The facilitator list could not be reloaded from GitHub." });
            }

            return Ok(new ContentRefreshResult
            {
                Updated = outcome == ContentRefreshOutcome.Updated,
                Count = facilitators.Count,
                Message = outcome switch
                {
                    ContentRefreshOutcome.Updated => "Facilitator list reloaded from GitHub.",
                    ContentRefreshOutcome.Skipped => "A refresh ran recently or is still running. Try again in a moment.",
                    _ => "Facilitator list on GitHub is unchanged."
                }
            });
        }

        private static bool SecretMatches(string expected, string provided)
        {
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(provided));
        }
    }

    public record AdminContentRefreshRequest
    {
        public string? Secret { get; set; }
    }
}
