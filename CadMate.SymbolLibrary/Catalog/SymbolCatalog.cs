using CadMate.SymbolLibrary.Core.Drawing;

namespace CadMate.SymbolLibrary.Core.Catalog;

public sealed record SymbolInfo(
    string SymbolId, string Name, string Category, string FilePath,
    string Units, double Width, double Height);

public sealed record CatalogEntry(SymbolInfo Info, SymbolDrawing Drawing);

/// <summary>Symbols that loaded, plus a message for every file that could not be read.</summary>
public sealed record ScanResult(IReadOnlyList<CatalogEntry> Entries, IReadOnlyList<string> Errors);

public static class SymbolCatalog
{
    /// <summary>Loads every *.dxf below the folder, sub-folders included.</summary>
    public static ScanResult Scan(string folder)
    {
        var entries = new List<CatalogEntry>();
        var errors = new List<string>();
        if (!Directory.Exists(folder)) return new ScanResult(entries, errors);

        foreach (var file in Directory.EnumerateFiles(folder, "*.dxf", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(folder, file);
            try
            {
                var drawing = DxfSymbolReader.Load(file);
                string id = Path.ChangeExtension(rel, null)!.Replace('\\', '/');
                string? dir = Path.GetDirectoryName(rel);
                string category = string.IsNullOrEmpty(dir) ? "" : dir.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(file).Replace('_', ' ');

                var info = new SymbolInfo(id, name, category, Path.GetFullPath(file),
                                          drawing.Units, drawing.Width, drawing.Height);
                entries.Add(new CatalogEntry(info, drawing));
            }
            catch (Exception ex)
            {
                // One bad file must not break the library, but the failure is recorded, not hidden.
                errors.Add($"{rel}: {ex.Message}");
            }
        }

        var sorted = entries
            .OrderBy(e => e.Info.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.Info.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new ScanResult(sorted, errors);
    }
}