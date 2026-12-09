using C7GameData;
using System.Collections.Generic;
using Xunit;

namespace EngineTests.Utils.Maps;

public class TestMap {
	readonly GameMap map;
	readonly Tile unitTile;

	// create a game map large enough to hold the given layout
	// if a player's unit is included with '@', create a MapUnit for it
	public TestMap(MapLayout layout, Player player = null) : this(layout.MapSize.width, layout.MapSize.height) {
		if (player != null) {
			unitTile = TileAt(layout.UnitPosition());
			unitTile.unitsOnTile = [new MapUnit() { owner = player, unitType = new UnitPrototype() }];
		}
	}

	// create a game map of a given width and height
	private TestMap(int width, int height) {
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
		unitTile = Tile.NONE;
	}

	// the tile the layout marked as the player's unit position
	public Tile UnitTile => unitTile;

	// return the tile at a given column and row in the map
	public Tile TileAt(int column, int row) {
		return map.tiles[row * map.numTilesWide / 2 + column];
	}

	// return the tile at the given tile coordinates
	public Tile TileAt((int xCoordinate, int yCoordinate) tileCoordinates) {
		return TileAt((tileCoordinates.xCoordinate - tileCoordinates.yCoordinate % 2) / 2, tileCoordinates.yCoordinate);
	}

	// Every tile in collection is expected
	public static void AssertExpectedTiles(ICollection<Tile> tiles, MapLayout expected) {
		foreach (Tile tile in tiles) {
			char character = expected.CharacterAt(tile.XCoordinate, tile.YCoordinate);
			Assert.True(character is MapLayout.ExpectedTileCharacter,
				$"Expected tile at {tile.XCoordinate},{tile.YCoordinate} to be marked '{MapLayout.ExpectedTileCharacter}', but was '{character}'");
		}
	}
}
