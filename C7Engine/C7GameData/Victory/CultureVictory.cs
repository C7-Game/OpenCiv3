using System.Collections.Generic;
using System.Linq;

namespace C7GameData;

public class CultureVictory : IVictory {
	private readonly int _oneCityCultureLimit;
	private readonly int _allCitiesCultureLimit;
	private readonly bool _requireDoubleLead;

	public CultureVictory(int oneCityCultureLimit, int allCitiesCultureLimit, bool requireDoubleLead) {
		_oneCityCultureLimit = oneCityCultureLimit;
		_allCitiesCultureLimit = allCitiesCultureLimit;
		_requireDoubleLead = requireDoubleLead;
	}

	public string Header() => "Cultural";

	public VictoryStatus Evaluate(Player player, GameData gameData) {
		City largestCity = player.cities.OrderByDescending(c => c.GetCulture()).FirstOrDefault();
		int largestCityCulture = largestCity?.GetCulture() ?? 0;
		int totalCulture = player.cities.Sum(c => c.GetCulture());
		int topRivalCulture = gameData.GetRivals(player)
			.Select(rival => rival.cities.Sum(c => c.GetCulture()))
			.DefaultIfEmpty(0)
			.Max();

		return new VictoryStatus {
			Player = player,
			LargestCityCulture = largestCityCulture,
			LargestCityName = largestCity?.name ?? "",
			TotalCulture = totalCulture,
			TopRivalCulture = topRivalCulture,
		};
	}

	private bool WonInOneCity(VictoryStatus status) =>
		status.LargestCityCulture >= _oneCityCultureLimit;

	private bool WonAcrossEmpire(VictoryStatus status) =>
		status.TotalCulture >= _allCitiesCultureLimit &&
		(!_requireDoubleLead || status.TotalCulture >= 2L * status.TopRivalCulture);

	public bool HasVictory(VictoryStatus status) =>
		WonInOneCity(status) || WonAcrossEmpire(status);

	public string Detail(VictoryStatus status) {
		bool byCity = WonInOneCity(status);
		bool byEmpire = WonAcrossEmpire(status);
		if (byCity && byEmpire)
			return "city and empire";
		if (byCity)
			return "city";
		if (byEmpire)
			return "empire";
		return "";
	}

	public IEnumerable<string[]> GenerateStatusRows(VictoryStatus status, List<VictoryStatus> rivalStatuses) {
		yield return OneCityPrint(status, rivalStatuses);
		yield return AllCitiesPrint(status, rivalStatuses);
	}

	private string[] OneCityPrint(VictoryStatus status, List<VictoryStatus> rivalStatuses) {
		VictoryStatus topRival = rivalStatuses.OrderByDescending(r => r.LargestCityCulture).FirstOrDefault();
		string rivalCity = topRival?.LargestCityName ?? "";
		string rivalCiv = topRival?.Player?.civilization?.name ?? "";
		string rivalLabel = rivalCity.Length == 0 ? rivalCiv : $"{rivalCity} ({rivalCiv})";
		int rivalCulture = topRival?.LargestCityCulture ?? 0;
		string cityName = string.IsNullOrEmpty(status.LargestCityName) ? "None" : status.LargestCityName;

		return [
			"One City",
			$"{_oneCityCultureLimit}",
			cityName,
			$"{status.LargestCityCulture}",
			rivalLabel,
			rivalCulture == 0 ? "" : $"{rivalCulture}"
		];
	}

	private string[] AllCitiesPrint(VictoryStatus status, List<VictoryStatus> rivalStatuses) {
		VictoryStatus topRival = rivalStatuses.OrderByDescending(r => r.TotalCulture).FirstOrDefault();
		string rivalName = topRival?.Player?.civilization?.name ?? "";
		int rivalCulture = topRival?.TotalCulture ?? 0;
		string limit = _requireDoubleLead ? $"{_allCitiesCultureLimit} (2x)" : $"{_allCitiesCultureLimit}";

		return [
			"Entire Civilization",
			limit,
			"Entire civilization",
			$"{status.TotalCulture}",
			rivalName,
			rivalCulture == 0 ? "" : $"{rivalCulture}"
		];
	}
}
