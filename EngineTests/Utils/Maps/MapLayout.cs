using System;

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

	// the character that marks the tile the player's unit is on in a layout
	public const char UnitTileCharacter = '@';

	// the number of tile columns and rows in the diagonal game map this layout describes
	public abstract (int width, int height) MapSize { get; }

	// the layout character at the tile with the given coordinates, or ' ' when the notation
	// has no character for that position
	public abstract char CharacterAt(int xCoordinate, int yCoordinate);

	// the tile coordinates of the position marked as the player's unit
	public (int xCoordinate, int yCoordinate) UnitPosition() {
		var (width, height) = MapSize;
		for (int row = 0; row < height; row++) {
			for (int column = 0; column < width; column++) {
				int xCoordinate = row % 2 + column * 2;
				if (CharacterAt(xCoordinate, row) == UnitTileCharacter) {
					return (xCoordinate, row);
				}
			}
		}
		throw new InvalidOperationException($"Layout has no unit character mark ('{UnitTileCharacter}')");
	}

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
}
