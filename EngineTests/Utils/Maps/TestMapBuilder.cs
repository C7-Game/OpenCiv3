using C7GameData;
using System;
using System.Collections.Generic;

namespace EngineTests.Utils.Maps;

/*
This class builds a map based on a layout in any notation.  The layout characters are
customized by adding rules to the class.  Each rule specifies a character and an action to be
performed on the tile with that character.

For example: we can build a map with different terrain heights by defining a character for
flat terrain (height 0) and hilly terrain (height 2)

static readonly TestMapBuilder builder =
	new TestMapBuilder()
		.WithRule('_', tile => SetHeight(tile, 0))
		.WithRule('^', tile => SetHeight(tile, 2));

Then we can build a map:

var map = builder.Build(new TopDownMapLayout("""
	___
	_^_
	_^^
	"""));

Space characters mark positions outside the drawn shape and leave the tile untouched; any
other character must have a rule.
*/
public class TestMapBuilder {
	readonly Dictionary<char, Action<Tile>> rules = [];

	// add a rule to the builder
	public TestMapBuilder WithRule(char character, Action<Tile> action) {
		rules.Add(character, action);
		return this;
	}

	// build a map based on a terrain layout; unit positions come from the units layout
	public TestMap Build(MapLayout terrain, MapLayout units, Player player = null) {
		var (width, height) = terrain.MapSize;
		var map = new TestMap(terrain, units, player);
		for (int row = 0; row < height; row++) {
			for (int column = 0; column < width; column++) {
				char character = terrain.CharacterAt(row % 2 + column * 2, row);
				if (character != ' ') {
					rules[character](map.TileAt(column, row));
				}
			}
		}
		return map;
	}
}
