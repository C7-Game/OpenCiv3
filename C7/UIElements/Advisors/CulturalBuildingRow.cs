using C7GameData.Advisors;
using Godot;

public partial class CulturalBuildingRow : HBoxContainer {
	[Export] TextureRect buildingIcon;
	[Export] Label buildingName;
	[Export] Label buildingDate;
	[Export] Label buildingCulture;

	public void Show(CulturalData.BuildingRow building) {
		buildingIcon.Texture = TextureLoader.Load("building_icons.small", building.Building, useCache: true);

		// (I couldn't figure out how to access the colors defined in the scene file, so they are duplicated here)
		LabelSettings settings = new() { FontSize = 11, FontColor = building.IsWonder ? Colors.Firebrick : Colors.Olive};

		buildingName.Text = building.Name;
		buildingName.LabelSettings = settings;
		buildingDate.Text = $"Built in {building.Date}";
		buildingCulture.Text = building.Culture;
		buildingCulture.LabelSettings = settings;
		Visible = true;
	}

	public CulturalBuildingRow NewRow() {
		return (CulturalBuildingRow)Duplicate();
	}
}
