using C7Engine;
using C7GameData;
using Godot;

namespace C7.UIElements.MiniMap;

public partial class MiniMapFrame : TextureRect {
	private TextureRect mapFrameRect;

	private MapView mapView;
	private TextureRect mapTextureRect;
	private ImageTexture mapTexture;

	private Vector2I miniMapFrameSize = new (280, 130);
	public Vector2I miniMapSize = new (229, 105);
	private Vector2I frameOffset = new (7, -12 + -10); // overall control has 10px boundary, adjust for VP
	private Vector2I mapOffset = new (25, -13); // offset inside the frame
	private Vector2I clickOffset = new (15, 0); // offset delta?

	private bool isDragging;

	public MiniMapFrame(MapView mapView) {
		this.mapView = mapView;

		// TODO: Draw frame on top of the map texture (figure out stencil alpha)

		// Draw frame
		ImageTexture boxLeft = TextureLoader.Load("lower_left_infobox.box");
		mapFrameRect = new TextureRect();
		mapFrameRect.Texture = boxLeft;
		AddChild(mapFrameRect);

		// Draw the map inside the frame
		mapTextureRect = new TextureRect();
		mapTextureRect.SetSize(miniMapSize);
		AddChild(mapTextureRect);
		AddLines();
	}

	/// We draw 1-4 rectangles, depending on view position, each made up of four points.
	public const int NumRectangles = 4;
	private const int NumEdgesPerRectangle = 4;

	/// Here we set things up so all 16 segments are prepared, but invisible.
	private void AddLines() {
		for (int i = 0; i < NumRectangles; i++) {
			Line2D rectangle = AddRectangle();
			mapTextureRect.AddChild(rectangle);
		}
	}

	private static Line2D AddRectangle() {
		Line2D line = new() {
			Closed = true,
			Width = 1,
			DefaultColor = Colors.White,
			Visible = false,
			ZIndex = 100,
		};
		for (int j = 0; j < NumEdgesPerRectangle; j++) {
			line.AddPoint(new Vector2(0, 0));
		}
		return line;
	}

	public Line2D GetLine(int i) {
		return mapTextureRect.GetChild<Line2D>(i);
	}

	public override void _Ready() {
		MouseFilter = MouseFilterEnum.Pass;
	}

	public void SetViewportPosition() {
		// Position frame and map relative to viewport
		var vp = GetViewportRect().Size;
		mapFrameRect.SetPosition(frameOffset + new Vector2(0, vp.Y - miniMapFrameSize.Y));
		mapTextureRect.SetPosition(frameOffset + new Vector2(0, vp.Y - miniMapSize.Y) + mapOffset);
	}

	public void RenderImage(Image mapImage) {
		mapTexture = ImageTexture.CreateFromImage(mapImage);
		mapTexture.SetSizeOverride(miniMapSize);

		mapTextureRect.Texture = mapTexture;
	}

	public override void _GuiInput(InputEvent @event) {
		if (@event is InputEventMouseButton eventMouseButton) {
			Control uiHover = GetViewport().GuiGetHoveredControl();
			isDragging = eventMouseButton.IsPressed();
			if (eventMouseButton.IsPressed() && uiHover is TextureRect) {
				switch (eventMouseButton.ButtonIndex) {
					case MouseButton.Left:
						HandleLeftMouseButton(eventMouseButton);
						break;
				}
			}
		} else if (@event is InputEventMouseMotion eventMouseMotion) {
			Control uiHover = GetViewport().GuiGetHoveredControl();
			if (isDragging && uiHover is TextureRect) {
				HandleMouseMotionInput(eventMouseMotion);
			}
		}
	}

	private void HandleMouseMotionInput(InputEventMouseMotion eventMouseMotion) {
		CenterToMousePosition(eventMouseMotion.Position);
	}

	private void HandleLeftMouseButton(InputEventMouseButton eventMouseButton) {
		CenterToMousePosition(eventMouseButton.Position);
	}

	private void CenterToMousePosition(Vector2 mousePosition) {
		var mapPos = mousePosition - mapFrameRect.GlobalPosition - clickOffset;
		var relativeMapPos = mapPos / mapTextureRect.Size;
		CenterToPosition(mapPos, relativeMapPos);
	}

	private void CenterToPosition(Vector2 mapPos, Vector2 relativeMapPos) {
		EngineStorage.ReadGameData((GameData gameData) => {
			if (mapView == null)
				return;

			var mapSize = new Vector2(gameData.map.numTilesWide, gameData.map.numTilesTall);
			var mapLocation = relativeMapPos * mapSize;
			var (x, y) = mapView.tileCoordsForMapLocation(mapLocation);
			var tile = gameData.map.tileAt(x, y);
			mapView.centerCameraOnTile(tile);
		});
	}
}
