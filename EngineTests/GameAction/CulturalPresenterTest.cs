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
		Assert.Equal("Numero Un,123,3,0,0,0", cityData[0]);
		Assert.Equal("Calgary,9,1,11,3,8", cityData[1]);
		Assert.Equal("Numero Un", CityName);
		Assert.Equal(0, BuildingCount);
		Assert.Empty( buildingData);
	}

	[Fact]
	public void BuildingDataAreDisplayed() {
		MakeWorld();
		presenter.Show();
		presenter.ShowBuildings(1);
		Assert.Equal("Calgary", CityName);
		Assert.Equal(4, BuildingCount);
		Assert.Equal(4, buildingData.Count);
		Assert.Equal("1,Library,3500 BC,123,False", buildingData[0]);
		Assert.Equal("2,Temple,150 BC,456,False", buildingData[1]);
		Assert.Equal("3,Magic Barn,300 AD,789,True", buildingData[2]);
		Assert.Equal("4,Great Garage,1250 AD,3000,True", buildingData[3]);
	}

	private void MakeWorld() {
		cityData = [];
		buildingData = [];

		gameData.turn = 100;
		Player player = gameData.GetFirstHumanPlayer();

		City city_1 = new() {
			name = "Numero Un",
			owner = player,
			constructed_buildings = []
		};
		city_1.perPlayerCulture[player] = 123;
		player.cities.Add(city_1);

		City city_2 = new() {
			name = "Calgary",
			owner = player,
			constructed_buildings = [
				Build(-3500, 123, new SaveBuilding() { iconRowIndex = 1, name ="Library", culturePerTurn = 1 }),
				Build(-150, 456, new SaveBuilding() { iconRowIndex = 2, name ="Temple", culturePerTurn = 2 }),
				Build(300, 789, new SaveBuilding() { iconRowIndex = 3, name ="Magic Barn", culturePerTurn = 3, isSmallWonder = true }),
				Build(1250, 3000, new SaveBuilding() { iconRowIndex = 4, name ="Great Garage", culturePerTurn = 5, greatWonderProperties = new() })
			]
		};
		city_2.perPlayerCulture[player] = 9;
		player.cities.Add(city_2);
	}

	CityBuilding Build(int year, int totalCulture, SaveBuilding building) {
		return new CityBuilding() { building = new Building(building, gameData), year = year, totalCulture = totalCulture };
	}

	public string Date { get; set; }
	public int CityCount { get; set; }
	public string TotalCulture { get; set; }
	public string CityName { get; set; }
	public int BuildingCount { get; set; }

	void ICulturalView.SetCity(int index, string name, string culture, string influence, string rating, string improvements, string wonders) {
		cityData[index] = $"{name},{culture},{influence},{rating},{improvements},{wonders}";
	}

	void ICulturalView.SetBuilding(int index, Building building, string name, string date, string culture, bool isWonder) {
		buildingData[index] = $"{building.iconRowIndex},{name},{date},{culture},{isWonder}";
	}

	readonly CulturalPresenter presenter;
	Dictionary<int, string> cityData;
	Dictionary<int, string> buildingData;
	readonly C7GameData.GameData gameData;
}
