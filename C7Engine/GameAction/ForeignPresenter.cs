using System;
using System.Collections.Generic;
using System.Linq;
using C7GameData;

namespace C7Engine.GameAction;

public class ForeignPresenter(GameData gameData, IForeignView view) {
	public void Show() {
		List<Player> players = [ ..gameData.players.Where(p => !p.isBarbarians)];
		int count = players.Count;
		view.Leaders = [.. players.Select((player, index) => {
			float angle = 2f * MathF.PI * index / count;
			ForeignLeader leader = new(
				player, .5f + .5f * MathF.Sin(angle), .5f - .5f * MathF.Cos(angle),
				$"{player.civilization.leader} of {player.civilization.name}");
			return leader;
		})];
	}

	readonly GameData gameData = gameData;
	readonly IForeignView view = view;
}
