using System;
using System.Collections.Generic;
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

	List<CulturalCity> ICulturalView.Cities {
		set {
			int index = 0;
			foreach (CulturalCity city in value) {
				int count = citiesContainer.GetChildCount();
				if (count <= index) {
					// the first row is defined in the scene file, duplicate it for the additional rows needed
					Node newRow = citiesContainer.GetChild(0).Duplicate();
					citiesContainer.AddChild(newRow);
					newRow.GetChild(0).GetChild<Button>(0).Pressed += () => presenter.SelectCity(count);
				}
				ShowCityRow(index, city);
				index++;
			}

			// if there's too many rows, hide the extras
			while (index < citiesContainer.GetChildCount()) {
				citiesContainer.GetChild<VBoxContainer>(index++).Visible = false;
			}
		}
	}

	void ShowCityRow(int index, CulturalCity city) {
		HBoxContainer row = citiesContainer.GetChild(index).GetChild<HBoxContainer>(0);

		// set focus on the first city
		if (index == 0) row.GetChild<Button>(0).GrabFocus();

		row.GetChild<Button>(0).Text = city.Name;
		row.GetChild<Label>(1).Text = city.Culture;
		row.GetChild<Label>(2).Text = city.Influence;
		row.GetChild<Label>(3).Text = city.Rating;
		row.GetChild<Label>(4).Text = "=";
		row.GetChild<Label>(5).Text = city.Improvements;
		row.GetChild<Label>(6).Text = "+";
		row.GetChild<Label>(7).Text = city.Wonders;
		citiesContainer.GetChild(index).GetChild<ProgressBar>(1).SetValueNoSignal(city.ProgressPercent);
		row.Visible = true;
	}

	List<CulturalBuilding> ICulturalView.Buildings {
		set {
			int index = 0;
			foreach (CulturalBuilding building in value) {
				if (buildingsContainer.GetChildCount() <= index) {
					// the first row is defined in the scene file, duplicate it for the additional rows needed
					buildingsContainer.AddChild(buildingsContainer.GetChild(0).Duplicate());
				}
				ShowBuildingRow(index, building);
				index++;
			}

			// if there's too many rows, hide the extras
			while (index < buildingsContainer.GetChildCount()) {
				buildingsContainer.GetChild<HBoxContainer>(index++).Visible = false;
			}
		}
	}

	void ShowBuildingRow(int index, CulturalBuilding building) {
		HBoxContainer row = buildingsContainer.GetChild<HBoxContainer>(index);
		row.GetChild<TextureRect>(0).Texture = TextureLoader.Load("building_icons.small", building.Building, useCache: true);
		VBoxContainer textLines = row.GetChild<VBoxContainer>(1);

		// (I couldn't figure out how to access the colors defined in the scene file, so they are duplicated here)
		LabelSettings settings = new() { FontSize = 11, FontColor = building.IsWonder ? Colors.Firebrick : Colors.Olive};

		textLines.GetChild<Label>(0).Text = $"{building.Name} of {cityName.Text}";
		textLines.GetChild<Label>(0).LabelSettings = settings;
		textLines.GetChild<Label>(1).Text = $"Built in {building.Date}";
		textLines.GetChild(2).GetChild<Label>(1).Text = building.Culture;
		textLines.GetChild(2).GetChild<Label>(1).LabelSettings = settings;
		row.Visible = true;
	}
}
