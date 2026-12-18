using Avalonia.Data.Converters;
using LocalFit.Lang;
using LocalFit.Lib.Charts;
using System;
using System.Globalization;

namespace LocalFit.Converters;

public class ChartRangeDisplayConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not ChartRange range)
        {
            return string.Empty;
        }

        var key = range switch
        {
            ChartRange.Week => "ChartRange_Week",
            ChartRange.Month => "ChartRange_Month",
            ChartRange.Quarter => "ChartRange_Quarter",
            ChartRange.All => "ChartRange_All",
            _ => null
        };
        if (key == null)
        {
            return string.Empty;
        }

        return Resources.ResourceManager.GetString(key, Resources.Culture) ?? key;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
