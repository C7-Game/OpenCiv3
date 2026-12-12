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
		TopDownMapLayout terrain = new("""
			...
			...
			...
		""");
		TopDownMapLayout units = new("""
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
		var map = new TestMap(terrain, units, player);

		var knowledge = new TileKnowledge(player);
		knowledge.AddTilesToKnown(map.UnitTiles, recomputeActiveTiles: true);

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
		TopDownMapLayout terrain = new("""
			_____
			_____
			_____
			_____
			_____
		""");
		TopDownMapLayout units = new("""
			.....
			.....
			..@..
			.....
			.....
		""");
		TopDownMapLayout visibility = new("""
			.....
			.xxx.
			.xxx.
			.xxx.
			.....
		""");

		TestMap map = HeightBuilder().Build(terrain, units, new Player());

		List<Tile> visible = new TileKnowledge(new Player())
			.GetTilesVisibleToUnits(map.UnitTiles);

		TestMap.AssertExpectedTiles(visible, visibility);
	}

	[Fact]
	public void OuterTilesAreVisibleFromHill() {
		TopDownMapLayout terrain = new("""
            _____
            _____
            __^__
            _____
            _____
        """);
		TopDownMapLayout units = new("""
            .....
            .....
            ..@..
            .....
            .....
        """);
		TopDownMapLayout visibility = new("""
			xxxxx
			xxxxx
			xxxxx
			xxxxx
			xxxxx
		""");

		TestMap map = HeightBuilder().Build(terrain, units, new Player());

		List<Tile> visible = new TileKnowledge(new Player())
			.GetTilesVisibleToUnits(map.UnitTiles);

		TestMap.AssertExpectedTiles(visible, visibility);
	}

	[Fact]
	public void NeighborHillsHideOuterTiles() {
		TopDownMapLayout terrain = new("""
			_____
			_____
			_^^__
			___^_
			_____
		""");
		TopDownMapLayout units = new("""
			.....
			.....
			..@..
			.....
			.....
		""");
		TopDownMapLayout visibility = new("""
			xxxxx
			xxxxx
			.xxxx
			xxxxx
			xxxx.
		""");

		TestMap map = HeightBuilder().Build(terrain, units, new Player());

		List<Tile> visible = new TileKnowledge(new Player())
			.GetTilesVisibleToUnits(map.UnitTiles);

		TestMap.AssertExpectedTiles(visible, visibility);
	}
}
