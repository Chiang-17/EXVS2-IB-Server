using System.Net.Http.Json;
using Microsoft.Extensions.Localization;
using MudBlazor;
using WebUIInfinite.Client.Context.CustomizeCard;
using WebUIInfinite.Client.Services;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;
using WebUIInfinite.Shared.Resources;

namespace WebUIInfinite.Client.Command.CustomizeCard.Save;

public class ReplaySettingsSaver(HttpClient httpClient, IResponseSnackService responseSnackService, IStringLocalizer<Resource> localizer)
    : ICustomizeCardContentSaver
{
    public async Task Save(CustomizeCardContext context, ProgressContext progress, ISnackbar snackbar, Action stateHasChanged)
    {
        if (progress.HideReplaySettingsProgress == "visible")
            return;

        progress.HideReplaySettingsProgress = "visible";
        stateHasChanged();
        try
        {
            var request = new UpdateReplaySettingsRequest
            {
                AccessCode = context.AccessCode,
                ChipId = context.ChipId,
                Settings = context.ReplaySettings
            };
            using var response = await httpClient.PostAsJsonAsync("/ui/card/updateReplaySettings", request);
            var result = await response.Content.ReadFromJsonAsync<BasicResponse>() ?? new BasicResponse();
            responseSnackService.ShowBasicResponseSnack(snackbar, result, localizer["replay_settings"]);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or OperationCanceledException)
        {
            responseSnackService.ShowBasicResponseSnack(snackbar, new BasicResponse(), localizer["replay_settings"]);
        }
        finally
        {
            progress.HideReplaySettingsProgress = "invisible";
            stateHasChanged();
        }
    }
}
