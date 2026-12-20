using System.Collections.Generic;
using C7GameData;
using Godot;

namespace C7.Map;

public class CityLayer : LooseLayer {
	private Dictionary<City, CityScene> citySceneLookup = new();

	public CityLayer() {
	}

	public void SetMapVisible(bool show) {
		visible = show;
		if (show) {
			return;
		}
		foreach (CityScene cityScene in citySceneLookup.Values) {
			cityScene.Hide();
		}
	}

	public void UpdateAfterCityDestruction(City city) {
		if (citySceneLookup.Remove(city, out CityScene cityScene)) {
			cityScene.QueueFree();
		}
	}

	public override void drawObject(LooseView looseView, GameData gameData, Tile tile, Vector2 tileCenter) {
		if (tile.cityAtTile is null) {
			return;
		}

		if (looseView.IsTileCoveredByTileInfo(tile)) {
			if (citySceneLookup.TryGetValue(tile.cityAtTile, out CityScene coveredScene)) {
				coveredScene.Hide();
			}
			return;
		}

		City city = tile.cityAtTile;
		Vector2I tileCenter2I = new((int)tileCenter.X, (int)tileCenter.Y);

		if (!citySceneLookup.TryGetValue(city, out CityScene scene)) {
			scene = new CityScene(city);
			scene.SetTileCenter(tileCenter2I);
			looseView.AddChild(scene);
			citySceneLookup[city] = scene;
		} else {
			scene.Show();
			scene.SetTileCenter(tileCenter2I);
			scene._Draw();

			if (looseView.HasCityLabelToHideFromTileInfo(tile))
				scene.HideLabel();
			else
				scene.ShowLabel();
		}
	}
}
