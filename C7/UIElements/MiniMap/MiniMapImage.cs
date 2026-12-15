using System.Collections.Generic;
using C7GameData;
using Godot;

namespace C7.UIElements.MiniMap;

public class MiniMapImage {

	public static Image Draw(GameData gameData) {
		var map = gameData.map;

		var mapImage = Image.CreateEmpty(map.numTilesWide, map.numTilesTall / 2, true, Image.Format.Rgba8);

		List<MiniMapLayer> layers = [
			new BaseLandMiniLayer(),
			new TerrainMiniLayer(),
			new PlayerColorMiniLayer(),
			new CityMiniLayer(),
			new WaterMiniLayer(),
			new FogOfWarMiniLayer()
		];

		// Configure layers
		foreach (var layer in layers)
			layer.Configure(gameData);

		// Draw tiles as pixels, layer at a time
		foreach (var t in map.tiles) {
			var (x, y) = ComputeIsoCoordinates(t);
			foreach (var layer in layers)
				layer.DrawTile(mapImage, t, x, y);
		}
		return mapImage;
	}

	static (int x, int y) ComputeIsoCoordinates(Tile tile) {
		// Isometric tile dimensions - wider than tall for rhombus shape
		var x = tile.XCoordinate;
		var y = tile.YCoordinate / 2;
		return (x, y);
	}
}
