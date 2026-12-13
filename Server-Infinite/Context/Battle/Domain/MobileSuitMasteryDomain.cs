using WebUIInfinite.Shared.Dto.Common;

namespace ServerInfinite.Context.Battle.Domain;

public class MobileSuitMasteryDomain
{
    public uint MasteryMobileSuitId { get; set; } = 0;
    public uint ActualMobileSuitId { get; set; } = 0;

    public uint? RandomMobileSuitId =>
        MasteryMobileSuitId != ActualMobileSuitId && MobileSuit.IsRandomSelection(MasteryMobileSuitId)
            ? MasteryMobileSuitId : null;
}