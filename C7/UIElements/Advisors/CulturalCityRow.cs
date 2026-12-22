using System;
using C7GameData.Advisors;
using Godot;

public partial class CulturalCityRow : VBoxContainer {

	[Export] Button cityButton;
	[Export] Label cityCulture;
	[Export] Label cityInfluence;
	[Export] Label cityRating;
	[Export] Label cityImprovements;
	[Export] Label cityWonders;
	[Export] ProgressBar cityProgress;

	public void Show(CulturalData.CityRow city) {

		// set focus on the first city
		if (rowIndex == 0) cityButton.GrabFocus();

		cityButton.Text = city.Name;
		cityCulture.Text = city.Culture;
		cityInfluence.Text = city.Influence;
		cityRating.Text = city.Rating;
		cityImprovements.Text = city.Improvements;
		cityWonders.Text = city.Wonders;
		cityProgress.SetValueNoSignal(city.ProgressPercent);
		Visible = true;
	}

	public void SetButtonPressed(Action<int> onPressed) {
		cityButton.Pressed += () => onPressed(rowIndex);
	}

	public CulturalCityRow NewRow(int rowIndex) {
		CulturalCityRow newRow = (CulturalCityRow)Duplicate();
		newRow.rowIndex = rowIndex;
		return newRow;
	}

	int rowIndex = 0;
}
