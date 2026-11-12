# CadMate Symbol Library

A WPF symbol panel with search, drag-and-drop onto a DXF drawing, and mouse-wheel zoom.
.NET 8, netDxf.netstandard 3.0.1.

## Run
1. Build with `dotnet build`, then run `CadMate.SymbolLibrary.TestHost` (or press F5 in Visual Studio).
2. The panel asks for the symbols folder once at start-up (`03_Sample_Symbols`). The "Folder..." button changes it later.
3. Click "Open drawing..." and choose `04_Sample_Drawing/Sample_Floor_Plan.dxf`.
4. Drag a symbol from the panel onto the drawing. Scroll the mouse wheel to zoom around the cursor.
   "Fit to window" resets the view, and the middle mouse button pans.

## Projects
- **CadMate.SymbolLibrary.Core**: no UI. DXF reading (LINE, CIRCLE, ARC, LWPOLYLINE with bulges, TEXT, nested INSERT), catalog scan, search, and the contract (`SymbolPlacement.cs`; only its namespace was changed).
- **CadMate.SymbolLibrary.Wpf**: `SymbolLibraryPanel` (UserControl, MVVM with CommunityToolkit.Mvvm), geometry and thumbnail rendering, and the drag source.
- **CadMate.SymbolLibrary.TestHost**: demo window with `DrawingCanvas` (drop target, zoom, pan).

## Design notes
- The panel and the drawing area communicate only through `SymbolPlacement` in the drag data (`SymbolDragFormat.Name`). On drop, the drawing area re-reads the DXF from `SourceFile`, not from the panel's memory.
- Arcs, circles and bulges are flattened to points in Core, so the geometry is UI-independent. The Y axis is flipped once, when the WPF geometry is built.
- Dropped symbols are scaled by a unit factor (symbol units / drawing units), so a 900 mm door is 900 mm on the plan. The centre of the symbol's bounding box lands on the drop point.
- Files that cannot be read are skipped, logged to the Output window, and counted in the panel's status line.
- Not handled: MTEXT, hatches, splines, ellipses, layer colours and visibility, extrusion normals.
