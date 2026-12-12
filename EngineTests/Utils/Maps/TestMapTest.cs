using System;
using System.Collections.Generic;
using System.Linq;
using C7GameData;
using Xunit;

namespace EngineTests.Utils.Maps;

public class TestMapTest {

	static readonly List<string> rhombus = [
		". x . ",
		" x x .",
		"x x x ",
		" x x .",
		". x . "
	];

	[Fact]
	public void TopDownMapConvertsToDiagonalLayout() {
		// a 3x3 top-down block rotates into the 5 row rhombus used across the map tests
		Assert.Equal(rhombus, new TopDownMapLayout("""
			xxx
			xxx
			xxx
			""").RenderAsDiagonal());
	}

	[Fact]
	public void TopDownMapConvertsEvenSizedBlocks() {
		Assert.Equal(new List<string> {
			". x ",
			" x x",
			". x "
		}, new TopDownMapLayout("""
			xx
			xx
			""").RenderAsDiagonal());
	}

	[Fact]
	public void TopDownMapParsesQuotedVerbatimStrings() {
		// blank lines, quote-only fence lines and shared indentation are all stripped
		Assert.Equal(rhombus, new TopDownMapLayout(@"""
				xxx
				xxx
				xxx
			""").RenderAsDiagonal());
	}

	[Fact]
	public void DiagonalLayoutRoundTrips() {
		Assert.Equal(rhombus, new DiagonalMapLayout(rhombus).RenderAsDiagonal());
	}

	[Fact]
	public void NotationsProduceTheSameLayout() {
		var diagonal = new DiagonalMapLayout(rhombus);
		var topDown = new TopDownMapLayout("""
			xxx
			xxx
			xxx
			""");
		Assert.Equal(diagonal.RenderAsDiagonal(), topDown.RenderAsDiagonal());
	}

	[Fact]
	public void UnitCharacterMarkDesignatesTheUnitTile() {
		var layout = new TopDownMapLayout("""
			...
			.@.
			...
			""");

		var unitTile = layout.UnitPositions().Single();
		Assert.Equal((2, 2), unitTile);
		Assert.Equal(2, unitTile.xCoordinate);
		Assert.Equal(2, unitTile.yCoordinate);
	}

	[Fact]
	public void UnitCharacterMarkMustMatchTheGivenTile() {
		var layout = new TopDownMapLayout("""
			...
			.@.
			...
			""");
		var map = new TestMap(layout, layout);

		Assert.Empty(map.UnitTiles);

		var map2 = new TestMap(layout, layout, new Player());
		var wrong = map.TileAt(0, 0);
		var unitTile = map2.UnitTiles.Single();
		Assert.NotEqual(wrong, unitTile);
	}

	[Fact]
	public void TracksAllUnitsMarkedInTheUnitsLayout() {
		var terrain = new TopDownMapLayout("""
			...
			...
		""");
		var units = new TopDownMapLayout("""
			.@.
			..@
		""");

		var player = new Player();
		var map = new TestMap(terrain, units, player);

		Assert.Equal(2, map.Units.Count);
		Assert.All(map.Units, unit => Assert.Equal(player, unit.owner));
		var positions = units.UnitPositions();
		Assert.Equal(2, positions.Count);
		for (int i = 0; i < positions.Count; i++) {
			Assert.Equal(map.TileAt(positions[i]), map.UnitTiles[i]);
			Assert.Contains(map.Units[i], map.UnitTiles[i].unitsOnTile);
		}
	}
}
