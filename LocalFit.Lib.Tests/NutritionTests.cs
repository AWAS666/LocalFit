using LocalFit.Lib;
using Xunit;
using LocalFit.Lib.DataBase;

namespace LocalFit.Lib.Tests;

public class NutritionTests
{
    [Fact]
    public void GetMultiplier_Gram100_ScalesByHundredGrams()
    {
        Assert.Equal(2.5m, DayTracker.GetMultiplier(FoodUnit.Gram100, 250));
    }

    [Fact]
    public void GetMultiplier_Piece_UsesTheAmount()
    {
        Assert.Equal(3m, DayTracker.GetMultiplier(FoodUnit.Piece, 3));
    }

    [Fact]
    public void LoggedFood_KeepsItsSnapshot_WhenThePresetChanges()
    {
        var preset = new FoodPresets
        {
            Calories = 200,
            Protein = 20,
            Fat = 10,
            Carbs = 30,
            Sugar = 5,
            Unit = FoodUnit.Gram100
        };
        var eaten = new FoodEaten
        {
            Amount = 150,
            Unit = preset.Unit,
            BaseCalories = preset.Calories,
            BaseProtein = preset.Protein,
            BaseFat = preset.Fat,
            BaseCarbs = preset.Carbs,
            BaseSugar = preset.Sugar,
            Preset = preset
        };
        var day = new DayTracker { FoodsEaten = [eaten] };

        Assert.Equal(300m, eaten.Calories);
        Assert.Equal(30m, eaten.Protein);
        Assert.Equal(15m, eaten.Fat);
        Assert.Equal(45m, eaten.Carbs);
        Assert.Equal(7.5m, eaten.Sugar);
        Assert.Equal(300m, day.TotalCalories());

        preset.Calories = 999;
        preset.Protein = 1;
        preset.Fat = 1;
        preset.Carbs = 1;
        preset.Sugar = 1;

        Assert.Equal(300m, eaten.Calories);
        Assert.Equal(300m, day.TotalCalories());
        Assert.Equal(30m, day.TotalProtein());
        Assert.Equal(15m, day.TotalFat());
        Assert.Equal(45m, day.TotalCarbs());
        Assert.Equal(7.5m, day.TotalSugar());
    }

    [Fact]
    public void Age_CountsWholeYearsAroundTheBirthday()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var turnsThirtyToday = new WeightTracker { BirthDate = today.AddYears(-30) };
        var turnsThirtyTomorrow = new WeightTracker { BirthDate = today.AddYears(-30).AddDays(1) };
        var turnedThirtyYesterday = new WeightTracker { BirthDate = today.AddYears(-30).AddDays(-1) };

        Assert.Equal(30, turnsThirtyToday.Age);
        Assert.Equal(29, turnsThirtyTomorrow.Age);
        Assert.Equal(30, turnedThirtyYesterday.Age);
    }

    [Fact]
    public void Bmi_IsZeroWhenHeightIsNotPositive()
    {
        Assert.Equal(0m, BMRCalculator.BMI(70, 0));
        Assert.Equal(0m, BMRCalculator.BMI(70, -10));
    }

    [Fact]
    public void Bmi_UsesWeightOverHeightSquared()
    {
        var bmi = BMRCalculator.BMI(70, 175);

        Assert.Equal(22.86m, Math.Round(bmi, 2));
    }

    [Fact]
    public void DailyNutrition_ClampsANegativeMacroToZero()
    {
        var result = BMRCalculator.CalculateDailyNutrition(
            weightKg: 40,
            heightCm: 140,
            age: 80,
            sex: Sex.Female,
            fitnessLevel: FitnessLevel.Sedentary,
            goal: CalorieGoal.AggressiveCut,
            dietType: DietType.HighProtein);

        Assert.Equal(0m, result.CarbsGrams);
        Assert.True(result.ProteinGrams > 0);
        Assert.True(result.FatGrams > 0);
        Assert.True(result.Calories > 0);
    }
}
