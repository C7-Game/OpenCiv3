using System;
using System.IO;
using C7Engine;
using C7GameData;
using Godot;
using Serilog;

[GlobalClass]
public partial class Civ3FileDialog : FileDialog {
	// An object for passing information (like save file paths) between scenes.
	GlobalSingleton Global;
	private ILogger log;

	// If true, go to scenario setup after loading, for scenarios.
	public bool GoToScenarioSetupAfterLoading = false;

	public override void _Ready() {
		base._Ready();
		log = LogManager.ForContext<Civ3FileDialog>();

		FileMode = FileDialog.FileModeEnum.OpenFile;
		Access = AccessEnum.Filesystem;

		Global = GetNode<GlobalSingleton>("/root/GlobalSingleton");
		FileSelected += OnFileSelected;

		// In save mode, Godot's FileDialog clears the file name when a
		// directory is clicked (unless the name matches an existing file in
		// the current directory). Restore the name so navigating directories
		// doesn't lose it. Godot handles the selection deferred, so capture
		// the name now and restore it after Godot has run.
		if (GetVBox().FindChildren("*", nameof(Tree), true, false) is [Tree tree, ..]) {
			tree.CellSelected += () => {
				string fileName = GetLineEdit().Text;
				Callable.From(() => RestoreFileName(fileName)).CallDeferred();
			};
		}
	}

	private void RestoreFileName(string fileName) {
		LineEdit lineEdit = GetLineEdit();
		if (FileMode == FileModeEnum.SaveFile && lineEdit.Text == "" && !string.IsNullOrEmpty(fileName)) {
			lineEdit.Text = fileName;
		}
	}

	public void SetDirectoryForLoading(string absoluteDir) {
		CurrentDir = absoluteDir;
		FileMode = FileDialog.FileModeEnum.OpenFile;
	}

	public void SetDirectoryForSaving(string absoluteDir) {
		CurrentDir = absoluteDir;
		FileMode = FileDialog.FileModeEnum.SaveFile;
	}

	public void PrefillFileName(string fileName) {
		if (!string.IsNullOrEmpty(fileName)) {
			CurrentFile = fileName;
		}
	}

	public void PrefillLoadWithLatestSave() {
		SetDirectoryForLoading(SavePaths.LatestSaveDirectory);
		PrefillFileName(SavePaths.LatestSaveFileName);
	}

	private void OnFileSelected(string path) {
		if (FileMode == FileDialog.FileModeEnum.OpenFile) {
			log.Information($"loading {path}");
			Global.LoadGamePath = path;
			if (GoToScenarioSetupAfterLoading) {
				GetTree().ChangeSceneToFile("res://UIElements/NewGame/scenario_setup.tscn");
			} else {
				GetTree().ChangeSceneToFile("res://C7Game.tscn");
			}
		} else {
			if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) {
				path = path + ".json";
			}

			log.Information($"Saving game to {path}");
			EngineStorage.ReadGameData((GameData gameData) => SaveManager.Save(gameData, path));
			C7Settings.SetLatestSave(Path.GetFileName(path));
		}
	}
}
