using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LocalFit.ViewModels;

public partial class ConfirmDialogViewModel : DialogViewModel<bool>
{
    [ObservableProperty]
    private string message = string.Empty;

    [RelayCommand]
    private void Confirm()
    {
        InvokeSaved(true);
    }
}
