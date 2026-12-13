using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using WebUIInfinite.Client.Command.ViewCard.Filler;
using WebUIInfinite.Client.Context.ViewCard;

namespace WebUIInfinite.Client.Pages;

public partial class ViewCard
{
    [Parameter]
    public string ChipId { get; set; } = string.Empty;
    
    [Inject]
    private IJSRuntime _jsRuntime { get; set; } = null!;
    
    private string? errorMessage = null;
    
    private readonly List<BreadcrumbItem> breadcrumbs = new();
    
    private ViewCardContext _viewCardContext = new();
    private const int HistoryTab = 1;
    private int _activeTab;
    private bool _historyLoaded;
    private bool _historyFailed;
    
    [Inject] private BattleHistoriesFiller _battleHistoriesFiller { get; set; } = null!;
    
    private bool _loading = true;
    
    protected override async Task OnParametersSetAsync()
    {
        _loading = true;
        errorMessage = null;
        _activeTab = 0;
        _historyLoaded = _historyFailed = false;
        breadcrumbs.Clear();
        breadcrumbs.Add(new BreadcrumbItem("Menu", href: $"Cards/SingularCardMenu/{ChipId}", disabled: false));
        var context = new ViewCardContext { ChipId = ChipId };
        _viewCardContext = context;
        try
        {
            context.AccessCode = await _jsRuntime.InvokeAsync<string>("accessCode.get");
            if (string.IsNullOrWhiteSpace(context.AccessCode))
            {
                errorMessage = localizer["stats_load_error"];
                return;
            }
        }
        catch (Exception ex)
        {
            if (context == _viewCardContext)
                errorMessage = localizer["stats_load_error"];
            Logger.LogWarning("Could not open card ({Error})", ex.GetType().Name);
        }
        finally
        {
            if (context == _viewCardContext)
                _loading = false;
        }
    }
    
    private Task TabChanged() => _activeTab == HistoryTab
        ? ShowAllHistory() : Task.CompletedTask;

    private async Task ShowAllHistory()
    {
        if (_historyLoaded) return;
        _historyFailed = false;
        var context = _viewCardContext;
        try
        {
            await _battleHistoriesFiller.Fill(context);
            if (context == _viewCardContext) _historyLoaded = true;
        }
        catch (Exception ex)
        {
            if (context == _viewCardContext) _historyFailed = true;
            Logger.LogWarning("Could not load battle history ({Error})", ex.GetType().Name);
        }
    }
}
