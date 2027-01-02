using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using C7Engine;
using C7Engine.Lua;
using C7GameData;
using C7GameData.Save;
using Serilog;
using Serilog.Core;

namespace C7.ProfileSim;

public static class Program {
	public static void Main(string[] args) {
		int turns = args.Length > 0 && int.TryParse(args[0], out int t) ? t : 100;
		int size = args.Length > 1 && int.TryParse(args[1], out int s) ? s : 100;
		int civs = args.Length > 2 && int.TryParse(args[2], out int c) ? c : 8;
		int seed = args.Length > 3 && int.TryParse(args[3], out int sd) ? sd : 424242;

		Log.Logger = Logger.None;
		string gameModesDir = FindGameModesDir();
		BehaviorEngine behaviors = GameMode.Load(gameModesDir, new GameMode.Config("civ3")).behaviors;

		var sw = Stopwatch.StartNew();
		SaveGame save = CreateStandaloneSave(gameModesDir, seed, size, size, civs, size <= 50 ? 6 : 12);
		long mapGenMs = sw.ElapsedMilliseconds;

		sw.Restart();
		(Player human, GameData gd) = StartHeadlessGame(save, behaviors);
		long initMs = sw.ElapsedMilliseconds;

		sw.Restart();
		RunObserverTurns(human, turns);
		long simMs = sw.ElapsedMilliseconds;

		Console.WriteLine(
			$"Seed={seed} Map={size}x{size} Civs={civs} | MapGen: {mapGenMs} ms | Init: {initMs} ms | " +
			$"{turns} turns: {simMs} ms ({(double)simMs / turns:F1} ms/turn) | Cities: {gd.cities.Count}, Units: {gd.mapUnits.Count}");
	}

	private static string FindGameModesDir() {
		DirectoryInfo dir = new(AppContext.BaseDirectory);
		while (dir != null) {
			string candidate = Path.Combine(dir.FullName, "src", "C7", "Lua");
			if (Directory.Exists(candidate)) {
				return candidate;
			}
			dir = dir.Parent;
		}
		throw new DirectoryNotFoundException("Could not locate 'src/C7/Lua' walking up from " + AppContext.BaseDirectory);
	}

	private static SaveGame CreateStandaloneSave(
		string gameModesDir,
		int seed,
		int width,
		int height,
		int numberOfCivs,
		int distanceBetweenCivs) {
		GameMode mode = GameMode.Load(gameModesDir, new GameMode.Config("civ3", ["standalone"]));
		SaveGame save = mode.GetSave();

		WorldSize worldSize = new() {
			width = width,
			height = height,
			numberOfCivs = numberOfCivs,
			distanceBetweenCivs = distanceBetweenCivs,
			techRate = 240,
			optimalNumberOfCities = 16,
		};

		save.Seed = seed;
		save.BarbarianInfo.barbarianActivity = BarbarianActivity.Roaming;

		WorldCharacteristics wc = new() {
			landform = WorldCharacteristics.Landform.Pangaea,
			oceanCoverage = WorldCharacteristics.OceanCoverage.Percent_70,
			age = WorldCharacteristics.Age.Billion_4,
			climate = WorldCharacteristics.Climate.Normal,
			temperature = WorldCharacteristics.Temperature.Temperate,
			worldSize = worldSize,
		};

		GameSetup gameSetup = new() {
			playerCivilization = save.Civilizations.Find(c => !c.isBarbarian),
			difficulty = save.Difficulties.First(),
			worldCharacteristics = wc,
			opponents = Enumerable.Repeat(new SelectedOpponent() { isRandom = true }, worldSize.numberOfCivs - 1).ToList(),
			victoryConditions = new VictoryConditions(),
		};

		gameSetup.Populate(save);

		var nonBarbCivs = save.Civilizations.Where(c => !c.isBarbarian).Select(c => c.name).ToList();
		foreach (var player in save.Players) {
			if (nonBarbCivs.Contains(player.civilization) && !save.History.ContainsKey(player.id.ToString())) {
				save.History[player.id.ToString()] = new List<HistTurnRecord>();
			}
		}

		foreach (var mapBarbarianCamp in save.Map.barbarianCamps) {
			save.Map.tiles.First(t => t.X == mapBarbarianCamp.X && t.Y == mapBarbarianCamp.Y).overlays.Add("barbarianCamp");
			mapBarbarianCamp.overlays.Add("barbarianCamp");
		}

		return save;
	}

	private static (Player human, GameData gameData) StartHeadlessGame(SaveGame save, BehaviorEngine behaviors) {
		while (EngineStorage.TryDequeueNextMessageToUI(out _)) { }
		while (EngineStorage.TryDequeueNextAnimationMessage(out _)) { }

		new MsgSetAnimationsEnabled(false).send();
		EngineStorage.ProcessNextMessageToEngine();

		Player human = CreateGame.createGame(save, (_) => behaviors).GetAwaiter().GetResult();
		TurnHandling.OnBeginTurn();
		TurnHandling.InitTurnData();
		TurnHandling.AdvanceTurn().GetAwaiter().GetResult();

		WaitForStartTurn();

		GameData gameData = null;
		EngineStorage.ReadGameData(gd => gameData = gd);
		return (human, gameData);
	}

	private static void RunObserverTurns(Player human, int turns) {
		bool wasHuman = human.isHuman;
		human.isHuman = false;
		try {
			for (int i = 0; i < turns; i++) {
				new MsgEndTurn().send();
				WaitForStartTurn();
			}
		} finally {
			human.isHuman = wasHuman;
		}
	}

	private static void WaitForStartTurn() {
		while (true) {
			EngineStorage.ProcessNextMessageToEngine();
			while (EngineStorage.TryDequeueNextMessageToUI(out MessageToUI msg)) {
				if (msg is MsgStartTurn) {
					return;
				}
			}
		}
	}
}
