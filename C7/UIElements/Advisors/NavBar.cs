using C7Engine;
using static TemporaryPopup;
using Godot;

public partial class NavBar : VBoxContainer {

	[Signal] public delegate void ShowSpecificAdvisorEventHandler();

	public override void _Ready() {
		for (int i = 0; i < actions.Length; i++) {
			string action = actions[i];
			GetChild<TextureButton>(i).Pressed += () => EmitSignal(SignalName.ShowSpecificAdvisor, action);
			GetChild<TextureButton>(i).Theme = GetToolTipTheme();
		}
	}

	string[] actions = [
		C7Action.ShowDomesticAdvisor,
		C7Action.ShowTradeAdvisor,
		C7Action.ShowMilitaryAdvisor,
		C7Action.ShowForeignAdvisor,
		C7Action.ShowCulturalAdvisor,
		C7Action.ShowScienceAdvisor
	];
}
