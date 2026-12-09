namespace C7Engine.GameAction;

public interface ICulturalView {
	string Date { set; }
	int CityCount { set; }
	void SetCity(int index, string name, string culture, string influence, string rating, string improvements, string wonders);
	string TotalCulture { set; }
}
