using System.Windows.Media;
using CadMate.SymbolLibrary.Contracts;
using CadMate.SymbolLibrary.Core.Catalog;

namespace CadMate.SymbolLibrary.Wpf.ViewModels;

public sealed class SymbolItemViewModel
{
    public SymbolItemViewModel(SymbolInfo info, ImageSource thumbnail)
    {
        Info = info;
        Thumbnail = thumbnail;
        Placement = new SymbolPlacement(info.SymbolId, info.Name, info.FilePath, null,
                                        info.Units, info.Width, info.Height);
    }

    public SymbolInfo Info { get; }
    public string Name => Info.Name;
    public string ToolTipText => string.IsNullOrEmpty(Info.Category)
        ? $"{Info.Name}  ({Info.Width:0} x {Info.Height:0} {Info.Units})"
        : $"{Info.Name}  [{Info.Category}]  ({Info.Width:0} x {Info.Height:0} {Info.Units})";
    public ImageSource Thumbnail { get; }
    public SymbolPlacement Placement { get; }
}