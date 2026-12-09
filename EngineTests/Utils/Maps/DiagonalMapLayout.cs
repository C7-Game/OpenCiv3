using System.Collections.Generic;

namespace EngineTests.Utils.Maps;

/*
The diagonal notation: a list of strings, where each item represents a row in the map and the
characters in the row represent the columns.  The column characters are separated with spaces.
In the odd rows, the spaces are trailing after each column, in the even rows the spaces are
before each column.  This creates a visual representation of the "rhombus" layout of the game
map.

For example, a 3 column x 5 row layout looks like this:

[
	"x x x ",
	" x x x",
	"x x x ",
	" x x x",
	"x x x "
]
*/
public class DiagonalMapLayout : MapLayout {

	readonly List<string> rows;

	public DiagonalMapLayout(List<string> rows) {
		this.rows = rows;
	}

	public override (int width, int height) MapSize => (rows[0].Length / 2, rows.Count);

	public override char CharacterAt(int xCoordinate, int yCoordinate) {
		return rows[yCoordinate][xCoordinate];
	}

	public override List<string> ToDiagonalLayout() {
		return rows;
	}
}
