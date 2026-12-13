using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using WebUIInfinite.Client.Command.CustomizeCard.Fill;
using WebUIInfinite.Client.Command.CustomizeCard.Save;
using WebUIInfinite.Client.Context.CustomizeCard;

namespace WebUIInfinite.Client.Pages;

public partial class CustomizeCard
{
    [Parameter]
    public string ChipId { get; set; } = string.Empty;
    [Parameter]
    public string AccessCode { get; set; } = string.Empty;
    
    [Inject]
    private IConfiguration Configuration { get; set; } = null!;

    [Inject]
    private IJSRuntime? JsRuntime { get; set; }
    
    private bool EnableImagePreview { get; set; } = false;
    private string? _errorMessage = null;
    
    private readonly List<BreadcrumbItem> _breadcrumbs = new();
    
    // Init Context
    private CustomizeCardContext _customizeCardContext = new();
    private readonly ButtonStatusContext _buttonStatusContext = new();
    private ProgressContext _progressContext = new();
    
    [Inject] private BasicProfileFiller _basicProfileFiller { get; set; } = null!;
    [Inject] private PlayerLevelProfileFiller _playerLevelProfileFiller { get; set; } = null!;
    [Inject] private NaviProfileFiller _naviProfileFiller { get; set; } = null!;
    
    [Inject] private MsSkillGroupAggregator _msSkillGroupAggregator { get; set; } = null!;
    [Inject] private FavouriteMobileSuitFiller _favouriteMobileSuitFiller { get; set; } = null!;
    [Inject] private MsAlternativeCostumeAggregator _msAlternativeCostumeAggregator { get; set; } = null!;
    [Inject] private MsAlternativeSkinAggregator _msAlternativeSkinAggregator { get; set; } = null!;
    [Inject] private CustomMessageGroupFiller _customMessageGroupFiller { get; set; } = null!;
    [Inject] private DefaultStickerSettingFiller _defaultStickerSettingFiller { get; set; } = null!;
    [Inject] private MobileSuitStickersSettingFiller _mobileSuitStickersSettingFiller { get; set; } = null!;
    // [Inject] private CpuTriadPartnerFiller _cpuTriadPartnerFiller { get; set; } = null!; // Triad CPU Partner disabled (Q1=B)
    // [Inject] private TeamResponseFiller _teamResponseFiller { get; set; } = null!; // Teams tab temporarily hidden
    [Inject] private GamepadConfigFiller _gamepadConfigFiller { get; set; } = null!;
    [Inject] private ReplaySettingsFiller _replaySettingsFiller { get; set; } = null!;
    [Inject] private TrainingProfileFiller _trainingProfileFiller { get; set; } = null!;
    
    [Inject] private BasicProfileSaver _basicProfileSaver { get; set; } = null!;
    [Inject] private NaviProfileSaver _naviProfileSaver { get; set; } = null!;
    
    [Inject] private NaviCostumeSaver _naviCostumeSaver { get; set; } = null!;
    [Inject] private FavouriteMobileSuitSaver _favouriteMobileSuitSaver { get; set; } = null!;
    [Inject] private MsCostumeSaver _msCostumeSaver { get; set; } = null!;
    [Inject] private MsSkinSaver _msSkinSaver { get; set; } = null!;
    [Inject] private CustomMessageGroupSaver _customMessageGroupSaver { get; set; } = null!;
    [Inject] private DefaultStickerSettingSaver _defaultStickerSettingSaver { get; set; } = null!;
    [Inject] private MobileSuitStickerSettingsSaver _mobileSuitStickerSettingsSaver { get; set; } = null!;
    // [Inject] private CpuTriadPartnerSaver _cpuTriadPartnerSaver { get; set; } = null!; // Triad CPU Partner disabled (Q1=B)
    [Inject] private TeamSaver _teamSaver { get; set; } = null!;
    [Inject] private GamepadConfigSaver _gamepadConfigSaver { get; set; } = null!;
    [Inject] private ReplaySettingsSaver _replaySettingsSaver { get; set; } = null!;
    [Inject] private TrainingProfileSaver _TrainingProfileSaver { get; set; } = null!;
    
    private bool _loading = true;
    
    protected override Task OnInitializedAsync()
    {
        EnableImagePreview = Configuration.GetValue<bool>("EnableImagePreview");
        _breadcrumbs.Add(new BreadcrumbItem("Menu", href: $"Cards/SingularCardMenu/{ChipId}", disabled: false));
        return LoadCard();
    }

    private async Task LoadCard()
    {
        _errorMessage = null;
        _loading = true;
        try
        {
            AccessCode = await JsRuntime!.InvokeAsync<string>("accessCode.get");
            if (string.IsNullOrWhiteSpace(AccessCode))
            {
                _errorMessage = localizer["invalid_user_login"];
                return;
            }

            _customizeCardContext = new CustomizeCardContext { AccessCode = AccessCode, ChipId = ChipId };
            await FillCard();
        }
        catch (Exception ex)
        {
            Logger.LogWarning("Card editor load failed ({Error})", ex.GetType().Name);
            _errorMessage = localizer["stats_load_error"];
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task FillCard()
    {
        await _basicProfileFiller.Fill(_customizeCardContext);
        await _playerLevelProfileFiller.Fill(_customizeCardContext);
        await _naviProfileFiller.Fill(_customizeCardContext);
        await _msSkillGroupAggregator.Fill(_customizeCardContext);
        await _favouriteMobileSuitFiller.Fill(_customizeCardContext);
        await _msAlternativeCostumeAggregator.Fill(_customizeCardContext);
        await _msAlternativeSkinAggregator.Fill(_customizeCardContext);
        await _customMessageGroupFiller.Fill(_customizeCardContext);
        await _defaultStickerSettingFiller.Fill(_customizeCardContext);
        await _mobileSuitStickersSettingFiller.Fill(_customizeCardContext);
        // await _cpuTriadPartnerFiller.Fill(_customizeCardContext); // Triad CPU Partner disabled (Q1=B)
        // await _teamResponseFiller.Fill(_customizeCardContext); // Teams tab temporarily hidden
        await _gamepadConfigFiller.Fill(_customizeCardContext);
        await _replaySettingsFiller.Fill(_customizeCardContext);
        await _trainingProfileFiller.Fill(_customizeCardContext);
    }
    
    private Task SaveAll() => Save(
        _basicProfileSaver, _naviProfileSaver, _naviCostumeSaver, _favouriteMobileSuitSaver,
        _msCostumeSaver, _msSkinSaver, _customMessageGroupSaver, _defaultStickerSettingSaver,
        _mobileSuitStickerSettingsSaver, _gamepadConfigSaver, _replaySettingsSaver, _TrainingProfileSaver);

    private async Task Save(params ICustomizeCardContentSaver[] sections)
    {
        if (_buttonStatusContext.SaveAllButtonDisabled) return;
        _buttonStatusContext.SaveAllButtonDisabled = true;
        if (sections.Length > 1)
            _progressContext.HideSaveAllProgress = "visible";

        try
        {
            foreach (var section in sections)
                await section.Save(_customizeCardContext, _progressContext, Snackbar, StateHasChanged);
        }
        catch (Exception ex)
        {
            Logger.LogWarning("Card save interrupted ({Error})", ex.GetType().Name);
            Snackbar.Add(localizer["card_save_interrupted"], Severity.Error);
            _progressContext = new ProgressContext();
        }
        finally
        {
            _progressContext.HideSaveAllProgress = "invisible";
            _buttonStatusContext.SaveAllButtonDisabled = false;
        }
    }
}
