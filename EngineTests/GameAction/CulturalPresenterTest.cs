using System.Collections.Generic;
using C7Engine;
using C7Engine.GameAction;
using C7GameData;
using C7GameData.Save;
using EngineTests.Utils;
using Xunit;

namespace EngineTests.GameAction;

public class CulturalPresenterTest : ICulturalView {
	public CulturalPresenterTest() {
		SaveGameFixture fixture = new();
		gameData = fixture.saveGame.ToGameData(fixture.behaviors);
		EngineStorage.InitializeGameDataForTests(gameData);
		presenter = new CulturalPresenter(gameData, this);
	}

	[Fact]
	public void CityDataAreDisplayed() {
		MakeWorld();
		presenter.Show();
		Assert.Equal("550 BC", Date);
		Assert.Equal(2, CityCount);
		Assert.Equal("132", TotalCulture);
		Assert.Equal(2, cityData.Count);
		Assert.Equal("Numero Un,123,12.3,3,0,0,0", cityData[0]);
		Assert.Equal("Calgary,9,90,1,11,3,8", cityData[1]);
		Assert.Equal("Numero Un", cityName);
		Assert.Equal(0, BuildingCount);
		Assert.Empty(buildingData);
	}

	[Fact]
	public void BuildingDataAreDisplayed() {
		MakeWorld();
		presenter.Show();
		presenter.SelectCity(1);
		Assert.Equal("Calgary", cityName);
		Assert.Equal(4, BuildingCount);
		Assert.Equal(4, buildingData.Count);
		Assert.Equal("1,Library,3500 BC,123,False", buildingData[0]);
		Assert.Equal("2,Temple,150 BC,456,False", buildingData[1]);
		Assert.Equal("3,Magic Barn,300 AD,789,True", buildingData[2]);
		Assert.Equal("4,Great Garage,1250 AD,3000,True", buildingData[3]);
	}

	[Fact]
	public void ObsoleteBuildingDataIsIgnored() {
		MakeWorld();
		gameData.GetFirstHumanPlayer().knownTechs.Add(obsoletingTech.id);
		presenter.Show();
		presenter.SelectCity(1);
		Assert.Equal("Calgary,9,90,1,6,3,3", cityData[1]);
		Assert.Equal(3, BuildingCount);
		Assert.Equal(3, buildingData.Count);
		Assert.Equal("1,Library,3500 BC,123,False", buildingData[0]);
		Assert.Equal("2,Temple,150 BC,456,False", buildingData[1]);
		Assert.Equal("3,Magic Barn,300 AD,789,True", buildingData[2]);
	}

	[Fact]
	public void CityMapFactorsAreCalculated() {
		MakeWorld();
		presenter.Show();
		presenter.SelectCity(1);
		Assert.Equal("Calgary", cityName);
		Assert.Equal(0.205f, cityX, 3);
		Assert.Equal(0.105f, cityY, 3);
	}

	[Fact]
	public void SelectionOfSelectedCityShowsCityScreen() {
		MakeWorld();
		presenter.Show();
		presenter.SelectCity(1);
		presenter.SelectCity(1);
		Assert.Equal("Calgary", ShowCity.name);
	}

	[Fact]
	public void SelectionOfUnselectedCityDoesNotShowCityScreen() {
		MakeWorld();
		presenter.Show();
		presenter.SelectCity(1);
		presenter.SelectCity(0);
		Assert.Null(ShowCity);
	}

	[Fact]
	public void ReopenAdvisorDoesNotShowCityScreen() {
		MakeWorld();
		presenter.Show();
		presenter.Show();
		Assert.Null(ShowCity);
	}

	private void MakeWorld() {
		cityData = [];
		buildingData = [];

		gameData.turn = 100;
		Player player = gameData.GetFirstHumanPlayer();

		City city_1 = new() {
			name = "Numero Un",
			owner = player,
			location = new Tile(ID.FromString("t-1")) {XCoordinate = 10, YCoordinate = 5},
			constructed_buildings = []
		};
		city_1.perPlayerCulture[player] = 123;
		player.cities.Add(city_1);

		City city_2 = new() {
			name = "Calgary",
			owner = player,
			location = new Tile(ID.FromString("t-2")) {XCoordinate = 20, YCoordinate = 10},
			constructed_buildings = [
				Build(-3500, 123, null, new SaveBuilding() { iconRowIndex = 1, name ="Library", culturePerTurn = 1 }),
				Build(-150, 456, null, new SaveBuilding() { iconRowIndex = 2, name ="Temple", culturePerTurn = 2 }),
				Build(300, 789, null, new SaveBuilding() { iconRowIndex = 3, name ="Magic Barn", culturePerTurn = 3, isSmallWonder = true }),
				Build(1250, 3000, obsoletingTech, new SaveBuilding()
					{ iconRowIndex = 4, name ="Great Garage", culturePerTurn = 5, greatWonderProperties = new() })
			]
		};
		city_2.perPlayerCulture[player] = 9;
		player.cities.Add(city_2);
	}

	CityBuilding Build(int year, int totalCulture, Tech renderedObsolete, SaveBuilding saveBuilding) {
		Building building = new(saveBuilding, gameData) { renderedObsoleteBy = renderedObsolete };
		return new CityBuilding() { building = building, year = year, totalCulture = totalCulture };
	}

	public string Date { get; set; }
	public int CityCount { get; set; }
	public string TotalCulture { get; set; }
	public int BuildingCount { get; set; }
	public City ShowCity { get; set; }

	void ICulturalView.SetCityRow(int index, string name, string culture, float progressPercent, string influence, string rating, string improvements, string wonders) {
		cityData[index] = $"{name},{culture},{progressPercent},{influence},{rating},{improvements},{wonders}";
	}

	void ICulturalView.SetBuildingRow(int index, Building building, string name, string date, string culture, bool isWonder) {
		buildingData[index] = $"{building.iconRowIndex},{name},{date},{culture},{isWonder}";
	}

	void ICulturalView.SelectCity(string name, float cityX, float cityY) {
		cityName = name;
		this.cityX = cityX;
		this.cityY = cityY;
	}

	readonly CulturalPresenter presenter;
	Dictionary<int, string> cityData;
	Dictionary<int, string> buildingData;
	string cityName;
	float cityX;
	float cityY;
	readonly C7GameData.GameData gameData;
	readonly Tech obsoletingTech = new() {id = ID.FromString("tech-1") };
}
