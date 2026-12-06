using Avalonia.Data.Converters;
using LocalFit.Lang;
using LocalFit.Lib.DataBase;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace LocalFit.Converters;

public class FoodUnitDisplayConverter : IValueConverter, IMultiValueConverter
{
    public const string PerParameter = "per";
    public const string ShortParameter = "short";
    public const string NameParameter = "name";
    public const string AmountParameter = "amount";

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not FoodUnit unit)
        {
            return string.Empty;
        }

        return Format(unit, parameter as string, amount: null);
    }

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2 || values[1] is not FoodUnit unit)
        {
            return string.Empty;
        }

        decimal? amount = values[0] switch
        {
            decimal decimalAmount => decimalAmount,
            double doubleAmount => (decimal)doubleAmount,
            _ => null
        };
        return Format(unit, AmountParameter, amount);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    public object? ConvertBack(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    public static string Format(FoodUnit unit, string? mode, decimal? amount)
    {
        return mode switch
        {
            ShortParameter => unit == FoodUnit.Gram100 ? Text("FoodUnit_Grams") : Text("FoodUnit_Piece"),
            NameParameter => unit == FoodUnit.Gram100 ? Text("FoodUnit_Per100g") : Text("FoodUnit_Piece"),
            AmountParameter => FormatAmount(unit, amount ?? 0),
            _ => unit == FoodUnit.Gram100 ? Text("FoodUnit_Per100g") : Text("FoodUnit_PerPiece")
        };
    }

    private static string FormatAmount(FoodUnit unit, decimal amount)
    {
        if (unit == FoodUnit.Gram100)
        {
            return $"{amount:F0}{Text("FoodUnit_Grams")}";
        }

        var label = amount == 1 ? Text("FoodUnit_Piece") : Text("FoodUnit_Pieces");
        return $"{amount:F0} {label}";
    }

    private static string Text(string key)
    {
        return Resources.ResourceManager.GetString(key, Resources.Culture) ?? key;
    }
}
