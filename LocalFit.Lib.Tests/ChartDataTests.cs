using LocalFit.Lib;
using LocalFit.Lib.Charts;
using LocalFit.Lib.DataBase;
using Xunit;

namespace LocalFit.Lib.Tests;

public class ChartDataTests
{
    private static readonly DateOnly Today = new(2026, 12, 18);

    [Fact]
    public void RangeStart_CoversTheInclusiveWindow()
    {
        Assert.Equal(Today.AddDays(-6), ChartData.RangeStart(ChartRange.Week, Today));
        Assert.Equal(Today.AddDays(-29), ChartData.RangeStart(ChartRange.Month, Today));
        Assert.Equal(Today.AddDays(-89), ChartData.RangeStart(ChartRange.Quarter, Today));
        Assert.Null(ChartData.RangeStart(ChartRange.All, Today));
    }

    [Fact]
    public void DailyCalories_FillsMissingDaysWithZeroAndNoGoal()
    {
        var from = new DateOnly(2026, 12, 16);
        var logged = new DayTracker
        {
            Date = new DateOnly(2026, 12, 17),
            FoodsEaten =
            [
                new FoodEaten
                {
                    Amount = 1,
                    Unit = FoodUnit.Piece,
                    BaseCalories = 400
                }
            ]
        };

        var rows = ChartData.DailyCalories([logged], from, Today);

        Assert.Equal(3, rows.Count);
        Assert.Equal(new DailyCalories(from, 0, null), rows[0]);
        Assert.Equal(new DailyCalories(logged.Date, 400, null), rows[1]);
        Assert.Equal(new DailyCalories(Today, 0, null), rows[2]);
    }

    [Fact]
    public void DailyCalories_UsesTheDaysOwnGoal()
    {
        var day = new DayTracker
        {
            Date = Today,
            Weight = new WeightTracker
            {
                Weight = 80,
                Height = 180,
                BirthDate = Today.AddYears(-30)
            },
            Goal = new FitnessGoal
            {
                Sex = Sex.Male,
                FitLevel = FitnessLevel.Sedentary,
                Goal = CalorieGoal.Maintenance,
                DietType = DietType.Balanced
            },
            FoodsEaten =
            [
                new FoodEaten
                {
                    Amount = 100,
                    Unit = FoodUnit.Gram100,
                    BaseCalories = 250
                }
            ]
        };

        var rows = ChartData.DailyCalories([day], Today, Today);
        var expectedGoal = BMRCalculator.CalculateDailyNutrition(day.Weight, day.Goal).Calories;

        Assert.Equal(250, rows[0].Calories);
        Assert.Equal(expectedGoal, rows[0].Goal);
        Assert.True(rows[0].Goal > 0);
    }

    [Fact]
    public void WeightPoints_DropsEarlierEntriesAndSortsByCreated()
    {
        var start = new DateOnly(2026, 12, 10);
        var older = Entry(new DateOnly(2026, 12, 1), 90, id: 1);
        var laterSameDay = Entry(new DateOnly(2026, 12, 10), 81, id: 3, hour: 18);
        var earlierSameDay = Entry(new DateOnly(2026, 12, 10), 82, id: 2, hour: 8);
        var newest = Entry(new DateOnly(2026, 12, 18), 80, id: 4);

        var points = ChartData.WeightPoints([newest, older, laterSameDay, earlierSameDay], start);

        Assert.Equal(
            [
                new WeightPoint(new DateOnly(2026, 12, 10), 82),
                new WeightPoint(new DateOnly(2026, 12, 10), 81),
                new WeightPoint(new DateOnly(2026, 12, 18), 80)
            ],
            points);
    }

    private static WeightTracker Entry(DateOnly date, decimal weight, int id, int hour = 12)
    {
        var created = DateTime.SpecifyKind(date.ToDateTime(new TimeOnly(hour, 0)), DateTimeKind.Local);
        return new WeightTracker
        {
            Id = id,
            Weight = weight,
            Created = created
        };
    }
}
