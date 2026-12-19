using System;
using System.Collections.Generic;
using System.Linq;
using C7GameData;

namespace C7Engine.GameAction;

public class ForeignPresenter(GameData gameData, IForeignView view) {

	public void SelectLeader(int selection) {
		List<Player> players = [ ..gameData.players.Where(p => !p.isBarbarians)];
		int count = players.Count;
		List<ForeignLeader> leaders = [];
		for (int index = 0; index < count; index++) {
			Player player = players[index];
			if (!IsKnown(players[0], player)) continue;
			float angle = 2f * MathF.PI * index / count;
			leaders.Add(new(
				player,
			 	.5f + .5f * MathF.Sin(angle), .5f - .5f * MathF.Cos(angle),
				$"{player.civilization.leader} of {player.civilization.name}",
			 	leaders.Count == selection));
		}
		view.Leaders = leaders;
	}

	static bool IsKnown(Player human, Player other) {
		return human == other ||
			human.playerRelationships.ContainsKey(other.id);
	}

	readonly GameData gameData = gameData;
	readonly IForeignView view = view;
}
