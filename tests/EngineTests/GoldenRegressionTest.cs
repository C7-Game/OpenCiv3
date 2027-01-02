using System.Linq;
using System.Threading.Tasks;
using C7Engine;
using C7GameData;
using C7GameData.Save;
using EngineTests.Utils;
using Xunit;

namespace EngineTests;

public class GoldenRegressionTest {
	private static SaveGame CreateDenseObserverSave(int seed) =>
		SimulationHarness.CreateStandaloneSave(
			seed: seed,
			width: 44,
			height: 44,
			numberOfCivs: 6,
			distanceBetweenCivs: 6);

	[Fact]
	public async Task StandaloneObserverSimulation_IsDeterministic() {
		const int seed = 424242;
		const int turns = 100;

		SaveGame save1 = CreateDenseObserverSave(seed);
		SimulationHarness run1 = await SimulationHarness.StartHeadlessGameAsync(save1);
		run1.RunObserverTurns(turns);
		string snapshot1 = run1.CaptureCanonicalJson();

		SaveGame save2 = CreateDenseObserverSave(seed);
		SimulationHarness run2 = await SimulationHarness.StartHeadlessGameAsync(save2);
		run2.RunObserverTurns(turns);
		string snapshot2 = run2.CaptureCanonicalJson();

		Assert.Equal(turns, run1.GameData.turn);
		Assert.Equal(turns, run2.GameData.turn);
		Assert.Equal(
			SimulationHarness.ComputeSha256(snapshot1),
			SimulationHarness.ComputeSha256(snapshot2));
		Assert.Equal(snapshot1, snapshot2);
	}

	[Fact]
	public async Task StandaloneObserverSimulation_MatchesGolden() {
		const int seed = 424242;
		const int turns = 100;

		SaveGame save = CreateDenseObserverSave(seed);
		SimulationHarness harness = await SimulationHarness.StartHeadlessGameAsync(save);
		harness.RunObserverTurns(turns);

		Assert.Equal(turns, harness.GameData.turn);
		Assert.True(harness.GameData.cities.Count > 6, "Expected AI civilizations to expand beyond starting capitals.");

		string snapshot = harness.CaptureCanonicalJson();
		SimulationHarness.AssertMatchesGolden("standalone_observer_100turns", snapshot);
		harness.AssertMatchesGoldenEventTrace("standalone_observer_100turns");
	}

