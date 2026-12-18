using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using LocalFit.Charts;
using LocalFit.Lang;
using LocalFit.Lib;
using LocalFit.Lib.Charts;
using LocalFit.Lib.DataBase;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LocalFit.ViewModels;

public partial class DayTrackerViewModel : ObservableObject
{
    /// <summary>
    /// defaults to current, can navigate days -> add option to just pick date?
    /// </summary>
    [ObservableProperty]
    private DayTracker current;

    public bool IsViewingToday => Current?.Date == DateOnly.FromDateTime(DateTime.Now);

    partial void OnCurrentChanged(DayTracker value)
    {
        suppressCalendarChange = true;
        SelectedCalendarDate = value.Date.ToDateTime(TimeOnly.MinValue);
        suppressCalendarChange = false;
        OnPropertyChanged(nameof(IsViewingToday));
        GoalNutrition = CalculateGoalNutrition();
        Update();
    }

    [ObservableProperty]
    private DateTime? selectedCalendarDate;

    private bool suppressCalendarChange;

    partial void OnSelectedCalendarDateChanged(DateTime? value)
    {
        if (suppressCalendarChange || value == null || Current == null)
        {
            return;
        }

        var date = DateOnly.FromDateTime(value.Value);
        if (Current.Date == date)
        {
            return;
        }

        _ = NavigateToDate(date);
    }

    [ObservableProperty]
    private ObservableCollection<FoodEaten> eaten = new();

    public bool IsFoodListEmpty => Eaten.Count == 0;

