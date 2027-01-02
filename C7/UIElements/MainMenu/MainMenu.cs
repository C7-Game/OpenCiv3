using Godot;
using System;
using System.IO;
using C7Engine;
using Serilog;

public partial class MainMenu : Node {
	private ILogger log;

	[Export]
	Civ3FileDialog LoadDialog;
	[Export]
	Control NoCiv3Options;
	[Export]
	FileDialog SetCiv3HomeDialog;
	[Export]
	Civ3FileDialog LoadScenarioDialog;
	[Export]
	MenuButtonContainer ButtonContainer;
	[Export]
	Preferences preferences;

	GlobalSingleton Global;

	public override void _EnterTree() {
		GlobalAudio.manager = GetNode<AudioManager>("/root/GlobalAudioManager");

		base._EnterTree();
	}

	public override void _Ready() {
		log = LogManager.ForContext<MainMenu>();
		log.Debug("enter MainMenu._Ready");

		// Log where we're loading data from and whether the original
		// Civilization III media was found. This makes path-related problems
		// (missing C7.ini, an unset civ3InstallDir) diagnosable from the log
		// instead of only showing up as missing or placeholder graphics.
		log.Information("Data dir: {GameDir}; settings: {SettingsFile}; civ3 install: {Civ3Root}; standalone media: {Standalone}, classic media available: {Classic}",
			GamePaths.BaseDir, C7Settings.SettingsFilePath, Util.Civ3Root,
			C7Settings.UseStandaloneMode(), ClassicGraphicsAvailable());

		DisplayServer.WindowSetTitle((string)ProjectSettings.GetSetting("application/config/name"));

		try {
			ConnectButtonSignals();
			DisplayTitleScreen();
			PlayMusic();
		} catch (Exception ex) {
			log.Error(ex, "Could not set up the main menu");
		}
	}

	private void DisplayTitleScreen() {
		// To pass data between scenes, putting path string in a global singleton and reading it later in createGame
		Global = GetNode<GlobalSingleton>("/root/GlobalSingleton");
		Global.ResetLoadGameFields();

		LoadScenarioDialog.SetDirectoryForLoading(Path.Combine(Util.Civ3Root, "Conquests", "Scenarios"));
		LoadScenarioDialog.GoToScenarioSetupAfterLoading = true;

		if (!C7Settings.UseStandaloneMode() && !ClassicGraphicsAvailable()) {
			NoCiv3Options.Visible = true;
			ButtonContainer.Visible = false;
			return;
		}

		ButtonContainer.Visible = true;

		// TODO: enable buttons as features are implemented
		ButtonContainer.Tutorial.Visible = false;
		ButtonContainer.HallOfFame.Visible = false;

		SetToggleGraphicsText();

		// We can't toggle to using civ3 graphics in standalone mode.
		if (C7Settings.UseStandaloneMode() && !ClassicGraphicsAvailable()) {
			ButtonContainer.ToggleGraphics.Visible = false;
		}

		// Hide if valid path is present as proven by reaching this point in code
		NoCiv3Options.Visible = false;
	}

	private void ConnectButtonSignals() {
		ButtonContainer.NewGame.Pressed += GoToWorldSetup;
		ButtonContainer.QuickStart.Pressed += QuickStartGame;
		ButtonContainer.Tutorial.Pressed += QuickStartGame;
		ButtonContainer.LoadGame.Pressed += LoadGame;
		ButtonContainer.LoadScenario.Pressed += LoadScenario;
		ButtonContainer.HallOfFame.Pressed += HallOfFame;
		ButtonContainer.Preferences.Pressed += ShowPreferences;
		ButtonContainer.Credits.Pressed += showCredits;
		ButtonContainer.Exit.Pressed += _on_Exit_pressed;
		ButtonContainer.ToggleGraphics.Pressed += ToggleGraphicsPressed;
	}

	private void ToggleGraphicsPressed() {
		Global.ToggleStandaloneMode();
		GetTree().ChangeSceneToFile("res://UIElements/MainMenu/main_menu.tscn");
	}

	private bool ClassicGraphicsAvailable() {
		if (string.IsNullOrEmpty(Util.Civ3Root)) {
			return false;
		}

		string[] basePaths = ["Conquests", "civ3PTW", ""];
		foreach (string basePath in basePaths) {
			string relPath = string.IsNullOrEmpty(basePath) ? "Art/buttonsFINAL.pcx" : $"{basePath}/Art/buttonsFINAL.pcx";
			if (Util.FileExistsIgnoringCase(Util.Civ3Root, relPath) != null) {
				return true;
			}
		}

		return false;
	}

	private void SetToggleGraphicsText() {
		if (C7Settings.UseStandaloneMode()) {
			ButtonContainer.ToggleGraphics.Text = "Use Civilization III Media";
		} else {
			ButtonContainer.ToggleGraphics.Text = "Use OpenCiv3 Media";
		}
	}

	public void GoToWorldSetup() {
		PlayButtonPressedSound();
		GetTree().ChangeSceneToFile("res://UIElements/NewGame/world_setup.tscn");
	}

	public void QuickStartGame() {
		log.Information("start game button pressed");
		PlayButtonPressedSound();
		QuickStartSetup.Init(Global);
		GetTree().ChangeSceneToFile("res://C7Game.tscn");
	}

	public void LoadGame() {
		log.Information("load game button pressed");
		PlayButtonPressedSound();
		LoadDialog.PrefillLoadWithLatestSave();
		LoadDialog.Popup();
	}

	public void LoadScenario() {
		log.Information("load scenario button pressed");
		PlayButtonPressedSound();
		LoadScenarioDialog.Popup();
	}

	public void showCredits() {
		log.Information("credits button pressed");
		GetTree().ChangeSceneToFile("res://UIElements/Credits/Credits.tscn");
	}

	public void HallOfFame() {
		PlayButtonPressedSound();
	}

	public void ShowPreferences() {
		PlayButtonPressedSound();
		preferences.ShowPreferences();
	}

	public void _on_Exit_pressed() {
		GetTree().Quit(); // no need to notify the scene tree
	}

	private void _on_SetCiv3Home_pressed() {
		SetCiv3HomeDialog.Popup();
	}

	private void _on_SetCiv3HomeDialog_dir_selected(string path) {
		Util.Civ3Root = path;
		C7Settings.SetValue(C7Settings.Locations.SectionName, C7Settings.Locations.Civ3InstallDir, path);
		C7Settings.SaveSettings();
		// Rebuild the scene rather than just refreshing visibility. The menu
		// buttons load their textures in _Ready, which failed when no Civ3 data
		// was available, and _Ready does not run again on the existing nodes.
		GetTree().ReloadCurrentScene();
	}

	private void UseStandaloneModePressed() {
		Global.ActivateGameMode(GamePaths.standalone);
		// Same reason as above: the existing buttons were built with the civ3
		// texture config and failed without Civ3 data. Reloading rebuilds them
		// with the standalone (png) textures.
		GetTree().ReloadCurrentScene();
	}

	private void PlayMusic() {
		GlobalAudio.manager.PlayMusic("menu.main_menu_1");
	}

	private void PlayButtonPressedSound() {
		GlobalAudio.manager.PlayUIAudio("buttons.button_1");
	}
}
