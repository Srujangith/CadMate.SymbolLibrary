namespace CadMate.SymbolLibrary.Core.Drawing;

public static class UnitConversion
{
    public static double ToMillimetres(string? units) => units?.ToLowerInvariant() switch
    {
        "millimeters" => 1,
        "centimeters" => 10,
        "meters" => 1000,
        "inches" => 25.4,
        "feet" => 304.8,
        _ => 1
    };

    // <summary>Factor that converts a length in <paramref name="from"/> units to <paramref name="to"/> units.</summary>
    public static double Factor(string? from, string? to) => ToMillimetres(from) / ToMillimetres(to);
}