	[Fact]
	public async Task ScriptedPlayerCommands_MatchesGolden() {
		const int seed = 777777;

		SaveGame save = SimulationHarness.CreateStandaloneSave(seed);
		SimulationHarness harness = await SimulationHarness.StartHeadlessGameAsync(save);

		// Turn 0: found capital with the human player's starting settler.
		MapUnit settler = harness.HumanPlayer.units.First(u => u.canBuildCity());
		harness.SendCommand(new MsgBuildCity(settler, "Golden Capital"));
		City capital = Assert.Single(harness.HumanPlayer.cities);

		// Choose city production via MsgChooseProduction.
		IProducible producible = capital.ListProductionOptions(harness.GameData).First();
		harness.SendCommand(new MsgChooseProduction(capital.id, producible.name));

		// Choose research via MsgChooseResearch (also exercises MsgShowScienceAdvisor).
		Tech availableTech = harness.GameData.techs
			.First(t => !harness.HumanPlayer.knownTechs.Contains(t.id)
				&& EraUtils.GetEraIndex(t.EraCivilopediaName) == EraUtils.GetEraIndex(harness.HumanPlayer.eraCivilopediaName));
		harness.SendCommand(new MsgChooseResearch(availableTech, MsgChooseResearch.AdvisorState.Show));

		// Exercise domestic policy sliders (all 4 directions + MsgUpdateUiAfterDomesticChange).
		harness.SendCommand(new MsgChangeSliders(harness.HumanPlayer.id, MsgChangeSliders.DomesticPolicyChoice.MoreScience));
		harness.SendCommand(new MsgChangeSliders(harness.HumanPlayer.id, MsgChangeSliders.DomesticPolicyChoice.MoreLuxury));
		harness.SendCommand(new MsgChangeSliders(harness.HumanPlayer.id, MsgChangeSliders.DomesticPolicyChoice.LessLuxury));
		harness.SendCommand(new MsgChangeSliders(harness.HumanPlayer.id, MsgChangeSliders.DomesticPolicyChoice.LessScience));

		// Start a worker terraform job if a worker and valid terraform action exist.
		MapUnit worker = harness.HumanPlayer.units.FirstOrDefault(u => u.unitType.terraformActions.Count > 0);
		if (worker != null) {
			Terraform job = harness.GameData.Terraforms.FirstOrDefault(tf => worker.CanPerformTerraformAction(tf));
			if (job != null) {
				harness.SendCommand(new MsgStartWorkerJob(worker.id, job));
			}
		}

		// Spawn a bombard unit and an adjacent enemy unit to exercise MsgBombard / MapUnit_Bombard.
		UnitPrototype bombardProto = harness.GameData.unitPrototypes.FirstOrDefault(p => p.bombard > 0);
		Player enemy = harness.GameData.players.FirstOrDefault(p => !p.isBarbarians && p.id != harness.HumanPlayer.id);
		Tile targetTile = capital.location.neighbors.Values.FirstOrDefault(t => t != Tile.NONE && t.IsLand() && t.cityAtTile == null);
		if (bombardProto != null && enemy != null && targetTile != null) {
			UnitPrototype defenderProto = harness.GameData.unitPrototypes.First(p => p.defense > 0 && p.attack > 0);
			MapUnit attacker = bombardProto.GetInstance(
				harness.GameData.ids.CreateID(bombardProto.name),
				bombardProto,
				harness.HumanPlayer,
				harness.HumanPlayer.civilization,
				capital.location);
			attacker.experienceLevelKey = harness.GameData.defaultExperienceLevelKey;
			attacker.experienceLevel = harness.GameData.defaultExperienceLevel;
			attacker.hitPointsRemaining = attacker.maxHitPoints;
			attacker.movementPoints.reset(bombardProto.movement);
			capital.location.unitsOnTile.Add(attacker);
			harness.HumanPlayer.AddUnit(attacker);
			harness.GameData.mapUnits.Add(attacker);

			MapUnit defender = defenderProto.GetInstance(
				harness.GameData.ids.CreateID(defenderProto.name),
				defenderProto,
				enemy,
				enemy.civilization,
				targetTile);
			defender.experienceLevelKey = harness.GameData.defaultExperienceLevelKey;
			defender.experienceLevel = harness.GameData.defaultExperienceLevel;
			defender.hitPointsRemaining = defender.maxHitPoints;
			targetTile.unitsOnTile.Add(defender);
			enemy.AddUnit(defender);
			harness.GameData.mapUnits.Add(defender);

			harness.HumanPlayer.DeclareWarOn(enemy, harness.GameData.turn);
			harness.SendCommand(new MsgBombard(attacker.id, targetTile));
		}

		// Move a non-settler unit if one is available and has a valid land neighbor.
		MapUnit mobileUnit = harness.HumanPlayer.units.FirstOrDefault(u => u.movementPoints.canMove && u.WorkerJob == null);
		if (mobileUnit != null) {
			foreach (var (dir, neighbor) in mobileUnit.location.neighbors) {
				if (neighbor != Tile.NONE && neighbor.IsLand() && neighbor.unitsOnTile.All(u => u.owner == harness.HumanPlayer)) {
					harness.SendCommand(new MsgMoveUnit(mobileUnit.id, dir));
					break;
				}
			}
		}

		// Fortify any remaining idle human unit.
		MapUnit unitToFortify = harness.HumanPlayer.units.FirstOrDefault(u => u.WorkerJob == null);
		if (unitToFortify != null) {
			harness.SendCommand(new MsgSetFortification(unitToFortify.id, fortifyElseWake: true));
		}

		// Advance 10 turns while AI civilizations expand and interact.
		for (int t = 0; t < 10; t++) {
			harness.EndTurn();
		}

		Assert.Equal(10, harness.GameData.turn);
		Assert.Contains(harness.HumanPlayer.cities, c => c.name == "Golden Capital");
		Assert.Contains(harness.RecordedUiEvents, e => e.MessageType == nameof(MsgShowScienceAdvisor));
		Assert.Contains(harness.RecordedUiEvents, e => e.MessageType == nameof(MsgUpdateUiAfterDomesticChange));

		string snapshot = harness.CaptureCanonicalJson();
		SimulationHarness.AssertMatchesGolden("standalone_scripted_commands", snapshot);
		harness.AssertMatchesGoldenEventTrace("standalone_scripted_commands");
	}

	[Fact]
	public async Task ScriptedWarAndCombat_MatchesGolden() {
		const int seed = 987654;

		SaveGame save = CreateDenseObserverSave(seed);
		SimulationHarness harness = await SimulationHarness.StartHeadlessGameAsync(save);

		// Let civs expand, meet neighbors, and build standing armies.
		harness.RunObserverTurns(40);

		// Declare war between neighboring civs that have already met (exercises DeclareWarOn + GameData.rng).
		int warsDeclared = 0;
		var nonBarbPlayers = harness.GameData.players
			.Where(p => !p.isBarbarians && p.cities.Count > 0)
			.OrderBy(p => p.id.ToString())
			.ToList();

		for (int i = 0; i < nonBarbPlayers.Count; i++) {
			Player aggressor = nonBarbPlayers[i];
			foreach (Player target in nonBarbPlayers.Skip(i + 1)) {
				if (aggressor.playerRelationships.TryGetValue(target.id, out PlayerRelationship rel) && !rel.AtWar()) {
					aggressor.DeclareWarOn(target, harness.GameData.turn);
					warsDeclared++;
				}
			}
		}

		Assert.True(warsDeclared > 0, "Expected at least one pair of met civilizations to declare war.");

		// Play 30 turns of active wartime AI combat, city defense, and diplomacy.
		harness.RunObserverTurns(30);

		Assert.Equal(70, harness.GameData.turn);
		Assert.Contains(
			harness.GameData.players.SelectMany(p => p.playerRelationships.Values),
			r => r.warDeclarationCount > 0);

		string snapshot = harness.CaptureCanonicalJson();
		SimulationHarness.AssertMatchesGolden("standalone_war_and_combat", snapshot);
		harness.AssertMatchesGoldenEventTrace("standalone_war_and_combat");
	}
}
