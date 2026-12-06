using Microsoft.EntityFrameworkCore;

namespace LocalFit.Lib.DataBase;

public class UserContext : DbContext
{
    public DbSet<FoodPresets> FoodPresets { get; set; }
    public DbSet<FoodEaten> FoodEaten { get; set; }
    public DbSet<WeightTracker> Weight { get; set; }
    public DbSet<DayTracker> Day { get; set; }
    public DbSet<FitnessGoal> Goal { get; set; }
    public UserContext(string db = "database.db")
    {
        var local = Environment.SpecialFolder.LocalApplicationData;
        string basedir = AppContext.BaseDirectory; // might have to use this on android?
        var folder = Path.Combine(Environment.GetFolderPath(local), "LocalFit");
        Directory.CreateDirectory(folder);
        DbPath = Path.Combine(folder, db);
    }

    public string DbPath { get; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite($"Data Source={DbPath}");
        base.OnConfiguring(options);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
    }
}

public class FoodPresets
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Calories { get; set; }
    public decimal Fat { get; set; }
    public decimal Protein { get; set; }
    public decimal Carbs { get; set; }
    public decimal Sugar { get; set; }
    public FoodUnit Unit { get; set; } = FoodUnit.Gram100;
    public int UseCount { get; set; } = 0;
    public decimal? LastAmount { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;

    public string UnitDisplay => Unit == FoodUnit.Gram100 ? "/100g" : "/piece";
}

public class FoodEaten
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public int PresetId { get; set; }
    public FoodPresets Preset { get; set; } = null!;
    public DateOnly? DayTrackerDate { get; set; }
    public FoodUnit Unit { get; set; }
    public decimal BaseCalories { get; set; }
    public decimal BaseProtein { get; set; }
    public decimal BaseFat { get; set; }
    public decimal BaseCarbs { get; set; }
    public decimal BaseSugar { get; set; }
    public decimal Calories => BaseCalories * DayTracker.GetMultiplier(Unit, Amount);
    public decimal Protein => BaseProtein * DayTracker.GetMultiplier(Unit, Amount);
    public decimal Fat => BaseFat * DayTracker.GetMultiplier(Unit, Amount);
    public decimal Carbs => BaseCarbs * DayTracker.GetMultiplier(Unit, Amount);
    public decimal Sugar => BaseSugar * DayTracker.GetMultiplier(Unit, Amount);
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;

    public string AmountDisplay => Unit == FoodUnit.Gram100
        ? $"{Amount:F0}g"
        : $"{Amount:F0} piece{(Amount == 1 ? "" : "s")}";
}
public enum FoodUnit
{
    Gram100,
    Piece,
}

public class WeightTracker
{
    public int Id { get; set; }

    /// <summary>
    /// should be static, just in case person grows I guess
    /// </summary>
    public decimal Height { get; set; }
    public decimal Weight { get; set; }
    public DateOnly BirthDate { get; set; }
    public string? Note { get; set; }
    public byte[]? Image { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;

    public int Age
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var age = today.Year - BirthDate.Year;
            if (today < BirthDate.AddYears(age))
            {
                age--;
            }

            return age;
        }
    }
}

[PrimaryKey(nameof(Date))]
public class DayTracker
{
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public List<FoodEaten> FoodsEaten { get; set; } = new();

    public FitnessGoal? Goal { get; set; }
    public WeightTracker? Weight { get; set; }

    public decimal TotalCalories() => FoodsEaten.Sum(x => x.Calories);
    public decimal TotalFat() => FoodsEaten.Sum(x => x.Fat);
    public decimal TotalProtein() => FoodsEaten.Sum(x => x.Protein);
    public decimal TotalCarbs() => FoodsEaten.Sum(x => x.Carbs);
    public decimal TotalSugar() => FoodsEaten.Sum(x => x.Sugar);

    public static decimal GetMultiplier(FoodUnit unit, decimal amount)
    {
        return unit switch
        {
            FoodUnit.Gram100 => amount / 100,
            FoodUnit.Piece => amount,
            _ => amount
        };
    }
}


public class FitnessGoal
{
    public int Id { get; set; }
    public CalorieGoal Goal { get; set; }
    public FitnessLevel FitLevel { get; set; }
    public Sex Sex { get; set; }
    public DietType DietType { get; set; } = DietType.Balanced;
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
}