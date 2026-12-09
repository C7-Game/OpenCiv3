using System;
using System.Collections.Generic;

namespace EngineTests.Utils.Maps;

/*
These classes create and verify game maps from a visual layout of tile locations.  Layouts are
instances of one of the MapLayout notations; TestMap and TestMapBuilder work with any notation
through the abstract MapLayout interface.

The layout characters have different values, depending on how the layout is being used, as
described below.
*/

/*
The abstract representation of a map layout: the size of the diagonal game map the layout
describes, and a character for every tile position in that map.  Concrete subclasses implement
the individual notations.
*/
public abstract class MapLayout {

	// the number of tile columns and rows in the diagonal game map this layout describes
	public abstract (int width, int height) MapSize { get; }

	// the layout character at the tile with the given coordinates, or ' ' when the notation
	// has no character for that position
	public abstract char CharacterAt(int xCoordinate, int yCoordinate);

	// the number of map positions carrying the given character
	public virtual int CountCharacter(char character) {
		var (width, height) = MapSize;
		int count = 0;
		for (int row = 0; row < height; row++) {
			for (int column = 0; column < width; column++) {
				if (CharacterAt(row % 2 + column * 2, row) == character) {
					count++;
				}
			}
		}
		return count;
	}

	// the layout rendered in the diagonal notation
	public virtual List<string> ToDiagonalLayout() {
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
