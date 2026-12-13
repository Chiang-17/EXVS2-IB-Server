using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Throw;
using WebUIInfinite.Client.Pages.Dialogs;
using WebUIInfinite.Shared.Dto.Response;

namespace WebUIInfinite.Client.Pages;

public partial class SingularCardMenu
{
    [Parameter]
    public string ChipId { get; set; } = string.Empty;
    
    [Parameter]
    public string AccessCode { get; set; } = string.Empty;
    
    [Inject]
    private IJSRuntime? _jsRuntime { get; set; }

    [Inject]
    private IDialogService DialogService { get; set; } = null!;
    
    private BareboneCardProfile _cardProfile = new BareboneCardProfile()
    {
        CardId = 0,
        ChipId = "",
        UserName = ""
    };
    
    private string? errorMessage = null;
    private MudMessageBox _deleteWarning = null!;
    private bool _deleteDialogOpen;
    
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        errorMessage = null;

        AccessCode = await _jsRuntime.InvokeAsync<string>("accessCode.get");
        
        if (string.IsNullOrEmpty(AccessCode))
        {
            Snackbar.Add(localizer["invalid_user_login"], Severity.Error);
            errorMessage = localizer["invalid_user_login"];
            return;
        }
        
        var cardProfileResponse = await Http.GetFromJsonAsync<BareboneCardProfile>($"ui/card/getBy/{AccessCode}");
        cardProfileResponse.ThrowIfNull();

        _cardProfile = cardProfileResponse;

        if (_cardProfile.CardId == 0)
        {
            Snackbar.Add(localizer["invalid_user_login"], Severity.Error);
            errorMessage = localizer["invalid_user_login"];
        }
    }
    
    private void OnEditCardClicked()
    {
        NavManager.NavigateTo($"Cards/Customize/{ChipId}"); 
    }
    
    private void OnViewCardClicked()
    {
        NavManager.NavigateTo($"Cards/ViewDetail/{ChipId}"); 
    }

    private async Task OnDeleteCardClicked()
    {
        var card = _cardProfile;
        if (_deleteDialogOpen || card.CardId == 0 || card.ChipId != ChipId)
            return;

        _deleteDialogOpen = true;
        try
        {
            var confirmed = await _deleteWarning.ShowAsync();
            if (confirmed != true)
                return;

            var parameters = new DialogParameters<DeleteCardDialog> { { dialog => dialog.Card, card } };
            var options = new DialogOptions { FullWidth = true, MaxWidth = MaxWidth.Small, BackdropClick = false, CloseOnEscapeKey = false };
            var dialog = await DialogService.ShowAsync<DeleteCardDialog>(localizer["delete_card"], parameters, options);
            if (await dialog.Result is { Canceled: false })
            {
                Snackbar.Add(localizer["delete_card_success"], Severity.Success);
                NavManager.NavigateTo("/SingularCardLogin", replace: true);
            }
        }
        finally
        {
            _deleteDialogOpen = false;
        }
    }
}
