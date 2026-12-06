using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalFit.Lib.Migrations
{
    /// <inheritdoc />
    public partial class SnapshotFoodEatenNutrition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BaseCalories",
                table: "FoodEaten",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "BaseCarbs",
                table: "FoodEaten",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "BaseFat",
                table: "FoodEaten",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "BaseProtein",
                table: "FoodEaten",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "BaseSugar",
                table: "FoodEaten",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Unit",
                table: "FoodEaten",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                DELETE FROM "FoodEaten" WHERE "DayTrackerDate" IS NULL;
                UPDATE "FoodEaten"
                SET "Unit" = (SELECT "Unit" FROM "FoodPresets" WHERE "FoodPresets"."Id" = "FoodEaten"."PresetId"),
                    "BaseCalories" = (SELECT "Calories" FROM "FoodPresets" WHERE "FoodPresets"."Id" = "FoodEaten"."PresetId"),
                    "BaseProtein" = (SELECT "Protein" FROM "FoodPresets" WHERE "FoodPresets"."Id" = "FoodEaten"."PresetId"),
                    "BaseFat" = (SELECT "Fat" FROM "FoodPresets" WHERE "FoodPresets"."Id" = "FoodEaten"."PresetId"),
                    "BaseCarbs" = (SELECT "Carbs" FROM "FoodPresets" WHERE "FoodPresets"."Id" = "FoodEaten"."PresetId"),
                    "BaseSugar" = (SELECT "Sugar" FROM "FoodPresets" WHERE "FoodPresets"."Id" = "FoodEaten"."PresetId")
                WHERE EXISTS (SELECT 1 FROM "FoodPresets" WHERE "FoodPresets"."Id" = "FoodEaten"."PresetId");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BaseCalories",
                table: "FoodEaten");

            migrationBuilder.DropColumn(
                name: "BaseCarbs",
                table: "FoodEaten");

            migrationBuilder.DropColumn(
                name: "BaseFat",
                table: "FoodEaten");

            migrationBuilder.DropColumn(
                name: "BaseProtein",
                table: "FoodEaten");

            migrationBuilder.DropColumn(
                name: "BaseSugar",
                table: "FoodEaten");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "FoodEaten");
        }
    }
}
