using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LocalFit.Charts;
using LocalFit.Lang;
using LocalFit.Lib.Charts;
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

    [ObservableProperty]
    private ChartRange selectedRange = ChartRange.Month;

    public ChartRange[] Ranges { get; } = Enum.GetValues<ChartRange>();

    [ObservableProperty]
    private ISeries[] weightSeries = [];

    [ObservableProperty]
    private Axis[] weightXAxes = ChartStyle.DateAxis();

    [ObservableProperty]
    private Axis[] weightYAxes = ChartStyle.ValueAxis();

    private int weightPointCount;

    private bool didWidenRange;

    public bool HasWeightChart => weightPointCount >= 2;

    public WeightTrackerViewModel(MainViewModel mainViewModel)
    {
        LoadWeights();
    }

    partial void OnSelectedRangeChanged(ChartRange value)
    {
        LoadWeightChart();
    }

    private void LoadWeights()
    {
        using var db = new UserContext();
        Current = db.GetLatestWeight();
        var history = db.Weight.OrderByDescending(x => x.Created).Take(20).ToList();
        WeightHistory = new ObservableCollection<WeightTracker>(history);
        LoadWeightChart();
    }

    private void LoadWeightChart()
    {
        using var db = new UserContext();
        var totalCount = db.Weight.Count();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var start = ChartData.RangeStart(SelectedRange, today);
        var query = db.Weight.AsQueryable();
        if (start is DateOnly from)
        {
            var fromUtc = DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
            query = query.Where(weight => weight.Created >= fromUtc);
        }

        var points = ChartData.WeightPoints(query.ToList(), start);
        if (!didWidenRange && points.Count < 2 && totalCount >= 2 && SelectedRange != ChartRange.All)
        {
            didWidenRange = true;
            SelectedRange = ChartRange.All;
            return;
        }

        didWidenRange = true;
        weightPointCount = totalCount;
        OnPropertyChanged(nameof(HasWeightChart));
        WeightSeries =
        [
            new LineSeries<DateTimePoint>
            {
                Name = Prompt("Chart_Weight"),
                Values = points
                    .Select(point => new DateTimePoint(point.Date.ToDateTime(TimeOnly.MinValue), (double)point.Weight))
                    .ToArray(),
                Stroke = new SolidColorPaint(ChartStyle.LightColor) { StrokeThickness = 3 },
                Fill = null,
                GeometrySize = 8,
                GeometryFill = new SolidColorPaint(ChartStyle.LightColor),
                GeometryStroke = null
            }
        ];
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

