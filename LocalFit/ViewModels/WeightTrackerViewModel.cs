using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalFit.Lang;
using LocalFit.Lib.DataBase;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace LocalFit.ViewModels;

public partial class WeightTrackerViewModel : ObservableObject
{
    [ObservableProperty]
    private WeightTracker? current;

    [ObservableProperty]
    private ObservableCollection<WeightTracker> weightHistory = new();

    public bool IsHistoryEmpty => WeightHistory.Count == 0;

    partial void OnWeightHistoryChanged(ObservableCollection<WeightTracker> value)
    {
        OnPropertyChanged(nameof(IsHistoryEmpty));
    }

    [ObservableProperty]
    private bool isAddWeightDialogVisible;

    [ObservableProperty]
    private AddWeightDialogViewModel? addWeightDialogViewModel;

    [ObservableProperty]
    private bool isConfirmDialogVisible;

    [ObservableProperty]
    private ConfirmDialogViewModel? confirmDialogViewModel;

    public WeightTrackerViewModel(MainViewModel mainViewModel)
    {
        LoadWeights();
    }

    private void LoadWeights()
    {
        using var db = new UserContext();
        Current = db.GetLatestWeight();
        var history = db.Weight.OrderByDescending(x => x.Created).Take(20).ToList();
        WeightHistory = new ObservableCollection<WeightTracker>(history);
    }

    private void SetupAddWeightDialog(AddWeightDialogViewModel dialogViewModel)
    {
        dialogViewModel.OnSaved += (entry) =>
        {
            LoadWeights();
            IsAddWeightDialogVisible = false;
            AddWeightDialogViewModel = null;
        };
        dialogViewModel.OnCancel += () =>
        {
            IsAddWeightDialogVisible = false;
            AddWeightDialogViewModel = null;
        };
        IsAddWeightDialogVisible = true;
    }

    [RelayCommand]
    private void ShowAddWeightDialog()
    {
        AddWeightDialogViewModel = new AddWeightDialogViewModel();
        SetupAddWeightDialog(AddWeightDialogViewModel);
    }

    [RelayCommand]
    private void HideAddWeightDialog()
    {
        IsAddWeightDialogVisible = false;
        AddWeightDialogViewModel = null;
    }

    [RelayCommand]
    private void ShowEditWeightDialog(WeightTracker entry)
    {
        AddWeightDialogViewModel = new AddWeightDialogViewModel(entry);
        SetupAddWeightDialog(AddWeightDialogViewModel);
    }

    [RelayCommand]
    private void RemoveWeight(WeightTracker entry)
    {
        ShowConfirm(Prompt("Confirm_Weight"), () => DeleteWeight(entry));
    }

    private async Task DeleteWeight(WeightTracker entry)
    {
        using var db = new UserContext();
        var existing = await db.Weight.FindAsync(entry.Id);
        if (existing == null)
        {
            return;
        }

        var days = await db.Day.Where(day => EF.Property<int?>(day, "WeightId") == entry.Id).ToListAsync();
        var replacement = await db.Weight
            .Where(weight => weight.Id != entry.Id)
            .OrderByDescending(weight => weight.Created)
            .FirstOrDefaultAsync();
        foreach (var day in days)
        {
            day.Weight = replacement;
        }

        db.Weight.Remove(existing);
        await db.SaveChangesAsync();
        LoadWeights();
    }

    private void ShowConfirm(string message, Func<Task> onConfirmed)
    {
        var dialog = new ConfirmDialogViewModel { Message = message };
        dialog.OnSaved += confirmed =>
        {
            HideConfirm();
            _ = RunConfirmed(onConfirmed);
        };
        dialog.OnCancel += HideConfirm;
        ConfirmDialogViewModel = dialog;
        IsConfirmDialogVisible = true;
    }

    private void HideConfirm()
    {
        IsConfirmDialogVisible = false;
        ConfirmDialogViewModel = null;
    }

    private async Task RunConfirmed(Func<Task> onConfirmed)
    {
        try
        {
            await onConfirmed();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Confirmed action failed");
        }
    }

    private static string Prompt(string key)
    {
        return Resources.ResourceManager.GetString(key, Resources.Culture) ?? key;
    }
}

