using System;
using System.Linq;
using System.Threading.Tasks;
using C7Engine;
using C7Engine.Pathing;
using C7GameData;
using C7GameData.Save;
using EngineTests.Utils;
using Xunit;

namespace EngineTests.GameData;

public class SaveUnitIntegrationTest : IDisposable {
	private readonly C7GameData.GameData previous = EngineStorage.gameData;
	private readonly bool animations = EngineStorage.animationsEnabled;
	private readonly Random rng = C7GameData.GameData.rng;
	private readonly MessageToUI[] messages = EngineStorage.messagesToUI.ToArray();
	private readonly SaveGameFixture fixture = new();
	private readonly C7GameData.GameData game;

	public SaveUnitIntegrationTest() {
		game = fixture.saveGame.ToGameData(fixture.behaviors);
		EngineStorage.InitializeGameDataForTests(game);
		EngineStorage.animationsEnabled = false;
		game.turn = 5;
	}

	public void Dispose() {
		fixture.Dispose();
		EngineStorage.InitializeGameDataForTests(previous);
		EngineStorage.animationsEnabled = animations;
		C7GameData.GameData.rng = rng;
		EngineStorage.messagesToUI.Clear();
		foreach (var message in messages)
			EngineStorage.messagesToUI.Enqueue(message);
	}

	private C7GameData.GameData ReloadIfRequested(bool reload) {
		if (!reload)
			return game;
		var loaded = SaveGame.FromGameData(game).Clone().ToGameData(fixture.behaviors);
		EngineStorage.InitializeGameDataForTests(loaded);
		Assert.Equal(5, loaded.turn);
		return loaded;
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task PartlyTravelledRouteResumesNextTurn(bool reload) {
		var unit = game.mapUnits.First(u => u.IsLandUnit() && !u.unitType.isSettler && !u.IsLoaded());
		unit.OnBeginTurn();
		var algorithm = PathingAlgorithmChooser.GetAlgorithm(unit);
		var route = game.map.tiles
			.Where(t => t.IsLand() && t.continent == unit.location.continent && t.DistanceTo(unit.location) == 5)
			.Select(t => algorithm.PathFrom(unit.location, t, unit))
			.First(p => p?.PathLength() >= 3);
		await unit.SetUnitPath(route);
		Assert.False(unit.movementPoints.canMove);
		Assert.True(route.PathLength() > 0);
		var next = new TileLocation(route.PeekNext());

		var loaded = ReloadIfRequested(reload);
		var restored = loaded.GetUnit(unit.id);
		Assert.False(restored.movementPoints.canMove);
		restored.OnBeginTurn();
		await restored.PerformBusyAction();
		Assert.Same(loaded.map.tileAt(next.X, next.Y), restored.location);
	}

	[Theory]
	[InlineData(false, 1)]
	[InlineData(true, 1)]
	[InlineData(true, 0)]
	public async Task DefensiveBombardDuringTurn(bool reload, int remaining) {
		var (attacker, defender, bombarder) = SetUpCombat(game);
		bombarder.OnBeginTurn();
		Assert.Equal(1, bombarder.defensiveBombardsRemaining);
		bombarder.defensiveBombardsRemaining = remaining;

		var loaded = ReloadIfRequested(reload);
		attacker = loaded.GetUnit(attacker.id);
		defender = loaded.GetUnit(defender.id);
		bombarder = loaded.GetUnit(bombarder.id);
		Assert.False(bombarder.owner.IsAtPeaceWith(attacker.owner));
		// A promotion would heal the attacker and mask the bombard damage.
		attacker.experienceLevel.promotionChance = 0;
		int before = bombarder.defensiveBombardsRemaining;
		int hp = attacker.hitPointsRemaining;
		Assert.Equal(CombatResult.DefenderKilled, await attacker.Fight(defender));
		Assert.Equal((remaining, remaining), (before, hp - attacker.hitPointsRemaining));
		Assert.Equal(0, bombarder.defensiveBombardsRemaining);
		bombarder.OnBeginTurn();
		Assert.Equal(1, bombarder.defensiveBombardsRemaining);
	}

	private static (MapUnit attacker, MapUnit defender, MapUnit bombarder) SetUpCombat(C7GameData.GameData game) {
		Player attackerOwner = game.players.First(p => p.isHuman);
		Player defenderOwner = game.players.First(p => p.isBarbarians);
		UnitPrototype warrior = game.unitPrototypes.Single(p => p.name == "Warrior");
		UnitPrototype catapult = game.unitPrototypes.Single(p => p.name == "Catapult");
		// Zero defense guarantees a hit and an attacker victory.
		warrior.attack = 1;
		warrior.defense = 0;
		catapult.bombard = 100;
		Tile defenderTile = game.map.tiles.First(t => t.IsLand() && !t.HasCity() && t.unitsOnTile.Count == 0 &&
			t.neighbors.Values.Any(n => n.IsLand() && !n.HasCity() && n.unitsOnTile.Count == 0));
		Tile attackerTile = defenderTile.neighbors.Values.First(t => t.IsLand() && !t.HasCity() && t.unitsOnTile.Count == 0);
		game.SpawnUnit(attackerOwner, warrior, attackerTile);
		game.SpawnUnit(defenderOwner, warrior, defenderTile);
		game.SpawnUnit(defenderOwner, catapult, defenderTile);
		MapUnit attacker = attackerOwner.units.Last();
		MapUnit defender = defenderOwner.units[^2];
		MapUnit bombarder = defenderOwner.units.Last();
		attacker.hitPointsRemaining = 2;
		defender.hitPointsRemaining = 1;
		return (attacker, defender, bombarder);
	}
}
