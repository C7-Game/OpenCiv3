using System.Collections.Generic;
using System.Linq;
using C7Engine;
using C7GameData;
using C7GameData.Advisors;
using EngineTests.Utils;
using Xunit;

namespace EngineTests.GameData.Advisors;

public class ForeignDataTest {

	public ForeignDataTest() {
		SaveGameFixture fixture = new();
		gameData = fixture.saveGame.ToGameData(fixture.behaviors);
		EngineStorage.InitializeGameDataForTests(gameData);
		data = new ForeignData(gameData);
	}

	[Fact]
	public void NoRelationshipsShowsOnlyHuman() {
		leaders = data.Leaders();
		Assert.Single(leaders);
		AssertHumanShown();
	}

	[Fact]
	public void RelatedLeadersAreShown() {
		MakeRelationships();

		leaders = data.Leaders();

		Assert.Equal(4, leaders.Count);
		AssertHumanShown();
		AssertLeaderShown(1, 1f, .5f, "Cleopatra of Egypt");
		AssertLeaderShown(2, .5f, 1f, "William of Netherlands");
		AssertLeaderShown(3, 0f, .5f, "Brennus of Celts");
	}

	void MakeRelationships() {
		List<Player> players = [ ..gameData.players.Where(p => !p.isBarbarians)];
		players[0].EnsureRelationshipExists(players[2]);
		players[0].EnsureRelationshipExists(players[4]);
		players[0].EnsureRelationshipExists(players[6]);
	}

	void AssertHumanShown() {
		AssertLeaderShown(0, .5f, 0f, "Caesar of Rome");
	}

	void AssertLeaderShown(int index, float xFactor, float yFactor, string name) {
		Assert.Equal(xFactor, leaders[index].XFactor, 2);
		Assert.Equal(yFactor, leaders[index].YFactor, 2);
		Assert.Equal(name, leaders[index].Name);
	}

	readonly ForeignData data;
	readonly C7GameData.GameData gameData;

	List<ForeignData.Leader> leaders;
}
