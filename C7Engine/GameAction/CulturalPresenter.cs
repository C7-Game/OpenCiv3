using System.Collections.Generic;
using System.Linq;
using C7GameData;

namespace C7Engine.GameAction;

public class CulturalPresenter(GameData gameData) {

	public void Show(ICulturalView view) {
		view.Date = gameData.timeOptions.GetDisplayTime(gameData.turn);
		List<City> cities = gameData.GetFirstHumanPlayer().cities;
		view.CityCount = cities.Count;
		int totalCulture = 0;
		for (int i = 0; i < cities.Count; i++) {
			City city = cities[i];
			int wonders = 0;
			int improvements = 0;
			//TODO: ignore obsolete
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
	}

	readonly GameData gameData = gameData;
}
