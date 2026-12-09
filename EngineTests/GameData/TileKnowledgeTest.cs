using C7GameData;
using C7Engine;
using EngineTests.Utils.Maps;
using System.Collections.Generic;
using Xunit;

namespace EngineTests.GameData;

public class TileKnowledgeTest {

	public TileKnowledgeTest() { EngineStorage.InitializeGameDataForTests(new C7GameData.GameData()); }

	[Fact]
	public void VisibleTilesAreKnown() {
		var player = new Player();
		var knowledge = new TileKnowledge(player);
		var map = new TestMap(new TopDownMapLayout("""
			xxx
			xxx
			xxx
			"""));
		var tile = map.TileAt(1, 2);
		tile.unitsOnTile = [new MapUnit() { owner = player, unitType = new UnitPrototype() }];
		AssertKnownTiles(knowledge, tile, """
			xxx
			xxx
			xxx
			""");
	}

	[Fact]
	public void CityTilesAreKnown() {
		var player = new Player();
		var knowledge = new TileKnowledge(player);
		var map = new TestMap(new TopDownMapLayout("""
			xxx
			xxx
			xxx
			"""));
		var tile = map.TileAt(1, 2);
		tile.owningCity = new City() { owner = player };
		AssertKnownTiles(knowledge, tile, """
			xxx
			xxx
			xxx
			""");
	}

	static readonly TestMapBuilder builder =
		new TestMapBuilder()
			.WithRule('_', tile => SetHeight(tile, 0))
			.WithRule('^', tile => SetHeight(tile, 2));

	static void SetHeight(Tile tile, int height) {
		tile.overlayTerrainType = new TerrainType() {
			height = height
		};
	}

	[Fact]
	public void NeighborsAreVisibleOnFlat() {
		var map = builder.Build("""
			_____
			_____
			_____
			_____
			_____
			""");
		AssertVisibleTiles(map.TileAt(2, 4), """
			_____
			_xxx_
			_xxx_
			_xxx_
			_____
			""");
	}

	[Fact]
	public void OuterTilesAreVisibleFromHill() {
		var map = builder.Build("""
			_____
			_____
			__^__
			_____
			_____
			""");
		AssertVisibleTiles(map.TileAt(2, 4), """
			xxxxx
			xxxxx
			xxxxx
			xxxxx
			xxxxx
			""");
	}

	[Fact]
	public void NeighborHillsHideOuterTiles() {
		var map = builder.Build("""
			_____
			_____
			_^^__
			___^_
			_____
			""");
		AssertVisibleTiles(map.TileAt(2, 4), """
			xxxxx
			xxxxx
			_xxxx
			xxxxx
			xxxx_
			""");
	}

	static void AssertKnownTiles(TileKnowledge knowledge, Tile tile, string faceOnMap) {
		knowledge.AddTilesToKnown(tile);
		TestMap.AssertTiles(knowledge.knownTiles, faceOnMap);
	}

	static void AssertVisibleTiles(Tile tile, string faceOnMap) {
		TestMap.AssertTiles(new TileKnowledge(new Player()).GetTilesVisibleToUnit(tile), faceOnMap);
	}
}
