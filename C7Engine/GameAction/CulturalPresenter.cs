using System.Collections.Generic;
using System.Linq;
using C7GameData;

namespace C7Engine.GameAction;

public class CulturalPresenter(GameData gameData, ICulturalView view) {

	public void Show() {
		view.Date = gameData.timeOptions.GetDisplayTime(gameData.turn);
		List<City> cities = gameData.GetFirstHumanPlayer().cities;
		view.CityCount = cities.Count;
		int totalCulture = 0;
		for (int i = 0; i < cities.Count; i++) {
			City city = cities[i];
			int wonders = 0;
			int improvements = 0;
			//TODO: ignore obsolete?
			foreach (Building building in city.GetBuildings().Select(cb => cb.building)) {
				if (building.IsGreatWonder() || building.isSmallWonder) {
					wonders += building.culturePerTurn;
				} else {
					improvements += building.culturePerTurn;
				}
			}
			totalCulture += city.GetCulture();
			view.SetCity(i, city.name, city.GetCulture().ToString(), city.GetBorderExpansionLevel().ToString(),
				(improvements + wonders).ToString(), improvements.ToString(), wonders.ToString());
		}
		view.TotalCulture = totalCulture.ToString();
		if (cities.Count > 0) ShowBuildings(0);
	}

	public void ShowBuildings(int index) {
		City city = gameData.GetFirstHumanPlayer().cities[index];
		view.CityName = city.name;
		//TODO: show obsolete or not?
		List<CityBuilding> buildings = [..city.GetBuildings().Where(cb => cb.building.culturePerTurn > 0)];
		view.BuildingCount = buildings.Count;
		for (int i = 0; i < buildings.Count; i++) {
			Building building = buildings[i].building;
			view.SetBuilding(i, building, building.name,
				gameData.timeOptions.GetDisplayTimeFromRaw(buildings[i].year), buildings[i].totalCulture.ToString(),
				building.IsGreatWonder() || building.isSmallWonder);
		}
	}

	readonly GameData gameData = gameData;
	readonly ICulturalView view = view;
}
