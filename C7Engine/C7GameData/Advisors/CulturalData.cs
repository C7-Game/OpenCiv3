using System;
using System.Collections.Generic;
using System.Linq;

namespace C7GameData.Advisors;

public class CulturalData(GameData data) {

	public string TotalCulture { get; private set; }
	public string Date { get; private set; }
	public List<CityRow> Cities { get; private set; }
	public float XFactor { get; private set; }
	public float YFactor { get; private set; }
	public List<BuildingRow> Buildings { get; private set; }

	public record CityRow(string Name, string Culture, float ProgressPercent, string Influence, string Rating, string Improvements, string Wonders);
	public record BuildingRow(Building Building, string Name, string Date, string Culture, bool IsWonder);

	public void Load() {
		Player player = gameData.GetFirstHumanPlayer();
		Cities = [];
		int totalCulture = 0;
		foreach (City city in player.cities) {
			int wonders = 0;
			int improvements = 0;
			foreach (Building building in city.GetBuildings()
					.Where(cb => !cb.building.IsObsolete(player)).Select(cb => cb.building)) {
				if (building.IsGreatWonder() || building.isSmallWonder) {
					wonders += building.culturePerTurn;
				} else {
					improvements += building.culturePerTurn;
				}
			}
			totalCulture += city.GetCulture();
			float progressPercent = city.GetCulture() * 100f / MathF.Pow(10f, city.GetBorderExpansionLevel());
			Cities.Add(new(
				city.name,
				city.GetCulture().ToString(),
				progressPercent,
				city.GetBorderExpansionLevel().ToString(),
				(improvements + wonders).ToString(),
				improvements.ToString(),
				wonders.ToString()));
		}
		TotalCulture = totalCulture.ToString();
		Date = gameData.timeOptions.GetDisplayTime(gameData.turn);

		selectedIndex = -1;
	}

	public City SelectCity(int cityIndex) {
		Player player = gameData.GetFirstHumanPlayer();
		City city = player.cities[cityIndex];

		if (cityIndex == selectedIndex) {
			selectedIndex = -1;
			return city;
		}

		Buildings = [];
		foreach (CityBuilding cityBuilding in city.GetBuildings()
				.Where(cb => cb.building.culturePerTurn > 0 && !cb.building.IsObsolete(player))) {
			Building building = cityBuilding.building;
			Buildings.Add(new(
				building,
			 	$"{building.name} of {city.name}",
				gameData.timeOptions.GetDisplayTimeFromRaw(cityBuilding.year),
			 	cityBuilding.totalCulture.ToString(),
				building.IsGreatWonder() || building.isSmallWonder));
		}

		// the city location on the minimap has been scaled to the minimap size.
		// calculate x and y factors based on the game map size, so the minimap location can be determined
		// the city may span a block of pixels on the minimap, the +0.5 tries to hit the center of the pixel block
		XFactor = (city.location.XCoordinate + 0.5f) / gameData.map.numTilesWide;
		YFactor = (city.location.YCoordinate + 0.5f) / gameData.map.numTilesTall;

		selectedIndex = cityIndex;
		return null;
	}

	readonly GameData gameData = data;
	int selectedIndex;
}
