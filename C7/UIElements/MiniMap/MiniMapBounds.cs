using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Godot;

namespace C7.UIElements.MiniMap;

public class MiniMapBounds : List<Point> {
	public MiniMapBounds(params Point[] points) {
		AddRange(points);
	}

	public static MiniMapBounds FromMapSize(Size miniMapSize) {
		return new MiniMapBounds(
			new Point(0, 0),
			new Point(miniMapSize.Width, 0),
			new Point(miniMapSize.Width, miniMapSize.Height),
			new Point(0, miniMapSize.Height)
		);
	}

	public void Hydrate(Line2D line) {
		foreach (var segment in this.Select((p, i) => new { Point = p, Idx = i })) {
			line.SetPointPosition(segment.Idx, new Vector2I(segment.Point.X, segment.Point.Y));
		}
	}
}
