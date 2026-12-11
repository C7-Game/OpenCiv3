using System;
using C7GameData;
using System.Collections.Generic;
using Xunit;

namespace EngineTests.Utils.Maps;

public class TestMap {
	readonly GameMap map;
	readonly List<MapUnit> units = [];
	readonly List<Tile> unitTiles = [];

	// create a game map large enough to hold the given terrain layout
	// every '@' in the units layout becomes a MapUnit for the given player on the matching tile
	public TestMap(MapLayout terrain, MapLayout units = null, Player player = null) :
		this(terrain.MapSize.width, terrain.MapSize.height) {
		if (units == null || player == null)
			return;

		if (!terrain.SameSize(units))
			throw new ArgumentException("TestMap layouts have different sizes");

		ProcessUnits(units, player);
	}

	private void ProcessUnits(MapLayout unitLayout, Player player) {
		foreach ((int xCoordinate, int yCoordinate) in unitLayout.UnitPositions()) {
			Tile tile = TileAt((xCoordinate, yCoordinate));
			MapUnit unit = new() { owner = player, unitType = new UnitPrototype() };
			tile.unitsOnTile.Add(unit);
			this.units.Add(unit);
			unitTiles.Add(tile);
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
	}

	// all units placed by the units layout, in layout order
	public IReadOnlyList<MapUnit> Units => units;

	// the tiles the units are on, in the same order as Units
	public IReadOnlyList<Tile> UnitTiles => unitTiles;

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
