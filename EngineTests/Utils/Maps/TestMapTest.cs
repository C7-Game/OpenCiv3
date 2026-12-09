using System.Collections.Generic;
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
		Assert.Equal((2, 2), layout.UnitPosition());
		var map = new TestMap(layout, new Player());
		Assert.Equal(2, map.UnitTile.XCoordinate);
		Assert.Equal(2, map.UnitTile.YCoordinate);
	}

	[Fact]
	public void UnitCharacterMarkMustMatchTheGivenTile() {
		var layout = new TopDownMapLayout("""
			...
			.@.
			...
			""");
		var map = new TestMap(layout);
		Assert.Equal(Tile.NONE, map.UnitTile);

		var map2 = new TestMap(layout, new Player());
		var wrong = map.TileAt(0, 0);
		Assert.NotEqual(wrong, map2.UnitTile);
	}
}
