using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using C7Engine;
using C7Engine.Lua;
using C7GameData;
using C7GameData.Save;
using Xunit;

namespace EngineTests.Utils;

/// <summary>
/// Deterministic headless simulation harness for golden-save non-regression testing.
/// Runs standalone scenarios without requiring Civilization III assets so all tests execute in CI.
/// Set environment variable C7_UPDATE_GOLDEN=1 to regenerate committed golden snapshots.
/// </summary>
public class SimulationHarness {
	public Player HumanPlayer { get; }
	public C7GameData.GameData GameData { get; }
	public List<MessageToUI> RecordedUiMessages { get; } = new();
	public List<(int Turn, string MessageType)> RecordedUiEvents { get; } = new();

	private SimulationHarness(Player humanPlayer, C7GameData.GameData gameData) {
		HumanPlayer = humanPlayer;
		GameData = gameData;
	}

	public static SaveGame CreateStandaloneSave(
		int seed,
		int width = 60,
		int height = 60,
		int numberOfCivs = 4,
		int distanceBetweenCivs = 10,
		BarbarianActivity barbarianActivity = BarbarianActivity.Roaming) {
		GameMode.Config standalone = new("civ3", ["standalone"]);
		GameMode mode = GameMode.Load(PathUtils.GameModesDir, standalone);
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
		save.BarbarianInfo.barbarianActivity = barbarianActivity;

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
			if (nonBarbCivs.Contains(player.civilization)) {
				if (!save.History.ContainsKey(player.id.ToString())) {
					save.History[player.id.ToString()] = new List<HistTurnRecord>();
				}
			}
		}

		foreach (var mapBarbarianCamp in save.Map.barbarianCamps) {
			save.Map.tiles.First(t => t.X == mapBarbarianCamp.X && t.Y == mapBarbarianCamp.Y).overlays.Add("barbarianCamp");
			mapBarbarianCamp.overlays.Add("barbarianCamp");
		}

		return save;
	}

	public static async Task<SimulationHarness> StartHeadlessGameAsync(SaveGame save) {
		GameMode.Config basic = new("civ3");
		BehaviorEngine behaviors = GameMode.Load(PathUtils.GameModesDir, basic).behaviors;

		DrainLeftoverQueues();
		new MsgSetAnimationsEnabled(false).send();
		EngineStorage.ProcessNextMessageToEngine();

		Player human = await CreateGame.createGame(save, (_) => behaviors);
		TurnHandling.OnBeginTurn();
		TurnHandling.InitTurnData();
		await TurnHandling.AdvanceTurn();

		C7GameData.GameData gameData = null;
		EngineStorage.ReadGameData(gd => gameData = gd);

		var harness = new SimulationHarness(human, gameData);
		harness.WaitForStartTurn();
		return harness;
	}

	public void RunObserverTurns(int turns) {
		bool wasHuman = HumanPlayer.isHuman;
		HumanPlayer.isHuman = false;
		try {
			for (int i = 0; i < turns; i++) {
				new MsgEndTurn().send();
				WaitForStartTurn();
			}
		} finally {
			HumanPlayer.isHuman = wasHuman;
		}
	}

	public void SendCommand(MessageToEngine message) {
		message.send();
		EngineStorage.ProcessNextMessageToEngine();
		DrainUiMessages();
	}

	public void EndTurn() {
		new MsgEndTurn().send();
		WaitForStartTurn();
	}

	public string CaptureCanonicalJson() {
		string tempPath = Path.Combine(Path.GetTempPath(), $"c7-golden-{Guid.NewGuid():N}.json");
		try {
			SaveGame.FromGameData(GameData).Save(tempPath);
			return File.ReadAllText(tempPath, Encoding.UTF8).Replace("\r\n", "\n");
		} finally {
			if (File.Exists(tempPath)) {
				File.Delete(tempPath);
			}
		}
	}

	public string CaptureEventTrace() {
		return string.Join("\n", RecordedUiEvents.Select(e => $"turn={e.Turn} {e.MessageType}")) + "\n";
	}

	public void AssertMatchesGoldenEventTrace(string goldenName) {
		AssertMatchesGoldenText(goldenName, ".events.txt", CaptureEventTrace());
	}

	public static string ComputeSha256(string content) {
		byte[] bytes = Encoding.UTF8.GetBytes(content);
		return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
	}

	public static void AssertMatchesGolden(string goldenName, string actualJson) {
		AssertMatchesGoldenText(goldenName, ".json", actualJson);
	}

	public static void AssertMatchesGoldenText(string goldenName, string extension, string actualContent) {
		string goldenDir = PathUtils.getBasePath("Golden");
		string goldenPath = Path.Combine(goldenDir, $"{goldenName}{extension}");

		if (Environment.GetEnvironmentVariable("C7_UPDATE_GOLDEN") == "1") {
			Directory.CreateDirectory(goldenDir);
			File.WriteAllText(goldenPath, actualContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			return;
		}

		Assert.True(
			File.Exists(goldenPath),
			$"Golden snapshot not found at '{goldenPath}'. Run with C7_UPDATE_GOLDEN=1 to generate it.");

		string expectedContent = File.ReadAllText(goldenPath, Encoding.UTF8).Replace("\r\n", "\n");
		if (expectedContent == actualContent) {
			return;
		}

		string[] expectedLines = expectedContent.Split('\n');
		string[] actualLines = actualContent.Split('\n');
		int minLines = Math.Min(expectedLines.Length, actualLines.Length);
		int firstDiff = -1;
		for (int i = 0; i < minLines; i++) {
			if (expectedLines[i] != actualLines[i]) {
				firstDiff = i;
				break;
			}
		}

		string diffSummary = firstDiff >= 0
			? $"First difference at line {firstDiff + 1}:\n  Expected: {expectedLines[firstDiff]}\n  Actual:   {actualLines[firstDiff]}"
			: $"Line count differs (expected {expectedLines.Length}, actual {actualLines.Length}).";

		Assert.Fail(
			$"Golden snapshot mismatch for '{goldenName}{extension}'.\n" +
			$"  Expected SHA256: {ComputeSha256(expectedContent)}\n" +
			$"  Actual SHA256:   {ComputeSha256(actualContent)}\n" +
			$"{diffSummary}\n" +
			$"If this behavior change is intentional, re-run with C7_UPDATE_GOLDEN=1.");
	}

	private void WaitForStartTurn() {
		while (true) {
			EngineStorage.ProcessNextMessageToEngine();
			while (EngineStorage.TryDequeueNextMessageToUI(out MessageToUI msg)) {
				RecordUiMessage(msg);
				if (msg is MsgStartTurn) {
					return;
				}
			}
		}
	}

	private void DrainUiMessages() {
		while (EngineStorage.TryDequeueNextMessageToUI(out MessageToUI msg)) {
			RecordUiMessage(msg);
		}
	}

	private void RecordUiMessage(MessageToUI msg) {
		RecordedUiMessages.Add(msg);
		RecordedUiEvents.Add((GameData.turn, msg.GetType().Name));
	}

	private static void DrainLeftoverQueues() {
		while (EngineStorage.TryDequeueNextMessageToUI(out _)) { }
		while (EngineStorage.TryDequeueNextAnimationMessage(out _)) { }
	}
}
