namespace AppShell.Avalonia.Generators.Emission;

using System.Globalization;
using Analysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal static class ConstantExpression
{
    internal static bool TryFormatKey(TypedConstant constant, Compilation compilation, out string key)
    {
        key = string.Empty;
        var keyType = constant.Kind == TypedConstantKind.Type ? constant.Value as ITypeSymbol : constant.Type;
        if (keyType is not null && !GeneratorSymbols.IsAccessible(keyType, compilation))
        {
            return false;
        }

        if (constant.Kind == TypedConstantKind.Type && constant.Value is ITypeSymbol type)
        {
            key = "typeof(" + GeneratorSymbols.TypeName(type) + ")";
            return true;
        }

        var value = constant.Kind is TypedConstantKind.Array or TypedConstantKind.Error
            ? null
            : Format(constant.Type, constant.Value);
        key = value ?? string.Empty;
        return value is not null;
    }

    internal static string? Format(ITypeSymbol? type, object? value)
    {
        if (value is null)
        {
            return type is null ? "null" : "default(" + GeneratorSymbols.TypeName(type) + ")!";
        }

        var literal = value switch
        {
            decimal number => number.ToString(CultureInfo.InvariantCulture) + "M",
            float number when float.IsNaN(number) => "float.NaN",
            float number when float.IsPositiveInfinity(number) => "float.PositiveInfinity",
            float number when float.IsNegativeInfinity(number) => "float.NegativeInfinity",
            float number => number.ToString("R", CultureInfo.InvariantCulture) + "F",
            double number when double.IsNaN(number) => "double.NaN",
            double number when double.IsPositiveInfinity(number) => "double.PositiveInfinity",
            double number when double.IsNegativeInfinity(number) => "double.NegativeInfinity",
            double number => number.ToString("R", CultureInfo.InvariantCulture) + "D",
            bool or char or string or sbyte or byte or short or ushort or int or uint or long or ulong or Enum =>
                SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false),
            _ => null
        };
        return literal is null || type is null ? literal : "(" + GeneratorSymbols.TypeName(type) + ")(" + literal + ")";
    }
}
