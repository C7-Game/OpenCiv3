using System.Collections.Generic;
using System.Drawing;
using C7GameData;
using Godot;

namespace C7.UIElements.MiniMap;

public partial class MiniMapControls : Control {
	public override void _Ready() {
		MouseFilter = MouseFilterEnum.Stop;
	}

	// Render the viewport bounds as one or more rectangles on the minimap frame
	public static void DrawBounds(MiniMapFrame frame, GameMap map, MapView view) {
		MapView.VisibleRegion vr = view.getVisibleRegion();

		Rectangle box = new(
			vr.upperLeftX,
			vr.upperLeftY,
			vr.lowerRightX - vr.upperLeftX,
			vr.lowerRightY - vr.upperLeftY
		);

		List<MiniMapBounds> bounds = MiniMapCalculator.GenerateBounds(
			miniMapSize: new Size(frame.miniMapSize.X, frame.miniMapSize.Y),
			gameMapSize: new Size(map.numTilesWide, map.numTilesTall),
			visibleArea: box,
			wrapHorizontal: view.wrapHorizontally,
			wrapVertical: view.wrapVertically);

		for (int i = 0; i < MiniMapFrame.NumRectangles; i++) {
			Line2D line = frame.GetLine(i);
			if (i < bounds.Count) {
				bounds[i].Hydrate(line);
				line.Visible = true;
			} else {
				line.Visible = false;
			}
		}
	}
}
