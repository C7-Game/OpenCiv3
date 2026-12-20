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
		Assert.Equal(2, Cities.Count);
		Assert.Equal("132", TotalCulture);
		AssertCityRow(0, "Numero Un,123,12.3,3,0,0,0");
		AssertCityRow(1, "Calgary,9,90,1,11,3,8");
		Assert.Equal("Numero Un", cityName);
		Assert.Empty(Buildings);
	}

	[Fact]
	public void BuildingDataAreDisplayed() {
		MakeWorld();
		presenter.Show();
		presenter.SelectCity(1);
		Assert.Equal("Calgary", cityName);
		Assert.Equal(4, Buildings.Count);
		AssertBuildingRow(0, "1,Library,3500 BC,123,False");
		AssertBuildingRow(1, "2,Temple,150 BC,456,False");
		AssertBuildingRow(2, "3,Magic Barn,300 AD,789,True");
		AssertBuildingRow(3, "4,Great Garage,1250 AD,3000,True");
	}

	[Fact]
	public void ObsoleteBuildingDataIsIgnored() {
		MakeWorld();
		gameData.GetFirstHumanPlayer().knownTechs.Add(obsoletingTech.id);
		presenter.Show();
		presenter.SelectCity(1);
		AssertCityRow(1, "Calgary,9,90,1,6,3,3");
		Assert.Equal(3, Buildings.Count);
		AssertBuildingRow(0, "1,Library,3500 BC,123,False");
		AssertBuildingRow(1, "2,Temple,150 BC,456,False");
		AssertBuildingRow(2, "3,Magic Barn,300 AD,789,True");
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

	void AssertCityRow(int index, string row) {
		CulturalCity city = Cities[index];
		Assert.Equal(row, $"{city.Name},{city.Culture},{city.ProgressPercent},{city.Influence},{city.Rating},{city.Improvements},{city.Wonders}");
	}

	void AssertBuildingRow(int index, string row) {
		CulturalBuilding building = Buildings[index];
		Assert.Equal(row, $"{building.Building.iconRowIndex},{building.Name},{building.Date},{building.Culture},{building.IsWonder}");
	}

	void MakeWorld() {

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
	public List<CulturalBuilding> Buildings { get; set; }
	public List<CulturalCity> Cities { get; set; }
	public string TotalCulture { get; set; }
	public City ShowCity { get; set; }

	void ICulturalView.SelectCity(string name, float cityX, float cityY) {
		cityName = name;
		this.cityX = cityX;
		this.cityY = cityY;
	}

	readonly CulturalPresenter presenter;
	string cityName;
	float cityX;
	float cityY;
	readonly C7GameData.GameData gameData;
	readonly Tech obsoletingTech = new() {id = ID.FromString("tech-1") };
}
