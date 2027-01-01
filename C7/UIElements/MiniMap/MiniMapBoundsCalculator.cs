using System;
using System.Collections.Generic;
using System.Drawing;

namespace C7Engine.GameAction;

public class MiniMapBoundsCalculator {

	// generate a list of rectangles to show the current visible area on the mini map
	public static List<Point[]> Generate(Size miniMapSize, Size gameMapSize, Rectangle visibleArea, bool wrapHorizontal, bool wrapVertical) {

		// get the minimap coordinates of the visible area
		var top = MiniMapCoordinate(visibleArea.Top, miniMapSize.Height, gameMapSize.Height, wrapVertical);
		var bottom = MiniMapCoordinate(visibleArea.Bottom, miniMapSize.Height, gameMapSize.Height, wrapVertical);
		var left = MiniMapCoordinate(visibleArea.Left, miniMapSize.Width, gameMapSize.Width, wrapHorizontal);
		var right = MiniMapCoordinate(visibleArea.Right, miniMapSize.Width, gameMapSize.Width, wrapHorizontal);

		//zoomed out to show entire map
		if (visibleArea.Height > gameMapSize.Height || visibleArea.Width > gameMapSize.Width) {
			return [[new(0, 0), new(miniMapSize.Width, 0), new(miniMapSize.Width, miniMapSize.Height), new(0, miniMapSize.Height)]];
		}

		// basic single rectangle
		int[] tops = [Math.Max(top, 0)];
		int[] bottoms = [Math.Min(bottom, miniMapSize.Height)];
		int[] lefts = [Math.Max(0, left)];
		int[] rights = [Math.Min(miniMapSize.Width, right)];

		// two sets of left and right edges if wrapped horizontally
		if (left > right && wrapHorizontal) {
			lefts = [0, left];
			rights = [right, miniMapSize.Width];
		}

		// two sets of top and bottom edges if wrapped vertically
		if (top > bottom && wrapVertical) {
			tops = [0, top];
			bottoms = [bottom, miniMapSize.Height];
		}

		return ListRectangles(tops, bottoms, lefts, rights);
	}

	// convert a game map coordinate to a mini map coordinate
	static int MiniMapCoordinate(int gameValue, int miniSize, int gameSize, bool wrap) {
		var onMap = wrap ? gameValue % gameSize : gameValue;
		if (wrap) while (onMap < 0) onMap += gameSize;
		return onMap * miniSize / gameSize;
	}

	// make rectangles from the sets of edges
	static List<Point[]> ListRectangles(int[] tops, int[] bottoms, int[] lefts, int[] rights) {
		var list = new List<Point[]>();
		for (int i = 0; i < lefts.Length; i++) {
			for (int j = 0; j < tops.Length; j++) {
				list.Add([
					new(lefts[i], tops[j]),
					new(rights[i], tops[j]),
					new(rights[i], bottoms[j]),
					new(lefts[i], bottoms[j])
				]);
			}
		}
		return list;
	}
}
