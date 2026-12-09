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
	}

	[Fact]
	public void CityDataAreDisplayed() {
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
				Build(new SaveBuilding() { culturePerTurn = 1 }),
				Build(new SaveBuilding() { culturePerTurn = 2 }),
				Build(new SaveBuilding() { culturePerTurn = 3, isSmallWonder = true }),
				Build(new SaveBuilding() { culturePerTurn = 5, greatWonderProperties = new() })
			]
		};
		city_2.perPlayerCulture[player] = 9;
		player.cities.Add(city_2);

		cityData = [];
		new CulturalPresenter(gameData).Show(this);
		Assert.Equal("550 BC", Date);
		Assert.Equal(2, CityCount);
		Assert.Equal("132", TotalCulture);
		Assert.Equal(2, cityData.Count);
		Assert.Equal("Numero Un,123,3,0,0,0", cityData[0]);
		Assert.Equal("Calgary,9,1,11,3,8", cityData[1]);
	}

	CityBuilding Build(SaveBuilding building) {
		return new CityBuilding() { building = new Building(building, gameData) };
	}

	public string Date { get; set; }
	public int CityCount { get; set; }
	public string TotalCulture { get; set; }

	void ICulturalView.SetCity(int index, string name, string culture, string influence, string rating, string improvements, string wonders) {
		cityData[index] = $"{name},{culture},{influence},{rating},{improvements},{wonders}";
	}

	Dictionary<int, string> cityData;
	readonly C7GameData.GameData gameData;
}
