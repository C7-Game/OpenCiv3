using C7Engine;
using C7Engine.GameAction;
using C7GameData;
using Godot;

[GlobalClass]
[Tool]
public partial class CulturalAdvisor : Control, ICulturalView {

	[Export] TextureRect background;
	[Export] VBoxContainer buildingsContainer;
	[Export] Label cityName;
	[Export] VBoxContainer citiesContainer;
	[Export] Label currentDate;
	[Export] Label totalCulture;

	private TextureButton _close;
	private TextureRect _advisorHead;
	private TextureButton _dialogBox;
	private Label _dialogBoxLabel;

	CulturalPresenter presenter;

	public CulturalAdvisor() {
		MouseFilter = MouseFilterEnum.Stop;
	}

	public override void _Ready() {
		CreateUI();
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

			presenter = new CulturalPresenter(gameData, this);
			citiesContainer.GetChild(0).GetChild<Button>(0).Pressed += () => presenter.ShowBuildings(0);
			presenter.Show();
		});
	}

	string ICulturalView.Date { set => currentDate.Text = value; }
	string ICulturalView.TotalCulture { set => totalCulture.Text = value; }
	string ICulturalView.CityName { set => cityName.Text = value; }

	void ICulturalView.SetCity(int index, string name, string culture, string influence, string rating, string improvements, string wonders) {
		HBoxContainer row = citiesContainer.GetChild<HBoxContainer>(index);
		row.GetChild<Button>(0).Text = name;
		row.GetChild<Label>(1).Text = culture;
		row.GetChild<Label>(2).Text = influence;
		row.GetChild<Label>(3).Text = rating;
		row.GetChild<Label>(4).Text = "=";
		row.GetChild<Label>(5).Text = improvements;
		row.GetChild<Label>(6).Text = "+";
		row.GetChild<Label>(7).Text = wonders;
		row.Visible = true;
	}

	void ICulturalView.SetBuilding(int index, Building building, string name, string date, string culture, bool isWonder) {
		HBoxContainer row = buildingsContainer.GetChild<HBoxContainer>(index);
		row.GetChild<TextureRect>(0).Texture = TextureLoader.Load("building_icons.small", building, useCache: true);
		VBoxContainer textLines = row.GetChild<VBoxContainer>(1);
		LabelSettings settings = new() { FontSize = 11, FontColor = isWonder ? Colors.Firebrick : Colors.Olive};
		textLines.GetChild<Label>(0).Text = $"{name} of {cityName.Text}";
		textLines.GetChild<Label>(0).LabelSettings = settings;
		textLines.GetChild<Label>(1).Text = $"Built in {date}";
		textLines.GetChild(2).GetChild<Label>(1).Text = culture;
		textLines.GetChild(2).GetChild<Label>(1).LabelSettings = settings;
		row.Visible = true;
	}

	int ICulturalView.CityCount {
		set {
			while (citiesContainer.GetChildCount() < value) {
				int count = citiesContainer.GetChildCount();
				Node newRow = citiesContainer.GetChild(0).Duplicate();
				citiesContainer.AddChild(newRow);
				newRow.GetChild<Button>(0).Pressed += () => presenter.ShowBuildings(count);
			}
			for (int i = value; i < citiesContainer.GetChildCount(); i++) {
				citiesContainer.GetChild<HBoxContainer>(i).Visible = false;
			}
		}
	}

	int ICulturalView.BuildingCount {
		set {
			while (buildingsContainer.GetChildCount() < value) {
				buildingsContainer.AddChild(buildingsContainer.GetChild(0).Duplicate());
			}
			for (int i = value; i < buildingsContainer.GetChildCount(); i++) {
				buildingsContainer.GetChild<HBoxContainer>(i).Visible = false;
			}
		}
	}
}
