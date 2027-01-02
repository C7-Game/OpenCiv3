using System;
using System.Collections.Generic;
using System.Linq;

namespace EngineTests.Utils.Maps;

/*
The top-down notation: a multi-line string where every character is one tile, seen "top down"
from above with the map rotated 45 degrees so the tiles form a rectangular grid.  This is
easier to read and write than the diagonal notation, at the cost of matching the on-screen map
view less closely.  A top-down position maps to the diagonal tile on row (top-down row +
top-down column), at XCoordinate (top-down column - top-down row + offset), where the offset
is the smallest even number that is at least (height - 1).  The even offset keeps every
rotated position on a valid tile slot of its diagonal row.  In this view, moving right on the
top-down grid moves down-right on the game map, and moving down moves down-left.

For example, this top-down map:

	"""
	xxx
	xxx
	xxx
	"""

is equivalent to this diagonal layout:

[
	". x . ",
	" x x .",
	"x x x ",
	" x x .",
	". x . "
]

Note that the rotated shape is a rhombus, so it does not reach the corners of the rectangular
game map it describes.  Those corner positions have no character.

Blank lines and lines containing only quote characters are ignored, and whitespace shared by
all rows is stripped, so C# raw string literals and quoted verbatim strings (@""" ... """)
both work.  A space character marks a position outside the drawn shape.
*/
public class TopDownMapLayout : MapLayout {

	readonly char[][] rows;
	readonly int width;

	// even offset added to the XCoordinate so the rotated shape starts at diagonal position 0,0
	readonly int offset;

	public TopDownMapLayout(string topDownMap) {
		var lines = topDownMap.Split('\n')
			.Select(line => line.TrimEnd())
			.Where(line => {
				string trimmed = line.Trim();
				return trimmed.Length > 0 && trimmed.Any(character => character != '"');
			})
			.ToList();
		if (lines.Count == 0) {
			throw new ArgumentException("Top-down map has no rows");
		}
		int indent = lines.Min(line => line.Length - line.TrimStart().Length);
		width = lines.Max(line => line.Length) - indent;
		rows = lines
			.Select(line => line.Substring(indent).PadRight(width).ToCharArray())
			.ToArray();
		offset = rows.Length - 1 + (rows.Length % 2 == 0 ? 1 : 0);
	}

	public override (int width, int height) MapSize => ((width - 1 + offset) / 2 + 1, width + rows.Length - 1);

	public override char CharacterAt(int xCoordinate, int yCoordinate) {
		int topDownRow = (yCoordinate - xCoordinate + offset) / 2;
		int topDownColumn = (yCoordinate + xCoordinate - offset) / 2;
		bool inside = topDownRow >= 0 && topDownRow < rows.Length
			&& topDownColumn >= 0 && topDownColumn < rows[topDownRow].Length;
		return inside ? rows[topDownRow][topDownColumn] : ' ';
	}

	public virtual List<string> RenderAsDiagonal() {
		var (width, height) = MapSize;
		var rows = new List<string>();
		for (int row = 0; row < height; row++) {
			char[] line = new char[width * 2];
			Array.Fill(line, ' ');
			for (int column = 0; column < width; column++) {
				char character = CharacterAt(row % 2 + column * 2, row);
				line[row % 2 + column * 2] = character == ' ' ? '.' : character;
			}
			rows.Add(new string(line));
		}
		return rows;
	}
}
