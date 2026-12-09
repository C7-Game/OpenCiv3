using C7Engine;
using C7Engine.GameAction;
using C7GameData;
using Godot;

[GlobalClass]
[Tool]
public partial class CulturalAdvisor : Control, ICulturalView {

	[Export] TextureRect background;
	[Export] Label currentDate;
	[Export] VBoxContainer container;
	[Export] HBoxContainer heading;
	[Export] Label totalCulture;

	private TextureButton _close;
	private TextureRect _advisorHead;
	private TextureButton _dialogBox;
	private Label _dialogBoxLabel;

	public CulturalAdvisor() {
		MouseFilter = MouseFilterEnum.Stop;
	}

	public override void _Ready() {
		this.CreateUI();
	}

	private void CreateUI() {
		background.Texture = TextureLoader.Load("advisors.culture.background");

		_advisorHead = AdvisorUtils.CreateAdvisorHead(background, AdvisorHead.Advisor.Culture);
		_close = AdvisorUtils.CreateExitButton(background);
		_close.Pressed += () => { this.GetParent<Advisors>().Hide(); };
		(_dialogBox, _dialogBoxLabel) = AdvisorUtils.CreateAdvisorDialogBox(background);

		AdvisorUtils.CreateAdvisorTitle(background, background.Texture.GetWidth(), "CULTURAL ADVISOR");
	}

	public void ShowAdvisor() {
		Show();
		EngineStorage.ReadGameData(gameData => {
			Player player = gameData.GetFirstHumanPlayer();

			// TODO: Choose advisor head
			_advisorHead.Texture = AdvisorHead.GetPopupImage(AdvisorHead.Advisor.Culture, AdvisorHead.Mood.Happy, player.EraIndex());

			new CulturalPresenter(gameData).Show(this);
		});
	}

	void ICulturalView.SetCity(int index, string name, string culture, string influence, string rating, string improvements, string wonders) {
		HBoxContainer row = container.GetChild<HBoxContainer>(index);
		row.GetChild<Label>(0).Text = name;
		row.GetChild<Label>(1).Text = culture;
		row.GetChild<Label>(2).Text = influence;
		row.GetChild<Label>(3).Text = rating;
		row.GetChild<Label>(4).Text = "=";
		row.GetChild<Label>(5).Text = improvements;
		row.GetChild<Label>(6).Text = "+";
		row.GetChild<Label>(7).Text = wonders;
	}

	string ICulturalView.Date { set => currentDate.Text = value; }

	int ICulturalView.CityCount {
		set {
			while (container.GetChildCount() < value) {
				container.AddChild(heading.Duplicate());
			}
			while (container.GetChildCount() > value) {
				HBoxContainer extra = container.GetChild<HBoxContainer>(value);
				container.RemoveChild(extra);
				extra.QueueFree();
			}
		}
	}

	string ICulturalView.TotalCulture { set => totalCulture.Text = value; }
}
