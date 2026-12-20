using System.Collections.Generic;
using C7GameData;

namespace C7Engine.GameAction;

public interface ICulturalView {
	string Date { set; }
	List<CulturalBuilding> Buildings { set; }
	List<CulturalCity> Cities { set; }
	string TotalCulture { set; }
	City ShowCity { set; }
	void SelectCity(string name, float cityX, float cityY);
}

public record CulturalCity(string Name, string Culture, float ProgressPercent, string Influence, string Rating, string Improvements, string Wonders);
public record CulturalBuilding(Building Building, string Name, string Date, string Culture, bool IsWonder);
