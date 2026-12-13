using System.Net.Http.Json;
using WebUIInfinite.Client.Context.ViewCard;
using WebUIInfinite.Shared.Dto.History;
using WebUIInfinite.Shared.Dto.Request;

namespace WebUIInfinite.Client.Command.ViewCard.Filler;

public class PlayerStatisticsFiller(HttpClient http) : IViewCardContextFiller
{
    public async Task Fill(ViewCardContext context)
    {
        using var response = await http.PostAsJsonAsync("ui/battle-history/statistics", new CardAuthorizationRequest
        {
            AccessCode = context.AccessCode,
            ChipId = context.ChipId
        });
        response.EnsureSuccessStatusCode();
        context.Statistics = await response.Content.ReadFromJsonAsync<PlayerStatistics>()
            ?? throw new InvalidDataException("Empty player statistics response.");
    }
}
