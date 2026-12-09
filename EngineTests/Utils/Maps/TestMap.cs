using C7GameData;
using System.Collections.Generic;
using Xunit;

namespace EngineTests.Utils.Maps;

public class TestMap {
	readonly GameMap map;

	// create a game map of a given width and height
	public TestMap(int width, int height) {
		map = new GameMap() {
			numTilesTall = height,
			numTilesWide = width * 2
		};
		for (int i = 0; i < height; i++) {
			for (int j = 0; j < width; j++) {
				map.tiles.Add(new Tile(ID.FromString("test-1")) {
					XCoordinate = i % 2 + j * 2,
					YCoordinate = i
				});
			}
		}
		map.computeNeighbors();
	}

	// create a game map large enough to hold the given layout
	public TestMap(MapLayout layout) : this(layout.MapSize.width, layout.MapSize.height) {}

	// return the tile at a given column and row in the map
	public Tile TileAt(int column, int row) {
		return map.tiles[row * map.numTilesWide / 2 + column];
	}

	/*
	This method verifies tile locations in a map, based on a layout.  The column characters
	are 'x' to indicate the presence of a tile at that location, and '.' to indicate the
	absence of a tile at that location.  This is used in xUnit tests, any discrepancy results
	in an xUnit exception.

	For example: we can validate the presence of a neighbourhood of tiles in a 3 x 5 map:

	TestMap.AssertTiles(tile_list, """
		xxx
		xxx
		xxx
		""");

	The same assertion in the diagonal notation:

	TestMap.AssertTiles(tile_list, [
		". x . ",
		" x x .",
		"x x x ",
		" x x .",
		". x . "
	]);

	In the top-down notation, positions outside the drawn shape are expected to be absent from
	the tile list, like '.' positions.

	*/
	public static void AssertTiles(ICollection<Tile> tiles, MapLayout layout) {
		Assert.Equal(layout.CountCharacter('x'), tiles.Count);
		foreach (Tile tile in tiles) {
			Assert.Equal('x', layout.CharacterAt(tile.XCoordinate, tile.YCoordinate));
		}
	}

	public static void AssertTiles(ICollection<Tile> tiles, List<string> layout) {
		AssertTiles(tiles, new DiagonalMapLayout(layout));
	}

	public static void AssertTiles(ICollection<Tile> tiles, string topDownMap) {
		AssertTiles(tiles, new TopDownMapLayout(topDownMap));
	}
}
