using System.Collections.Generic;
using C7.Textures;
using C7Engine;
using C7Engine.GameAction;
using C7GameData;
using Godot;
using Vector2 = Godot.Vector2;

[GlobalClass]
[Tool]
public partial class ForeignAdvisor : Control, IForeignView {

	[Export] TextureRect background;
	[Export] TextureButton navBarButton;
	[Export] VBoxContainer leader;

	private TextureRect treaties = new();
	private TextureButton treatiesButton = new();
	private TextureRect trades = new();
	private TextureButton tradesButton = new();
	private TextureRect details = new();
	private TextureButton detailsButton = new();

	private TextureButton _close;
	private TextureRect _advisorHead;
	private TextureButton _dialogBox;
	private Label _dialogBoxLabel;

	List<VBoxContainer> heads;
	ForeignPresenter presenter;

	public ForeignAdvisor() {
		MouseFilter = MouseFilterEnum.Stop;
	}

	public override void _Ready() {
		this.CreateUI();
	}

	private void CreateUI() {
		_advisorHead = AdvisorUtils.CreateAdvisorHead(background, AdvisorHead.Advisor.Foreign);
		_close = AdvisorUtils.CreateExitButton(background);
		_close.Pressed += () => { this.GetParent<Advisors>().Hide(); };
		(_dialogBox, _dialogBoxLabel) = AdvisorUtils.CreateAdvisorDialogBox(background);

		// Tabs
		Vector2 tabsPosition = new(740, 300);
		CreateTabs(tabsPosition);
		CreateTabHeaders(tabsPosition);

		AdvisorUtils.CreateAdvisorTitle(background, background.Texture.GetWidth(), "FOREIGN ADVISOR");
		heads = [leader];
		SetButtonPressed(0);
	}

	private void CreateTabs(Vector2 tabsPosition) {
		treaties.Texture = TextureLoader.Load("advisors.foreign.navigation.treaties");
		treaties.SetPosition(tabsPosition);
		background.AddChild(treaties);

		trades.Texture = TextureLoader.Load("advisors.foreign.navigation.trades");
		trades.SetPosition(tabsPosition);
		background.AddChild(trades);

		details.Texture = TextureLoader.Load("advisors.foreign.navigation.details");
		details.SetPosition(tabsPosition);
		background.AddChild(details);

		treaties.Show();
		trades.Hide();
		details.Hide();
	}

	private void CreateTabHeaders(Vector2 tabsPosition) {
		Vector2 buttonSize = new(74, 18);
		Vector2 xShift = new(buttonSize.X + 3, 0);

		treatiesButton.SetSize(buttonSize);
		treatiesButton.Pressed += () => { treaties.Show(); trades.Hide(); details.Hide(); };
		treatiesButton.SetPosition(tabsPosition);
		background.AddChild(treatiesButton);

		tradesButton.SetSize(buttonSize);
		tradesButton.Pressed += () => { treaties.Hide(); trades.Show(); details.Hide(); };
		tradesButton.SetPosition(tabsPosition + xShift);
		background.AddChild(tradesButton);

		detailsButton.SetSize(buttonSize);
		detailsButton.Pressed += () => { treaties.Hide(); trades.Hide(); details.Show(); };
		detailsButton.SetPosition(tabsPosition + xShift + xShift);
		background.AddChild(detailsButton);
	}

	public void ShowAdvisor() {
		Show();

		// indicate that the foreign button on the nav bar is already selected
		navBarButton.TextureNormal = navBarButton.TexturePressed;
		navBarButton.Disabled = true;

		EngineStorage.ReadGameData(gameData => {
			Player player = gameData.GetFirstHumanPlayer();

			// TODO: Choose advisor head
			_advisorHead.Texture = AdvisorHead.GetPopupImage(AdvisorHead.Advisor.Foreign, AdvisorHead.Mood.Happy, player.EraIndex());

			presenter ??= new ForeignPresenter(gameData, this);
			presenter.SelectLeader(0);
		});
	}

	List<ForeignLeader> IForeignView.Leaders {
		set {
			int index = 0;
			foreach (ForeignLeader leader in value) {
				if (heads.Count <= index) {
					// if needed, add a new leader head
					heads.Add((VBoxContainer)heads[0].Duplicate());
					background.AddChild(heads[index]);
					SetButtonPressed(index);
				}
				ShowLeader(heads[index], leader);
				index++;
			}

			// hide any extras
			while (index < heads.Count) heads[index++].Visible = false;
		}
	}

	static void ShowLeader(VBoxContainer leaderBox, ForeignLeader leader) {
		// position the box based on the calculated factors
		leaderBox.OffsetLeft = 95f + 500f * leader.XFactor;
		leaderBox.OffsetTop = 85f + 450f * leader.YFactor;

		Color civColor =  TextureLoader.LoadColor(leader.Player.GetPlayerColor());

		Image head = TextureLoader.Load("leader_heads", leader.Player).GetImage();

		// TODO: Something odd with the images in the PTW folder, with names starting with "x_"
		// Transparency isn't working correctly. So this is a temporary fix, to use a
		// different image as a mask.
		Image mask = leader.Player.civilization.leaderArtFile.Contains("x_")
					? TextureLoader.Load("advisors.foreign.leadermask").GetImage()
					: head;

		// create button images
		Image normal = Image.CreateEmpty(126, 126, false, head.GetFormat());
		if (leader.Selected) {
			// There may be a better way to do this.  We want the civ color as a background.
			// So we load an image with a default color and then change each pixel.
			normal = TextureLoader.Load("advisors.foreign.leaderbackground").GetImage();
			Color defaultColor = normal.GetPixel(53, 53);
			for (int x = 0; x < normal.GetWidth(); x++) {
				for (int y = 0; y < normal.GetHeight(); y++) {
					if (normal.GetPixel(x, y) == defaultColor) normal.SetPixel(x, y, civColor);
				}
			}
		}
		normal.BlitRectMask(head, mask, new Rect2I(new Vector2I(0, 0), new Vector2I(114, 114)), new Vector2I(6, 6));
		Image hover = TextureLoader.Load("advisors.foreign.leaderhighlight").GetImage();
		hover.BlitRectMask(head, mask, new Rect2I(new Vector2I(0, 0), new Vector2I(114, 114)), new Vector2I(6, 6));

		leaderBox.GetChild<TextureButton>(0).TextureNormal = ImageTexture.CreateFromImage(normal);
		leaderBox.GetChild<TextureButton>(0).TextureHover = ImageTexture.CreateFromImage(hover);
		leaderBox.GetChild<TextureButton>(0).Disabled = leader.Selected;

		leaderBox.GetChild<Label>(1).Text = leader.Name;
		leaderBox.GetChild<Label>(1).AddThemeColorOverride("font_color", civColor.Darkened(.4f));

		leaderBox.Visible = true;
	}

	void SetButtonPressed(int index) {
		heads[index].GetChild<TextureButton>(0).Pressed += () => presenter.SelectLeader(index);
	}
}
