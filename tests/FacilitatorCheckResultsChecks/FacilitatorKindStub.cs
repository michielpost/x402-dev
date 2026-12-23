// Stand-in for the x402.Core type that FacilitatorData references, so this harness
// can link FacilitatorData.cs without the x402 packages. Only the type is needed here.
namespace x402.Core.Models.Facilitator
{
    public class FacilitatorKind
    {
        public string? Network { get; set; }
    }
}
