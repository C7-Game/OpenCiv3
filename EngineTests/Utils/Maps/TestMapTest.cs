using System.Collections.Generic;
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
			""").ToDiagonalLayout());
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
			""").ToDiagonalLayout());
	}

	[Fact]
	public void TopDownMapParsesQuotedVerbatimStrings() {
		// blank lines, quote-only fence lines and shared indentation are all stripped
		Assert.Equal(rhombus, new TopDownMapLayout(@"""
				xxx
				xxx
				xxx
			""").ToDiagonalLayout());
	}

	[Fact]
	public void DiagonalLayoutRoundTrips() {
		Assert.Equal(rhombus, new DiagonalMapLayout(rhombus).ToDiagonalLayout());
	}

	[Fact]
	public void NotationsProduceTheSameLayout() {
		var diagonal = new DiagonalMapLayout(rhombus);
		var topDown = new TopDownMapLayout("""
			xxx
			xxx
			xxx
			""");
		Assert.Equal(diagonal.ToDiagonalLayout(), topDown.ToDiagonalLayout());
	}
}
