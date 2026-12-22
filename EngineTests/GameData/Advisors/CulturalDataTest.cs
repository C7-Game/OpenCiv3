using C7Engine;
using C7GameData;
using C7GameData.Advisors;
using C7GameData.Save;
using EngineTests.Utils;
using Xunit;

namespace EngineTests.GameData.Advisors;

public class CulturalDataTest {
	public CulturalDataTest() {
		SaveGameFixture fixture = new();
		gameData = fixture.saveGame.ToGameData(fixture.behaviors);
		EngineStorage.InitializeGameDataForTests(gameData);
		scene = new CulturalData(gameData);
	}

	[Fact]
	public void CityDataAreDisplayed() {
		MakeWorld();
		scene.Load();
		Assert.Equal("550 BC", scene.Date);
		Assert.Equal(2, scene.Cities.Count);
		Assert.Equal("132", scene.TotalCulture);
		AssertCityRow(0, "Numero Un,123,12.3,3,0,0,0");
		AssertCityRow(1, "Calgary,9,90,1,11,3,8");
	}

	[Fact]
	public void BuildingDataAreDisplayed() {
		MakeWorld();
		scene.Load();
		scene.SelectCity(1);
		Assert.Equal(4, scene.Buildings.Count);
		AssertBuildingRow(0, "1,Library of Calgary,3500 BC,123,False");
		AssertBuildingRow(1, "2,Temple of Calgary,150 BC,456,False");
		AssertBuildingRow(2, "3,Magic Barn of Calgary,300 AD,789,True");
		AssertBuildingRow(3, "4,Great Garage of Calgary,1250 AD,3000,True");
	}

	[Fact]
	public void ObsoleteBuildingDataIsIgnored() {
		MakeWorld();
		gameData.GetFirstHumanPlayer().knownTechs.Add(obsoletingTech.id);
		scene.Load();
		scene.SelectCity(1);
		AssertCityRow(1, "Calgary,9,90,1,6,3,3");
		Assert.Equal(3, scene.Buildings.Count);
		AssertBuildingRow(0, "1,Library of Calgary,3500 BC,123,False");
		AssertBuildingRow(1, "2,Temple of Calgary,150 BC,456,False");
		AssertBuildingRow(2, "3,Magic Barn of Calgary,300 AD,789,True");
	}

	[Fact]
	public void CityMapFactorsAreCalculated() {
		MakeWorld();
		scene.Load();
		scene.SelectCity(1);
		Assert.Equal(0.205f, scene.XFactor, 3);
		Assert.Equal(0.105f, scene.YFactor, 3);
	}

	[Fact]
	public void SelectionOfSelectedCityShowsCityScreen() {
		MakeWorld();
		scene.Load();
		scene.SelectCity(1);
		Assert.Equal("Calgary", scene.SelectCity(1).name);
	}

	[Fact]
	public void SelectionOfUnselectedCityDoesNotShowCityScreen() {
		MakeWorld();
		scene.Load();
		scene.SelectCity(1);
		Assert.Null(scene.SelectCity(0));
	}

	[Fact]
	public void ReopenAdvisorDoesNotShowCityScreen() {
		MakeWorld();
		scene.Load();
		scene.Load();
		Assert.Null(scene.SelectCity(0));
	}

	void AssertCityRow(int index, string row) {
		CulturalData.CityRow city = scene.Cities[index];
		Assert.Equal(row, $"{city.Name},{city.Culture},{city.ProgressPercent},{city.Influence},{city.Rating},{city.Improvements},{city.Wonders}");
	}

	void AssertBuildingRow(int index, string row) {
		CulturalData.BuildingRow building = scene.Buildings[index];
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

	public City ShowCity { get; set; }

	readonly CulturalData scene;
	readonly C7GameData.GameData gameData;
	readonly Tech obsoletingTech = new() {id = ID.FromString("tech-1") };
}
