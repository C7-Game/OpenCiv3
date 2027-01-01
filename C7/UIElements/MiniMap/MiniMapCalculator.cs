using System;
using System.Collections.Generic;
using System.Drawing;

namespace C7.UIElements.MiniMap;

public static class MiniMapCalculator {

	// generate a list of rectangles to show the current visible area on the mini map
	public static List<MiniMapBounds> GenerateBounds(Size miniMapSize, Size gameMapSize,
		Rectangle visibleArea, bool wrapHorizontal, bool wrapVertical) {

		// get the minimap coordinates of the visible area
		var top = ProjectValueToMiniMap(visibleArea.Top, miniMapSize.Height, gameMapSize.Height, wrapVertical);
		var bottom = ProjectValueToMiniMap(visibleArea.Bottom, miniMapSize.Height, gameMapSize.Height, wrapVertical);
		var left = ProjectValueToMiniMap(visibleArea.Left, miniMapSize.Width, gameMapSize.Width, wrapHorizontal);
		var right = ProjectValueToMiniMap(visibleArea.Right, miniMapSize.Width, gameMapSize.Width, wrapHorizontal);

		// zoomed out to show entire map
		if (visibleArea.Height > gameMapSize.Height || visibleArea.Width > gameMapSize.Width) {
			return [MiniMapBounds.FromMapSize(miniMapSize)];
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

		return [.. ToBounds(tops, bottoms, lefts, rights)];
	}

	// convert a game map coordinate to a mini map coordinate
	private static int ProjectValueToMiniMap(int gameValue, int miniSize, int gameSize, bool wrap) {
		var onMap = wrap ? gameValue % gameSize : gameValue;
		if (wrap) while (onMap < 0) onMap += gameSize;
		return onMap * miniSize / gameSize;
	}

	// make map boundary rectangles from sets of edges
	private static IEnumerable<MiniMapBounds> ToBounds(int[] tops, int[] bottoms, int[] lefts, int[] rights) {
		for (int i = 0; i < lefts.Length; i++) {
			for (int j = 0; j < tops.Length; j++) {
				yield return new MiniMapBounds(
					new Point(lefts[i], tops[j]),
					new Point(rights[i], tops[j]),
					new Point(rights[i], bottoms[j]),
					new Point(lefts[i], bottoms[j])
				);
			}
		}
	}
}
