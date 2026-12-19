using System.Collections.Generic;
using System.Linq;
using C7Engine;
using C7Engine.GameAction;
using C7GameData;
using EngineTests.Utils;
using Xunit;

namespace EngineTests.GameAction;

public class ForeignPresenterTest : IForeignView {

	public ForeignPresenterTest() {
		SaveGameFixture fixture = new();
		gameData = fixture.saveGame.ToGameData(fixture.behaviors);
		EngineStorage.InitializeGameDataForTests(gameData);
		presenter = new ForeignPresenter(gameData, this);
	}

	[Fact]
	public void NoRelationshipsShowsOnlyHuman() {
		presenter.SelectLeader(0);
		Assert.Single(Leaders);
		AssertHumanShown(true);
	}

	[Fact]
	public void RelatedLeadersAreShown() {
		MakeRelationships();

		presenter.SelectLeader(0);

		Assert.Equal(4, Leaders.Count);
		AssertHumanShown(true);
		AssertLeaderShown(1, 1f, .5f, "Cleopatra of Egypt", false);
		AssertLeaderShown(2, .5f, 1f, "William of Netherlands", false);
		AssertLeaderShown(3, 0f, .5f, "Brennus of Celts", false);
	}

	[Fact]
	public void SelectedLeaderIsIndicated() {
		MakeRelationships();

		presenter.SelectLeader(3);

		Assert.False(Leaders[0].Selected);
		Assert.False(Leaders[1].Selected);
		Assert.False(Leaders[2].Selected);
		Assert.True(Leaders[3].Selected);
	}

	void MakeRelationships() {
		List<Player> players = [ ..gameData.players.Where(p => !p.isBarbarians)];
		players[0].EnsureRelationshipExists(players[2]);
		players[0].EnsureRelationshipExists(players[4]);
		players[0].EnsureRelationshipExists(players[6]);
	}

	void AssertHumanShown(bool selected) {
		AssertLeaderShown(0, .5f, 0f, "Caesar of Rome", selected);
	}

	void AssertLeaderShown(int index, float xFactor, float yFactor, string name, bool selected) {
		Assert.Equal(xFactor, Leaders[index].XFactor, 2);
		Assert.Equal(yFactor, Leaders[index].YFactor, 2);
		Assert.Equal(name, Leaders[index].Name);
		Assert.Equal(selected, Leaders[index].Selected);
	}

	readonly ForeignPresenter presenter;
	readonly C7GameData.GameData gameData;

	public List<ForeignLeader> Leaders { get; set; }
}
