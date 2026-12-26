using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace Codenames.Converters;

public sealed class GenderToSymbolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value as string) switch
        {
            "Мужской" => "♂",
            "Женский" => "♀",
            _ => "•"
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}