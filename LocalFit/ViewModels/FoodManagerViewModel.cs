using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalFit.Lang;
using LocalFit.Lib.DataBase;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace LocalFit.ViewModels;

public partial class FoodManagerViewModel : ObservableObject
{
    [ObservableProperty]
    private int page = 0;

    private int size = 10;

    [ObservableProperty]
    private ObservableCollection<FoodPresets> foods = new();

    public bool IsFoodListEmpty => Foods.Count == 0;

    partial void OnFoodsChanged(ObservableCollection<FoodPresets> value)
    {
        OnPropertyChanged(nameof(IsFoodListEmpty));
    }

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private bool showDeleted;

    [ObservableProperty]
    private bool isEditFoodDialogVisible;

    [ObservableProperty]
    private EditFoodDialogViewModel? editFoodDialogViewModel;

    [ObservableProperty]
    private bool isConfirmDialogVisible;

    [ObservableProperty]
    private ConfirmDialogViewModel? confirmDialogViewModel;

    private List<FoodPresets> allFoods = new();

    public FoodManagerViewModel(MainViewModel mainViewModel)
    {
        _ = LoadFoodsSafe();
    }

    private async Task LoadFoodsSafe()
    {
        try
        {
            await LoadFoods();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to load foods");
        }
    }


    public int PageDisplay => Page + 1;

    partial void OnPageChanged(int value)
    {
        OnPropertyChanged(nameof(PageDisplay));
        FilterFoods();
    }

    partial void OnShowDeletedChanged(bool value)
    {
        Page = 0;
        _ = LoadFoodsSafe();
    }

    partial void OnSearchTextChanged(string value)
    {
        Page = 0;
        FilterFoods();
    }

    private async Task LoadFoods()
    {
        using var db = new UserContext();
        allFoods = ShowDeleted
            ? await db.GetDeletedFoodPresetsAsync()
            : await db.GetActiveFoodPresetsAsync(orderByUseCount: false);
        FilterFoods();
    }

    private List<FoodPresets> MatchingFoods()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            return allFoods;
        }

        return allFoods
            .Where(f => f.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private void FilterFoods()
    {
        var paginated = MatchingFoods().Skip(Page * size).Take(size).ToList();
        Foods = new ObservableCollection<FoodPresets>(paginated);
    }

    private void SetupEditFoodDialog(EditFoodDialogViewModel dialogViewModel)
    {
        dialogViewModel.OnSaved += async (preset) =>
        {
            try
            {
                await LoadFoods();
                IsEditFoodDialogVisible = false;
                EditFoodDialogViewModel = null;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to refresh foods after saving a preset");
            }
        };
        dialogViewModel.OnCancel += () =>
        {
            IsEditFoodDialogVisible = false;
            EditFoodDialogViewModel = null;
        };
        IsEditFoodDialogVisible = true;
    }

    [RelayCommand]
    private void ShowAddFoodDialog()
    {
        EditFoodDialogViewModel = new EditFoodDialogViewModel();
        SetupEditFoodDialog(EditFoodDialogViewModel);
    }

    [RelayCommand]
    private void ShowEditFoodDialog(FoodPresets preset)
    {
        EditFoodDialogViewModel = new EditFoodDialogViewModel(preset);
        SetupEditFoodDialog(EditFoodDialogViewModel);
    }

    [RelayCommand]
    private void HideEditFoodDialog()
    {
        IsEditFoodDialogVisible = false;
        EditFoodDialogViewModel = null;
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

    [RelayCommand]
    private void ToggleDeleted()
    {
        ShowDeleted = !ShowDeleted;
    }

    [RelayCommand]
    private async Task Restore(FoodPresets preset)
    {
        try
        {
            using var db = new UserContext();
            var presetEntity = await db.FoodPresets.FindAsync(preset.Id);
            if (presetEntity != null)
            {
                presetEntity.IsDeleted = false;
                presetEntity.Updated = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }
            await LoadFoods();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to restore food preset");
        }
    }

    [RelayCommand]
    private void Remove(FoodPresets preset)
    {
        ShowConfirm(Prompt("Confirm_Preset"), () => DeletePreset(preset));
    }

    private async Task DeletePreset(FoodPresets preset)
    {
        using var db = new UserContext();
        var presetEntity = await db.FoodPresets.FindAsync(preset.Id);
        if (presetEntity != null)
        {
            presetEntity.IsDeleted = true;
            presetEntity.Updated = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
        await LoadFoods();
    }

    private static string Prompt(string key)
    {
        return Resources.ResourceManager.GetString(key, Resources.Culture) ?? key;
    }

    private void ChangePage(int offset)
    {
        if (offset < 0 && Page > 0)
        {
            Page--;
        }
        else if (offset > 0)
        {
            var totalPages = (int)Math.Ceiling((double)MatchingFoods().Count / size);
            if (Page < totalPages - 1)
            {
                Page++;
            }
        }
    }

    [RelayCommand]
    private void PreviousPage()
    {
        ChangePage(-1);
    }

    [RelayCommand]
    private void NextPage()
    {
        ChangePage(1);
    }
}
