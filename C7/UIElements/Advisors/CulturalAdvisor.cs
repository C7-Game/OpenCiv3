using System;
using C7.UIElements.MiniMap;
using C7Engine;
using C7GameData;
using C7GameData.Advisors;
using Godot;

[GlobalClass]
[Tool]
public partial class CulturalAdvisor : Control {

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

	CulturalData data;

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
		citiesContainer.GetChild<CulturalCityRow>(0).SetButtonPressed(SelectCity);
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

			data ??= new CulturalData(gameData);
			data.Load();
			ShowCities();
		});
	}

	void ShowCities() {
		currentDate.Text = data.Date;
		totalCulture.Text = data.TotalCulture;
		int index = 0;
		foreach (CulturalData.CityRow city in data.Cities) {
			int count = citiesContainer.GetChildCount();
			if (count <= index) {
				// the first row is defined in the scene file, duplicate it for the additional rows needed
				CulturalCityRow newRow = citiesContainer.GetChild<CulturalCityRow>(0).NewRow(index);
				citiesContainer.AddChild(newRow);
				newRow.SetButtonPressed(SelectCity);
			}
			citiesContainer.GetChild<CulturalCityRow>(index).Show(city);
			index++;
		}
		if (data.Cities.Count > 0) SelectCity(0);

		// if there's too many rows, hide the extras
		while (index < citiesContainer.GetChildCount()) {
			citiesContainer.GetChild<CulturalCityRow>(index++).Visible = false;
		}
	}

	void SelectCity(int cityIndex) {
		City cityToShow = data.SelectCity(cityIndex);
		if (cityToShow is not null) {
			SignalShowCityScreen(cityToShow);

		} else {
			ShowSelectedCity(cityIndex);

			int index = 0;
			foreach (CulturalData.BuildingRow building in data.Buildings) {
				if (buildingsContainer.GetChildCount() <= index) {
					// the first row is defined in the scene file, duplicate it for the additional rows needed
					buildingsContainer.AddChild(buildingsContainer.GetChild<CulturalBuildingRow>(0).NewRow());
				}
				buildingsContainer.GetChild<CulturalBuildingRow>(index).Show(building);
				index++;
			}

			// if there's too many rows, hide the extras
			while (index < buildingsContainer.GetChildCount()) {
				buildingsContainer.GetChild<CulturalBuildingRow>(index++).Visible = false;
			}
		}
	}

	void SignalShowCityScreen(City city) {
		GetParent<Advisors>().Hide();
		EmitSignal(SignalName.ShowCityScreen, new ParameterWrapper<City>(city));
	}

	void ShowSelectedCity(int cityIndex) {
		cityName.Text = data.Cities[cityIndex].Name;

		// calculate the position of the city in the minimap
		float x = MathF.Round(data.XFactor * (miniMap.OffsetRight - miniMap.OffsetLeft + 1) + miniMap.OffsetLeft);
		float y = MathF.Round(data.YFactor * (miniMap.OffsetBottom - miniMap.OffsetTop + 1) + miniMap.OffsetTop);

		// position the 'cross hairs' over the city location
		cityHorizontal.SetPointPosition(0, new Vector2(cityHorizontal.Points[0].X, y));
		cityHorizontal.SetPointPosition(1, new Vector2(cityHorizontal.Points[1].X, y));
		cityVertical.SetPointPosition(0, new Vector2(x, cityVertical.Points[0].Y));
		cityVertical.SetPointPosition(1, new Vector2(x, cityVertical.Points[1].Y));
	}
}
