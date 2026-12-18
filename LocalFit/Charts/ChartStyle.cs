using LiveChartsCore.SkiaSharpView;
using System;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace LocalFit.Charts;

public static class ChartStyle
{
    public const string Dark = "#222222";
    public const string Light = "#DDDDDD";
    public const string White = "#FFFFFF";
    public const string CalorieWarning = "#FFE53935";

    public const byte SeparatorAlpha = 40;

    public static readonly SKColor DarkColor = SKColor.Parse(Dark);
    public static readonly SKColor LightColor = SKColor.Parse(Light);
    public static readonly SKColor WhiteColor = SKColor.Parse(White);
    public static readonly SKColor CalorieWarningColor = SKColor.Parse(CalorieWarning);

    public static Axis[] DateAxis()
    {
        return
        [
            new DateTimeAxis(TimeSpan.FromDays(1), date => date.ToString("MMM d"))
            {
                LabelsPaint = new SolidColorPaint(LightColor),
                SeparatorsPaint = new SolidColorPaint(LightColor.WithAlpha(SeparatorAlpha)),
                TextSize = 12
            }
        ];
    }

    public static Axis[] ValueAxis()
    {
        return
        [
            new Axis
            {
                LabelsPaint = new SolidColorPaint(LightColor),
                SeparatorsPaint = new SolidColorPaint(LightColor.WithAlpha(SeparatorAlpha)),
                TextSize = 12
            }
        ];
    }
}
