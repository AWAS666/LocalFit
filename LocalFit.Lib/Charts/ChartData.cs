using LocalFit.Lib.DataBase;

namespace LocalFit.Lib.Charts;

public enum ChartRange
{
    Week,
    Month,
    Quarter,
    All
}

public readonly record struct WeightPoint(DateOnly Date, decimal Weight);

public readonly record struct DailyCalories(DateOnly Date, decimal Calories, decimal? Goal);

public static class ChartData
{
    private const int WeekLengthDays = 7;
    private const int MonthLengthDays = 30;
    private const int QuarterLengthDays = 90;

    public static DateOnly? RangeStart(ChartRange range, DateOnly today)
    {
        return range switch
        {
            ChartRange.Week => today.AddDays(-(WeekLengthDays - 1)),
            ChartRange.Month => today.AddDays(-(MonthLengthDays - 1)),
            ChartRange.Quarter => today.AddDays(-(QuarterLengthDays - 1)),
            ChartRange.All => null,
            _ => null
        };
    }

    public static IReadOnlyList<WeightPoint> WeightPoints(IEnumerable<WeightTracker> entries, DateOnly? start)
    {
        return entries
            .Select(entry => (Entry: entry, Date: DateOnly.FromDateTime(entry.Created.ToLocalTime())))
            .Where(item => start == null || item.Date >= start.Value)
            .OrderBy(item => item.Entry.Created)
            .ThenBy(item => item.Entry.Id)
            .Select(item => new WeightPoint(item.Date, item.Entry.Weight))
            .ToList();
    }

    public static IReadOnlyList<DailyCalories> DailyCalories(IEnumerable<DayTracker> days, DateOnly from, DateOnly to)
    {
        var daysByDate = days.ToDictionary(day => day.Date);
        var rows = new List<DailyCalories>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (!daysByDate.TryGetValue(date, out var day))
            {
                rows.Add(new DailyCalories(date, 0, null));
                continue;
            }

            var nutrition = BMRCalculator.CalculateDailyNutrition(day.Weight, day.Goal);
            decimal? goal = nutrition.Calories > 0 ? nutrition.Calories : null;
            rows.Add(new DailyCalories(date, day.TotalCalories(), goal));
        }

        return rows;
    }
}
