using System.Net.Http.Json;
using WebUIInfinite.Client.Context.CustomizeCard;
using WebUIInfinite.Shared.Dto.Common;

namespace WebUIInfinite.Client.Command.CustomizeCard.Fill;

public class ReplaySettingsFiller(HttpClient httpClient) : ICustomizeCardContextFiller
{
    public async Task Fill(CustomizeCardContext context)
    {
        var accessCode = Uri.EscapeDataString(context.AccessCode);
        var chipId = Uri.EscapeDataString(context.ChipId);
        context.ReplaySettings = await httpClient.GetFromJsonAsync<ReplaySettings>($"/ui/card/getReplaySettings/{accessCode}/{chipId}")
            ?? throw new InvalidOperationException("The server returned no replay settings.");
    }
}
