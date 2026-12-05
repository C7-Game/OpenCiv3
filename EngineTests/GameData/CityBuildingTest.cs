using C7Engine;
using C7GameData;
using C7GameData.Save;
using System.Linq;
using Xunit;

namespace EngineTests.GameData;

public class CityBuildingTest {

	public CityBuildingTest() {
		EngineStorage.InitializeGameDataForTests(new C7GameData.GameData());
	}

	[Fact]
	public void ActiveConstructedBuildingsAreNotObsolete() {
		var actives = MakeCity().ActiveConstructedBuildings().ToList();
		Assert.Single(actives);
		Assert.Equal("good", actives[0].building.name);
	}

	[Fact]
	public void GetBuildingsIncludesWonderConstruction() {
		var buildings = MakeCity().GetBuildings().ToList();
		Assert.Equal(4, buildings.Count);
		Assert.Equal("good", buildings[0].building.name);
		Assert.Equal("old", buildings[1].building.name);
		Assert.Equal("bonus", buildings[2].building.name);
		Assert.Equal("near", buildings[3].building.name);
	}

	[Fact]
	public void ActiveBuildingsAreNotObsolete() {
		var buildings = MakeCity().ActiveBuildings().ToList();
		Assert.Equal(3, buildings.Count);
		Assert.Equal("good", buildings[0].building.name);
		Assert.Equal("bonus", buildings[1].building.name);
		Assert.Equal("near", buildings[2].building.name);
	}

	static City MakeCity() {
		Player owner = new();

		City city = new(new Tile(ID.FromString("tile-1")) { continent = 1 }, owner, "Test City", ID.FromString("city-1"));
		Tech obsoleter = new() {id = ID.FromString("tech-1")};
		owner.knownTechs.Add(obsoleter.id);
		city.constructed_buildings.Add(new CityBuilding { building = MakeBuilding("good") });
		Building oldBuilding = MakeBuilding("old");
		oldBuilding.renderedObsoleteBy = obsoleter;
		city.constructed_buildings.Add(new CityBuilding { building = oldBuilding });

		City wonderCity = new(new Tile(ID.FromString("tile-2")) { continent = 1 }, owner, "Wonder City", ID.FromString("city-2"));
		Building bonusBuilding = MakeBuilding("bonus");
		Building wonderBuilding = MakeBuilding("wow");
		wonderBuilding.greatWonderProperties = new() { buildingGainedInEveryCity = bonusBuilding };
		wonderCity.constructed_buildings.Add(new CityBuilding { building = wonderBuilding });

		Building nearBuilding = MakeBuilding("near");
		Building nearWonder = MakeBuilding("ooh");
		nearWonder.greatWonderProperties = new() { buildingGainedInEveryCityOnContinent = nearBuilding };
		wonderCity.constructed_buildings.Add(new CityBuilding { building = nearWonder });

		City farWonderCity = new(new Tile(ID.FromString("tile-3")) { continent = 2 }, owner, "Far City", ID.FromString("city-3"));
		Building farBuilding = MakeBuilding("far");
		Building farWonder = MakeBuilding("gee");
		farWonder.greatWonderProperties = new() { buildingGainedInEveryCityOnContinent = farBuilding };
		farWonderCity.constructed_buildings.Add(new CityBuilding { building = farWonder });

		owner.cities.Add(city);
		owner.cities.Add(wonderCity);
		owner.cities.Add(farWonderCity);
		return city;
	}

	static Building MakeBuilding(string name) {
		return new Building(new SaveBuilding { name = name }, EngineStorage.gameData);
	}
}
