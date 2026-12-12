using System.Collections.Generic;
using Godot;
using C7GameData;
using Serilog;
using C7Engine;
using C7.UIElements.MiniMap;

[GlobalClass]
[Tool]
public partial class MiniMap : Control {
	private ILogger log = LogManager.ForContext<MiniMap>();

	private MapView mapView;

	private MiniMapFrame frame;
	private MiniMapControls controls;

	public MiniMap(MapView mapView) {
		this.mapView = mapView;
	}

	public override void _Ready() {
		frame = new MiniMapFrame(mapView);
		AddChild(frame);

		controls = new MiniMapControls();
		AddChild(controls);

		MouseFilter = MouseFilterEnum.Pass;
	}

	// TODO: Enable/disable via INI
	// TODO: Dynamic colours
	// TODO: Configurable colours
	// TODO: Resizing minimap
	// TODO: Configurable size via INI (absolute/relative)

	public override void _Process(double delta) {
		frame.SetViewportPosition();

		EngineStorage.ReadGameData((GameData gD) => {
			var map = gD.map;
			var mapImage = MiniMapImage.Draw(gD);

			// Draw the viewport bounds as a rectangle
			if (mapView != null) {
				var vr = mapView.getVisibleRegion();
				controls.DrawBounds(mapImage, map, vr);
			}

			// Render the image
			frame.RenderImage(mapImage);
		});
	}
}
