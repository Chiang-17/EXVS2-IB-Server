using System.Net.Http.Json;
using Microsoft.Extensions.Localization;
using MudBlazor;
using Throw;
using WebUIInfinite.Client.Context.CustomizeCard;
using WebUIInfinite.Client.Services;
using WebUIInfinite.Shared.Dto.Common;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;
using WebUIInfinite.Shared.Resources;

namespace WebUIInfinite.Client.Command.CustomizeCard.Save;

public class NaviProfileSaver : ICustomizeCardContentSaver
{
    private readonly HttpClient _httpClient;
    private readonly IResponseSnackService _responseSnackService;
    private readonly IStringLocalizer<Resource> _localizer;

    public NaviProfileSaver(HttpClient httpClient, IResponseSnackService responseSnackService, IStringLocalizer<Resource> localizer)
    {
        _httpClient = httpClient;
        _responseSnackService = responseSnackService;
        _localizer = localizer;
    }

    public async Task Save(CustomizeCardContext customizeCardContext, ProgressContext progressContext, ISnackbar snackbar,
        Action stateHasChanged)
    {
        progressContext.HideNaviProgress = "visible";
        stateHasChanged.Invoke();

        var profile = customizeCardContext.NaviProfile;
        var enabled = customizeCardContext.CurrentBattleNavEnabled;
        var dto = new UpsertNaviProfileRequest()
        {
            AccessCode = customizeCardContext.AccessCode,
            ChipId = customizeCardContext.ChipId,
            DefaultBattleNaviId = profile.DefaultBattleNaviId,
            DefaultUiNaviId = profile.DefaultUiNaviId,
            BattleNavAdviseFlag = enabled && profile.BattleNavAdviseFlag,
            BattleNavNotifyFlag = enabled && profile.BattleNavNotifyFlag
        };

        var response = await _httpClient.PostAsJsonAsync("/ui/navi/upsertNaviProfile", dto);
        var result = await response.Content.ReadFromJsonAsync<BasicResponse>();
        result.ThrowIfNull();

        if (result.Success && profile == customizeCardContext.NaviProfile)
        {
            if (dto.DefaultUiNaviId != 0)
            {
                var navi = profile.UserNavis.FirstOrDefault(n => n.Id == dto.DefaultUiNaviId);
                if (navi == null)
                {
                    navi = new Navi { Id = dto.DefaultUiNaviId };
                    profile.UserNavis.Add(navi);
                }
                navi.BattleNavSettingFlag = enabled;
            }
            if (!enabled)
            {
                profile.BattleNavNotifyFlag = false;
                profile.BattleNavAdviseFlag = false;
            }
        }

        _responseSnackService.ShowBasicResponseSnack(snackbar, result, _localizer["save_hint_navinfo"]);

        progressContext.HideNaviProgress = "invisible";
        stateHasChanged.Invoke();
    }
}
