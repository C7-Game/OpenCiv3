using System.Collections.Generic;
using C7Engine;
using C7Engine.GameAction;
using EngineTests.Utils;
using Xunit;

namespace EngineTests.GameAction;

public class ForeignPresenterTest: IForeignView {

	public ForeignPresenterTest() {
		SaveGameFixture fixture = new();
		gameData = fixture.saveGame.ToGameData(fixture.behaviors);
		EngineStorage.InitializeGameDataForTests(gameData);
		presenter = new ForeignPresenter(gameData, this);
	}

	[Fact]
	public void LeaderHeadsAreArranged() {
		presenter.Show();
		Assert.Equal(8, Leaders.Count);
		Assert.Equal(.5f, Leaders[0].XFactor, 2);
		Assert.Equal(0f, Leaders[0].YFactor, 2);
		Assert.Equal(1f, Leaders[2].XFactor, 2);
		Assert.Equal(.5f, Leaders[2].YFactor, 2);
		Assert.Equal(.5f, Leaders[4].XFactor, 2);
		Assert.Equal(1f, Leaders[4].YFactor, 2);
		Assert.Equal(0f, Leaders[6].XFactor, 2);
		Assert.Equal(.5f, Leaders[6].YFactor, 2);
		Assert.Equal("Caesar of Rome", Leaders[0].Name);
		Assert.Equal("Bismarck of Germany", Leaders[7].Name);
	}

	readonly ForeignPresenter presenter;
	readonly C7GameData.GameData gameData;

	public List<ForeignLeader> Leaders { get; set; }
}
