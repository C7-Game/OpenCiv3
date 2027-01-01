using C7GameData;
using C7Engine.GameAction;
using Godot;
using System.Drawing;

public partial class MiniMapControls : Control {
	public override void _Ready() {
		MouseFilter = MouseFilterEnum.Stop;
	}

	// Render the viewport bounds as one or more rectangles on the minimap frame
	public static void DrawBounds(MiniMapFrame frame, GameMap map, MapView view) {

		var rectangle_lines =
			MiniMapBoundsCalculator.Generate(
				new Size(frame.miniMapSize.X, frame.miniMapSize.Y),
			 	new Size(map.numTilesWide, map.numTilesTall),
				new Rectangle(
					view.getVisibleRegion().upperLeftX,
					view.getVisibleRegion().upperLeftY,
					view.getVisibleRegion().lowerRightX - view.getVisibleRegion().upperLeftX,
					view.getVisibleRegion().lowerRightY - view.getVisibleRegion().upperLeftY),
				view.wrapHorizontally, view.wrapVertically);

		for (var i = 0; i < 4; i++) {
			var line = frame.GetLine(i);
			if (i < rectangle_lines.Count) {
				for (var j = 0; j < 4; j++) {
					line.SetPointPosition(j, new Vector2I(rectangle_lines[i][j].X, rectangle_lines[i][j].Y));
				}
				line.Visible = true;
			} else {
				line.Visible = false;
			}
		}
	}
}
