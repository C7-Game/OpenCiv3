using System;
using C7.UIElements.MiniMap;
using C7Engine;
using C7Engine.GameAction;
using C7GameData;
using Godot;

[GlobalClass]
[Tool]
public partial class CulturalAdvisor : Control, ICulturalView {

	[Export] TextureRect background;
	[Export] TextureRect miniMap;
	[Export] VBoxContainer buildingsContainer;
	[Export] Label cityName;
	[Export] Line2D cityHorizontal;
	[Export] Line2D cityVertical;
	[Export] VBoxContainer citiesContainer;
	[Export] Label currentDate;
	[Export] Label totalCulture;
	[Export] TextureButton navBarButton;

	[Signal] public delegate void ShowCityScreenEventHandler();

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
		_advisorHead = AdvisorUtils.CreateAdvisorHead(background, AdvisorHead.Advisor.Culture);
		_close = AdvisorUtils.CreateExitButton(background);
		_close.Pressed += () => { GetParent<Advisors>().Hide(); };
		(_dialogBox, _dialogBoxLabel) = AdvisorUtils.CreateAdvisorDialogBox(background);
		AdvisorUtils.CreateAdvisorTitle(background, background.Texture.GetWidth(), "CULTURAL ADVISOR");
	}

	public void ShowAdvisor() {
		Show();

		// indicate that the cultural button on the nav bar is already selected
		navBarButton.TextureNormal = navBarButton.TexturePressed;
		navBarButton.Disabled = true;

		EngineStorage.ReadGameData(gameData => {
			miniMap.Texture = ImageTexture.CreateFromImage(MiniMapImage.Draw(gameData));

			Player player = gameData.GetFirstHumanPlayer();
			// TODO: Choose advisor head
			_advisorHead.Texture = AdvisorHead.GetPopupImage(AdvisorHead.Advisor.Culture, AdvisorHead.Mood.Happy, player.EraIndex());

			if (presenter is null) {
				presenter = new CulturalPresenter(gameData, this);
				citiesContainer.GetChild(0).GetChild(0).GetChild<Button>(0).Pressed += () => presenter.SelectCity(0);
			}
			presenter.Show();
		});
	}

	City ICulturalView.ShowCity {
		set {
			GetParent<Advisors>().Hide();
			EmitSignal(SignalName.ShowCityScreen, new ParameterWrapper<City>(value));
		}
	}

	string ICulturalView.Date { set => currentDate.Text = value; }
	string ICulturalView.TotalCulture { set => totalCulture.Text = value; }

	void ICulturalView.SetCityRow(int index, string name, string culture, float percent, string influence, string rating, string improvements, string wonders) {
		HBoxContainer row = citiesContainer.GetChild(index).GetChild<HBoxContainer>(0);

		// set focus on the first city
		if (index == 0) row.GetChild<Button>(0).GrabFocus();

		row.GetChild<Button>(0).Text = name;
		row.GetChild<Label>(1).Text = culture;
		row.GetChild<Label>(2).Text = influence;
		row.GetChild<Label>(3).Text = rating;
		row.GetChild<Label>(4).Text = "=";
		row.GetChild<Label>(5).Text = improvements;
		row.GetChild<Label>(6).Text = "+";
		row.GetChild<Label>(7).Text = wonders;
		citiesContainer.GetChild(index).GetChild<ProgressBar>(1).SetValueNoSignal(percent);
		row.Visible = true;
	}

	void ICulturalView.SetBuildingRow(int index, Building building, string name, string date, string culture, bool isWonder) {
		HBoxContainer row = buildingsContainer.GetChild<HBoxContainer>(index);
		row.GetChild<TextureRect>(0).Texture = TextureLoader.Load("building_icons.small", building, useCache: true);
		VBoxContainer textLines = row.GetChild<VBoxContainer>(1);

		// (I couldn't figure out how to access the colors defined in the scene file, so they are duplicated here)
		LabelSettings settings = new() { FontSize = 11, FontColor = isWonder ? Colors.Firebrick : Colors.Olive};

		textLines.GetChild<Label>(0).Text = $"{name} of {cityName.Text}";
		textLines.GetChild<Label>(0).LabelSettings = settings;
		textLines.GetChild<Label>(1).Text = $"Built in {date}";
		textLines.GetChild(2).GetChild<Label>(1).Text = culture;
		textLines.GetChild(2).GetChild<Label>(1).LabelSettings = settings;
		row.Visible = true;
	}

	void ICulturalView.SelectCity(string name, float cityXFactor, float cityYFactor) {
		cityName.Text = name;

		// calculate the position of the city in the minimap
		float x = MathF.Round(cityXFactor * (miniMap.OffsetRight - miniMap.OffsetLeft + 1) + miniMap.OffsetLeft);
		float y = MathF.Round(cityYFactor * (miniMap.OffsetBottom - miniMap.OffsetTop + 1) + miniMap.OffsetTop);

		// position the 'cross hairs' over the city location
		cityHorizontal.SetPointPosition(0, new Vector2(cityHorizontal.Points[0].X, y));
		cityHorizontal.SetPointPosition(1, new Vector2(cityHorizontal.Points[1].X, y));
		cityVertical.SetPointPosition(0, new Vector2(x, cityVertical.Points[0].Y));
		cityVertical.SetPointPosition(1, new Vector2(x, cityVertical.Points[1].Y));
	}

	int ICulturalView.CityCount {
		set {
			// the first row is defined in the scene file, duplicate it for the additional rows needed
			while (citiesContainer.GetChildCount() < value) {
				int count = citiesContainer.GetChildCount();
				Node newRow = citiesContainer.GetChild(0).Duplicate();
				citiesContainer.AddChild(newRow);
				newRow.GetChild(0).GetChild<Button>(0).Pressed += () => presenter.SelectCity(count);
			}

			// if there's too many rows, hide the extras
			for (int i = value; i < citiesContainer.GetChildCount(); i++) {
				citiesContainer.GetChild<VBoxContainer>(i).Visible = false;
			}
		}
	}

	int ICulturalView.BuildingCount {
		set {
			// the first row is defined in the scene file, duplicate it for the additional rows needed
			while (buildingsContainer.GetChildCount() < value) {
				buildingsContainer.AddChild(buildingsContainer.GetChild(0).Duplicate());
			}

			// if there's too many rows, hide the extras
			for (int i = value; i < buildingsContainer.GetChildCount(); i++) {
				buildingsContainer.GetChild<HBoxContainer>(i).Visible = false;
			}
		}
	}
}