    partial void OnEatenChanged(ObservableCollection<FoodEaten> value)
    {
        value.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsFoodListEmpty));
        OnPropertyChanged(nameof(IsFoodListEmpty));
    }

    [ObservableProperty]
    private bool isAddFoodDialogVisible;

    public decimal TotalCalories => Current?.TotalCalories() ?? 0;
    public decimal TotalProtein => Current?.TotalProtein() ?? 0;
    public decimal TotalFat => Current?.TotalFat() ?? 0;
    public decimal TotalCarbs => Current?.TotalCarbs() ?? 0;
    public decimal TotalSugar => Current?.TotalSugar() ?? 0;

    [ObservableProperty]
    private NutritionResult goalNutrition = new();

    public string CaloriesDisplay => GetDisplay(TotalCalories, GoalNutrition.Calories);
    public string ProteinDisplay => GetDisplay(TotalProtein, GoalNutrition.ProteinGrams);
    public string FatDisplay => GetDisplay(TotalFat, GoalNutrition.FatGrams);
    public string CarbsDisplay => GetDisplay(TotalCarbs, GoalNutrition.CarbsGrams);
    public string SugarDisplay => $"{TotalSugar:F0}";

    public string CaloriesForegroundColor => GetForegroundColor(TotalCalories, GoalNutrition.Calories);

    private static string GetDisplay(decimal current, decimal goal)
    {
        if (goal <= 0) return $"{current:F0}";
        return $"{current:F0}/{goal:F0}";
    }

    private static string GetForegroundColor(decimal current, decimal goal)
    {
        // Show red text when exceeding goal
        if (goal > 0 && current > goal)
            return "#FFE53935";
        return "#FFFFFF";
    }

    [ObservableProperty]
    private AddFoodDialogViewModel? addFoodDialogViewModel;

    [ObservableProperty]
    private bool isEditEatenFoodDialogVisible;

    [ObservableProperty]
    private EditEatenFoodDialogViewModel? editEatenFoodDialogViewModel;

    [ObservableProperty]
    private bool isConfirmDialogVisible;

    [ObservableProperty]
    private ConfirmDialogViewModel? confirmDialogViewModel;

    [ObservableProperty]
    private bool isCalorieChartVisible;

    [ObservableProperty]
    private ChartRange selectedRange = ChartRange.Month;

    public ChartRange[] Ranges { get; } = Enum.GetValues<ChartRange>();

    [ObservableProperty]
    private ISeries[] calorieSeries = [];

    [ObservableProperty]
    private Axis[] calorieXAxes = ChartStyle.DateAxis();

    [ObservableProperty]
    private Axis[] calorieYAxes = ChartStyle.ValueAxis();


    private NutritionResult CalculateGoalNutrition()
    {
        return BMRCalculator.CalculateDailyNutrition(Current?.Weight, Current?.Goal);
    }

    private Task NavigateToDay(int dayOffset)
    {
        return NavigateToDate(Current.Date.AddDays(dayOffset));
    }

    private async Task NavigateToDate(DateOnly targetDate)
    {
        using var db = new UserContext();
        var day = await db.Day.Include(x => x.FoodsEaten)
            .ThenInclude(x => x.Preset)
            .Include(x => x.Goal)
            .Include(x => x.Weight)
            .FirstOrDefaultAsync(x => x.Date == targetDate);
        if (day == null)
        {
            day = new DayTracker
            {
                Date = targetDate,
                // set to current if this was missing
                Weight = db.GetLatestWeight(),
                Goal = db.GetLatestGoal()
            };
            db.Day.Add(day);
            await db.SaveChangesAsync();
        }
        Current = day;
        Eaten = new ObservableCollection<FoodEaten>(Current.FoodsEaten);
    }

    public DayTrackerViewModel(MainViewModel mainViewModel)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        using var db = new UserContext();
        var day = db.Day.Include(x => x.FoodsEaten).ThenInclude(x => x.Preset).FirstOrDefault(x => x.Date == today);
        if (day == null)
        {
            day = new DayTracker
            {
                Date = today,
            };
            db.Day.Add(day);
        }
        // always update to latest weight/goal on daily but not on nav
        day.Weight = db.GetLatestWeight();
        day.Goal = db.GetLatestGoal();
        Current = day;
        Eaten = new ObservableCollection<FoodEaten>(Current.FoodsEaten);
        db.SaveChanges();
    }

    private void SetupAddFoodDialog(AddFoodDialogViewModel dialogViewModel)
    {
        dialogViewModel.OnFoodSelected += async (preset, amount) =>
        {
            try
            {
                await AddFoodToDay(preset, amount);
                HideAddFoodDialog();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to add food to the day");
            }
        };
        dialogViewModel.OnCancel += HideAddFoodDialog;
        IsAddFoodDialogVisible = true;
    }

    [RelayCommand]
    private void ShowAddFoodDialog()
    {
        AddFoodDialogViewModel = new AddFoodDialogViewModel();
        SetupAddFoodDialog(AddFoodDialogViewModel);
    }

    [RelayCommand]
    private void HideAddFoodDialog()
    {
        IsAddFoodDialogVisible = false;
        AddFoodDialogViewModel = null;
    }

    private async Task AddFoodToDay(FoodPresets preset, decimal amount)
    {
        using var db = new UserContext();
        var presetEntity = await db.FoodPresets.FindAsync(preset.Id);
        if (presetEntity == null) return;

        presetEntity.UseCount++;
        presetEntity.LastAmount = amount;
        presetEntity.Updated = DateTime.UtcNow;

        var foodEaten = new FoodEaten
        {
            Preset = presetEntity,
            PresetId = presetEntity.Id,
            DayTrackerDate = Current.Date,
            Amount = amount,
            Unit = presetEntity.Unit,
            BaseCalories = presetEntity.Calories,
            BaseProtein = presetEntity.Protein,
            BaseFat = presetEntity.Fat,
            BaseCarbs = presetEntity.Carbs,
            BaseSugar = presetEntity.Sugar
        };
        db.FoodEaten.Add(foodEaten);
        await db.SaveChangesAsync();

        Current.FoodsEaten.Add(foodEaten);
        Eaten.Add(foodEaten);
        Update();
    }

    private void Update()
    {
        OnPropertyChanged(nameof(TotalCalories));
        OnPropertyChanged(nameof(TotalProtein));
        OnPropertyChanged(nameof(TotalFat));
        OnPropertyChanged(nameof(TotalCarbs));
        OnPropertyChanged(nameof(TotalSugar));
        OnPropertyChanged(nameof(CaloriesDisplay));
        OnPropertyChanged(nameof(ProteinDisplay));
        OnPropertyChanged(nameof(FatDisplay));
        OnPropertyChanged(nameof(CarbsDisplay));
        OnPropertyChanged(nameof(SugarDisplay));
        OnPropertyChanged(nameof(CaloriesForegroundColor));
        if (IsCalorieChartVisible)
        {
            LoadCalorieChart();
        }
    }

    partial void OnSelectedRangeChanged(ChartRange value)
    {
        if (IsCalorieChartVisible)
        {
            LoadCalorieChart();
        }
    }

    [RelayCommand]
    private void ToggleCalorieChart()
    {
        IsCalorieChartVisible = !IsCalorieChartVisible;
        if (IsCalorieChartVisible)
        {
            LoadCalorieChart();
        }
    }

    private void LoadCalorieChart()
    {
        using var db = new UserContext();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var start = ChartData.RangeStart(SelectedRange, today)
            ?? db.Day.OrderBy(day => day.Date).Select(day => (DateOnly?)day.Date).FirstOrDefault()
            ?? today;
        var days = db.Day
            .Include(day => day.FoodsEaten)
            .Include(day => day.Weight)
            .Include(day => day.Goal)
            .Where(day => day.Date >= start && day.Date <= today)
            .ToList();
        var rows = ChartData.DailyCalories(days, start, today);

        var withinGoal = new List<DateTimePoint>();
        var overGoal = new List<DateTimePoint>();
        var goalLine = new List<DateTimePoint>();
        foreach (var row in rows)
        {
            var date = row.Date.ToDateTime(TimeOnly.MinValue);
            var calories = (double)row.Calories;
            if (row.Goal is decimal goalCalories && row.Calories > goalCalories)
            {
                overGoal.Add(new DateTimePoint(date, calories));
            }
            else
            {
                withinGoal.Add(new DateTimePoint(date, calories));
            }

            if (row.Goal is decimal goal)
            {
                goalLine.Add(new DateTimePoint(date, (double)goal));
            }
        }

        CalorieSeries =
        [
            new ColumnSeries<DateTimePoint>
            {
                Name = Prompt("Chart_Calories"),
                Values = withinGoal,
                Fill = new SolidColorPaint(ChartStyle.LightColor),
                Stroke = null,
                IgnoresBarPosition = true
            },
            new ColumnSeries<DateTimePoint>
            {
                Values = overGoal,
                Fill = new SolidColorPaint(ChartStyle.CalorieWarningColor),
                Stroke = null,
                IgnoresBarPosition = true
            },
            new StepLineSeries<DateTimePoint>
            {
                Values = goalLine,
                Stroke = new SolidColorPaint(ChartStyle.WhiteColor)
                {
                    StrokeThickness = 2,
                    PathEffect = new DashEffect([6f, 6f])
                },
                Fill = null,
                GeometrySize = 0
            }
        ];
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
    private void RemoveFood(FoodEaten food)
    {
        ShowConfirm(Prompt("Confirm_Food"), () => DeleteFood(food));
    }

    private async Task DeleteFood(FoodEaten food)
    {
        using var db = new UserContext();
        var entry = await db.FoodEaten.FindAsync(food.Id);
        if (entry != null)
        {
            db.FoodEaten.Remove(entry);
            await db.SaveChangesAsync();
        }

        Current.FoodsEaten.Remove(food);
        Eaten.Remove(food);
        Update();
    }

    private static string Prompt(string key)
    {
        return Resources.ResourceManager.GetString(key, Resources.Culture) ?? key;
    }

    [RelayCommand]
    private async Task LastDay()
    {
        await NavigateToDay(-1);
    }

    [RelayCommand]
    private async Task NextDay()
    {
        await NavigateToDay(1);
    }

    [RelayCommand]
    private Task GoToToday()
    {
        return NavigateToDate(DateOnly.FromDateTime(DateTime.Now));
    }

    private void SetupEditEatenFoodDialog(EditEatenFoodDialogViewModel dialogViewModel)
    {
        dialogViewModel.OnSaved += (foodEaten) =>
        {
            // Update the item in the collection
            var index = Eaten.IndexOf(foodEaten);
            if (index >= 0)
            {
                Eaten[index] = foodEaten;
            }
            IsEditEatenFoodDialogVisible = false;
            EditEatenFoodDialogViewModel = null;
            Update();
        };
        dialogViewModel.OnCancel += () =>
        {
            IsEditEatenFoodDialogVisible = false;
            EditEatenFoodDialogViewModel = null;
        };
        IsEditEatenFoodDialogVisible = true;
    }

    [RelayCommand]
    private void ShowEditEatenFoodDialog(FoodEaten foodEaten)
    {
        EditEatenFoodDialogViewModel = new EditEatenFoodDialogViewModel(foodEaten);
        SetupEditEatenFoodDialog(EditEatenFoodDialogViewModel);
    }

    [RelayCommand]
    private void HideEditEatenFoodDialog()
    {
        IsEditEatenFoodDialogVisible = false;
        EditEatenFoodDialogViewModel = null;
    }
}
