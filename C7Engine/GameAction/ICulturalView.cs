using C7GameData;

namespace C7Engine.GameAction;

public interface ICulturalView {
	string Date { set; }
	int BuildingCount { set; }
	int CityCount { set; }
	string TotalCulture { set; }
	City ShowCity { set; }
	void SelectCity(string name, float cityX, float cityY);
	void SetCityRow(int index, string name, string culture, float progressPercent, string influence, string rating, string improvements, string wonders);
	void SetBuildingRow(int index, Building building, string name, string date, string culture, bool isWonder);
}
