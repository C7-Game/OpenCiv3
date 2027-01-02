using System.Collections.Generic;
using System.Linq;
using C7GameData;
using C7GameData.Save;
using Xunit;

namespace EngineTests.GameData;

public class SaveUnitTest {
	private readonly Player owner = new() { id = new ID("player", 1), civilization = new Civilization("Rome") };
	private readonly UnitPrototype warrior = new() { name = "Warrior", movement = 1 };
	private readonly ExperienceLevel level = new("regular", "Regular", 3, 0, 0);

	private static GameMap MakeMap(bool wrapX, bool wrapY) {
		GameMap map = new() { numTilesWide = 8, numTilesTall = 4, wrapHorizontally = wrapX, wrapVertically = wrapY };
		for (int i = 0; i < map.numTilesWide * map.numTilesTall / 2; i++) {
			map.tileIndexToCoords(i, out int x, out int y);
			map.tiles.Add(new Tile(new ID("tile", i)) { XCoordinate = x, YCoordinate = y });
		}
		map.computeNeighbors();
		return map;
	}

	private MapUnit UnitAt(Tile tile) => new(new ID("unit", 1)) {
		owner = owner,
		nationality = owner.civilization,
		unitType = warrior,
		location = tile,
		experienceLevel = level,
		experienceLevelKey = level.key,
		hitPointsRemaining = 3
	};

	private static SaveUnit RoundTrip(MapUnit unit) {
		SaveGame save = new() { Units = [new SaveUnit(unit)] };
		return Assert.Single(save.Clone().Units);
	}

	private MapUnit Restore(SaveUnit saved, GameMap map) =>
		saved.ToMapUnit([warrior], [level], [owner], [], map);

	[Theory]
	[InlineData(false, false)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	[InlineData(true, true)]
	public void NeverMovedKeepsNoPreviousTile(bool wrapX, bool wrapY) {
		var unit = UnitAt(MakeMap(wrapX, wrapY).tileAt(2, 0));
		unit.previousLocation = Tile.NONE;
		var saved = RoundTrip(unit);
		Assert.Equal((-1, -1), (saved.previousLocation.X, saved.previousLocation.Y));
		Assert.Same(Tile.NONE, Restore(saved, MakeMap(wrapX, wrapY)).previousLocation);
	}

	[Theory]
	[InlineData(false, false)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	[InlineData(true, true)]
	public void PreviousTileBelongsToLoadedMap(bool wrapX, bool wrapY) {
		var map = MakeMap(wrapX, wrapY);
		var unit = UnitAt(map.tileAt(0, 0));
		unit.location = map.tileAt(2, 0);
		var loaded = MakeMap(wrapX, wrapY);
		Assert.Same(loaded.tileAt(0, 0), Restore(RoundTrip(unit), loaded).previousLocation);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void NoPendingMoves(bool exhausted) {
		var unit = UnitAt(MakeMap(false, false).tileAt(2, 0));
		if (exhausted)
			unit.path = TilePath.EmptyPath(unit.location);
		var saved = RoundTrip(unit);
		Assert.Null(saved.path);
		Assert.False(Restore(saved, MakeMap(false, false)).path?.PathLength() > 0);
	}

	[Theory]
	[InlineData(false, false)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	[InlineData(true, true)]
	public void PendingMovesKeepOrderAndDestination(bool wrap, bool consumeFirst) {
		var map = MakeMap(wrap, wrap);
		var unit = UnitAt(map.tileAt(wrap ? 6 : 0, 0));
		int[] xs = wrap ? [0, 2, 4] : [2, 4, 6];
		unit.path = new TilePath(map.tileAt(xs.Last(), 0), new Queue<Tile>(xs.Select(x => map.tileAt(x, 0))));
		if (consumeFirst)
			unit.location = unit.path.Next();

		var saved = RoundTrip(unit);
		var pending = xs.Skip(consumeFirst ? 1 : 0).ToArray();
		Assert.Equal(pending.Select(x => new TileLocation(x, 0)), saved.path);
		var loaded = MakeMap(wrap, wrap);
		var path = Restore(saved, loaded).path;
		Assert.NotNull(path);
		Assert.Same(loaded.tileAt(xs.Last(), 0), path.destination);
		Assert.Equal(pending.Length, path.PathLength());
		foreach (int x in pending)
			Assert.Same(loaded.tileAt(x, 0), path.Next());
	}

	[Theory]
	[InlineData("")]
	[InlineData(""", "path": []""")]
	[InlineData(""", "path": [{"x":4,"y":0}]""", true)]
	public void LegacySaveRestoresPendingMoves(string pathField, bool hasMove = false) {
		var save = SaveGame.LoadFromJSON($$"""
			{"units":[{"id":"unit-1","owner":"player-1","prototype":"Warrior","experience":"regular",
			"currentLocation":{"x":2,"y":0}{{pathField}}}]}
			""");
		var map = MakeMap(false, false);
		var unit = Restore(Assert.Single(save.Units), map);
		Assert.Same(owner, unit.owner);
		if (hasMove)
			Assert.Same(map.tileAt(4, 0), unit.path?.PeekNext());
		else
			Assert.False(unit.path?.PathLength() > 0);
	}

	[Fact]
	public void LegacyUnitWithoutBombardCountKeepsHistoricalDefault() {
		var save = SaveGame.LoadFromJSON("""
			{"turnNumber":5,"units":[{"id":"unit-1","owner":"player-1","prototype":"Catapult",
			"experience":"regular","currentLocation":{"x":2,"y":0}}]}
			""");
		var catapult = new UnitPrototype { name = "Catapult", bombard = 4 };
		var unit = Assert.Single(save.Units).ToMapUnit([catapult], [level], [owner], [], MakeMap(false, false));
		Assert.Same(catapult, unit.unitType);
		Assert.Equal(0, unit.defensiveBombardsRemaining);
	}
}
