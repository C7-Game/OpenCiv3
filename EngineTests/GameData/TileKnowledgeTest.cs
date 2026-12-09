using System.Collections.Generic;
using C7GameData;
using C7Engine;
using EngineTests.Utils.Maps;
using Xunit;

namespace EngineTests.GameData;

public class TileKnowledgeTest {

	public TileKnowledgeTest() { EngineStorage.InitializeGameDataForTests(new C7GameData.GameData()); }

	[Fact]
	public void KnownTilesAreVisible() {
		TopDownMapLayout layout = new("""
			...
			.@.
			...
		""");
		TopDownMapLayout visibility = new("""
			xxx
			xxx
			xxx
		""");

		var player = new Player();
		var map = new TestMap(layout, player: player);

		var knowledge = new TileKnowledge(player);
		knowledge.AddTilesToKnown(map.UnitTile);

		TestMap.AssertExpectedTiles(knowledge.knownTiles, visibility);
	}

	private static TestMapBuilder HeightBuilder() =>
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
		TestMap map = HeightBuilder()
			.WithRule('@', tile => SetHeight(tile, 0)) // flat
			.Build(new TopDownMapLayout("""
			_____
			_____
			__@__
			_____
			_____
		"""), new Player());
		TopDownMapLayout visibility = new("""
			_____
			_xxx_
			_xxx_
			_xxx_
			_____
		""");

		List<Tile> tk = new TileKnowledge(new Player()).GetTilesVisibleToUnit(map.UnitTile);
		TestMap.AssertExpectedTiles(tk, visibility);
	}

	[Fact]
	public void OuterTilesAreVisibleFromHill() {
		TestMap map = HeightBuilder()
			.WithRule('@', tile => SetHeight(tile, 2)) // mountain
			.Build(new TopDownMapLayout("""
            _____
            _____
            __@__
            _____
            _____
        """), new Player());
		var visibility = new TopDownMapLayout("""
			xxxxx
			xxxxx
			xxxxx
			xxxxx
			xxxxx
			""");

		List<Tile> tk = new TileKnowledge(new Player()).GetTilesVisibleToUnit(map.UnitTile);
		TestMap.AssertExpectedTiles(tk, visibility);
	}

	[Fact]
	public void NeighborHillsHideOuterTiles() {
		var map = HeightBuilder()
			.WithRule('@', tile => SetHeight(tile, 2)) // mountain
			.Build(new TopDownMapLayout("""
			_____
			_____
			_^@__
			___^_
			_____
			"""), new Player());
		var visibility = new TopDownMapLayout("""
			xxxxx
			xxxxx
			_xxxx
			xxxxx
			xxxx_
			""");

		List<Tile> tk = new TileKnowledge(new Player()).GetTilesVisibleToUnit(map.UnitTile);
		TestMap.AssertExpectedTiles(tk, visibility);
	}
}
