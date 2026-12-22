using System;
using System.Collections.Generic;
using System.Linq;

namespace C7GameData.Advisors;

public class ForeignData(GameData gameData) {

	public record Leader(Player Player, float XFactor, float YFactor, string Name);

	public List<ForeignData.Leader> Leaders() {
		List<Player> players = [ ..gameData.players.Where(p => !p.isBarbarians)];
		int count = players.Count;
		List<ForeignData.Leader> leaders = [];
		for (int index = 0; index < count; index++) {
			Player player = players[index];
			if (!IsKnown(players[0], player)) continue;
			float angle = 2f * MathF.PI * index / count;
			leaders.Add(new(
				player,
			 	.5f + .5f * MathF.Sin(angle), .5f - .5f * MathF.Cos(angle),
				$"{player.civilization.leader} of {player.civilization.name}"));
		}
		return leaders;
	}

	static bool IsKnown(Player human, Player other) {
		return human == other ||
			human.playerRelationships.ContainsKey(other.id);
	}

	readonly GameData gameData = gameData;
}
