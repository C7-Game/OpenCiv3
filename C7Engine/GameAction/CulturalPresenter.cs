using System;
using System.Collections.Generic;
using System.Linq;
using C7GameData;

namespace C7Engine.GameAction;

public class CulturalPresenter(GameData gameData, ICulturalView view) {

	public void Show() {
		view.Date = gameData.timeOptions.GetDisplayTime(gameData.turn);
		Player player = gameData.GetFirstHumanPlayer();
		List<CulturalCity> culturalCities = [];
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
			culturalCities.Add(new(
				city.name,
				city.GetCulture().ToString(),
				progressPercent,
				city.GetBorderExpansionLevel().ToString(),
				(improvements + wonders).ToString(),
				improvements.ToString(),
				wonders.ToString()));
		}
		view.Cities = culturalCities;
		view.TotalCulture = totalCulture.ToString();

		selectedIndex = -1;
		if (culturalCities.Count > 0) SelectCity(0);
	}

	public void SelectCity(int index) {
		Player player = gameData.GetFirstHumanPlayer();
		City city = player.cities[index];

		if (index == selectedIndex) {
			// if already selected, show the city screen
			selectedIndex = -1;
			view.ShowCity = city;

		} else {
			// otherwise, update the view with the newly selected city
			selectedIndex = index;

			// the city location on the minimap has been scaled to the minimap size.
			// calculate x and y factors based on the game map size, so the minimap location can be determined
			// the city may span a block of pixels on the minimap, the +0.5 tries to hit the center of the pixel block
			view.SelectCity(city.name,
				 (city.location.XCoordinate + 0.5f) / gameData.map.numTilesWide,
				(city.location.YCoordinate + 0.5f) / gameData.map.numTilesTall);

			List<CulturalBuilding> culturalBuildings = [];
			foreach (CityBuilding cityBuilding in city.GetBuildings()
					.Where(cb => cb.building.culturePerTurn > 0 && !cb.building.IsObsolete(player))) {
				Building building = cityBuilding.building;
				culturalBuildings.Add(new(
					building,
				 	building.name,
					gameData.timeOptions.GetDisplayTimeFromRaw(cityBuilding.year),
				 	cityBuilding.totalCulture.ToString(),
					building.IsGreatWonder() || building.isSmallWonder));
			}
			view.Buildings = culturalBuildings;
		}
	}

	int selectedIndex = -1;

	readonly GameData gameData = gameData;
	readonly ICulturalView view = view;
}
