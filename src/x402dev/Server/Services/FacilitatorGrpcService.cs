using ProtoBuf.Grpc;
using x402dev.Services;
using x402dev.Shared.Interfaces;
using x402dev.Shared.Models;

namespace x402dev.Server.Services
{
    public class FacilitatorGrpcService(ContentService contentService) : IFacilitatorGrpcService
    {
        public async Task<List<Facilitator>> GetFacilitators(CallContext context = default)
        {
            var facilitators = await contentService.GetFacilitators();

            return facilitators.Select(f => new Facilitator
            {
                Name = f.Name,
                Url = f.Url,
                NeedsApiKey = f.NeedsApiKey,
                Checked = f.Checked.HasValue ? DateTime.SpecifyKind(f.Checked.Value.UtcDateTime, DateTimeKind.Utc) : null,
                Comments = f.Comments,
                ErrorCount = f.ErrorCount,
                ErrorMessage = f.ErrorMessage,
                HasError = f.HasError,
                Kinds = f.Kinds.Select(x => x.Network).Distinct().ToList(),
                Schemes = f.Kinds.Select(x => x.Scheme).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList(),
                SupportsDiscovery = f.SupportsDiscovery,
                NextCheck = f.NextCheck.HasValue ? DateTime.SpecifyKind(f.NextCheck.Value.UtcDateTime, DateTimeKind.Utc) : null
            }).ToList();
        }
    }
}
