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

	// the character that marks an expected tile in a layout
	public const char ExpectedTileCharacter = 'x';

	// the character that marks unit positions in a units layout
	public const char UnitTileCharacter = '@';

	// the number of tile columns and rows in the diagonal game map this layout describes
	public abstract (int width, int height) MapSize { get; }

	public bool SameSize(MapLayout other) {
		if (other == null)
			return false;

		return MapSize.width == other.MapSize.width
			   && MapSize.height == other.MapSize.height;
	}

	// the layout character at the tile with the given coordinates, or ' ' when the notation
	// has no character for that position
	public abstract char CharacterAt(int xCoordinate, int yCoordinate);

	// the tile coordinates of every position marked as a unit
	public List<(int xCoordinate, int yCoordinate)> UnitPositions() {
		var (width, height) = MapSize;
		List<(int xCoordinate, int yCoordinate)> positions = [];
		for (int row = 0; row < height; row++) {
			for (int column = 0; column < width; column++) {
				(int xx, int yy) = PositionToCoordinate(row, column);
				if (CharacterAt(xx, yy) == UnitTileCharacter) {
					positions.Add((xx, yy));
				}
			}
		}
		return positions;
	}

	private static (int, int) PositionToCoordinate(int row, int column) {
		return (row % 2 + column * 2, row);
	}

	// the number of map positions carrying the given character
	public virtual int CountCharacter(char character) {
		var (width, height) = MapSize;
		int count = 0;
		for (int row = 0; row < height; row++) {
			for (int column = 0; column < width; column++) {
				(int xx, int yy) = PositionToCoordinate(row, column);
				if (CharacterAt(xx, yy) == character) {
					count++;
				}
			}
		}
		return count;
	}
}
