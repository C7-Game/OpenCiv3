using C7GameData;

namespace C7Engine.GameAction;

public interface ICulturalView {
	string Date { set; }
	int BuildingCount { set; }
	int CityCount { set; }
	string CityName { set; }
	string TotalCulture { set; }
	void SetCity(int index, string name, string culture, string influence, string rating, string improvements, string wonders);
	void SetBuilding(int index, Building building, string name, string date, string culture, bool isWonder);
}
