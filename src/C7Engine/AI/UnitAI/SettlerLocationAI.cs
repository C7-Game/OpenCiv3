using System;
using C7GameData;
using System.Collections.Generic;
using System.Linq;

namespace C7Engine {
	public class SettlerLocationAI {
		private static readonly Serilog.ILogger Log = Serilog.Log.ForContext<SettlerLocationAI>();

		//Figures out where to plant Settlers.
		public static Tile FindSettlerLocation(Tile start, Player player, HashSet<Tile> excludedTiles = null) {
			Dictionary<Tile, float> scores = GetScoredSettlerCandidates(start, player, excludedTiles);
			if (scores.Count == 0 || scores.Values.Max() <= 0) {
				return Tile.NONE;   //nowhere to settle
			}

			Tile result = scores.MaxBy(t => t.Value).Key;
			return result;
		}

		public static Dictionary<Tile, float> GetScoredSettlerCandidates(Tile start, Player player, HashSet<Tile> excludedTiles = null) {
			List<MapUnit> playerUnits = player.units;
			// TODO: handle settling other continents
			IEnumerable<Tile> candidates = player.tileKnowledge.knownTiles.Where(t => !IsInvalidCityLocation(t) && t.continent == start.continent);
			Dictionary<Tile, float> scores = AssignTileScores(start, player, candidates, playerUnits.FindAll(u => u.unitType.name == "Settler"), excludedTiles);
			return scores;
		}

		private static Dictionary<Tile, float> AssignTileScores(Tile startTile, Player player, IEnumerable<Tile> candidates, List<MapUnit> playerSettlers, HashSet<Tile> excludedTiles = null) {
			Dictionary<Tile, float> scores = new();
			var memo = new Dictionary<Tile, float>();

			// Only tiles the settler failed to reach (issue #213) are excluded.
			candidates = candidates.Where(t => !SettlerAlreadyMovingTowardsTile(t, playerSettlers) && t.IsAllowCities() && (excludedTiles == null || !excludedTiles.Contains(t)));

			foreach (Tile t in candidates) {
				float score = GetTileYieldScore(t, player, memo);

				// Consider all tiles within the BFC for total score.
				// Score contribution decreases linearly with distance, by 1/R with each step:
				// e.g., with four ranks of workable tiles, R=4:
				//	  city | 100% | 75% | 50% | 25% | 0% | 0% | ..
				var maxRank = player.rules.MaxRankOfWorkableTiles;
				foreach (Tile workable in t.GetTilesWithinRankDistance(maxRank)) {
					if (workable == Tile.NONE)
						continue;
					var rank = t.RankDistanceTo(workable);
					if (rank <= 0)
						continue;
					var adjustment = Math.Max(0, (maxRank - rank + 1f) / maxRank);
					score += GetTileYieldScore(workable, player, memo) * adjustment;
				}

				//Prefer hills for defense, and coast for boats and such.
				if (t.baseTerrainType.Key == "hills") {
					score += player.civilization.Adjustments.HillsBonus;
				}
				if (t.NeighborsWater()) {
					score += player.civilization.Adjustments.WaterBonus;
				}

				// Let defensibility play a role
				score += (float)t.baseTerrainType.defenseBonus.amount * 20.0f;

				//Lower scores if they are far away
				float preDistanceScore = score;
				int distance = startTile.DistanceTo(t);
				if (distance > player.civilization.Adjustments.DistancePenaltyRadius) {
					score += player.civilization.Adjustments.DistancePenalty * distance;
				}

				//Distance can never lower score beyond 1; the AI will always try to settle those worthless tundras.
				//(This could actually be modified in the future, but for now is also a safety rail)
				if (preDistanceScore > 0 && score <= 0) {
					score = 1;
				}
				if (score > 0)
					scores[t] = score;
			}
			return scores;
		}

		private static float GetTileYieldScore(Tile t, Player owner, Dictionary<Tile, float> memo) {
			if (memo.TryGetValue(t, out var value))
				return value;

			float score = owner.civilization.Adjustments.FoodYieldBonus * t.FoodYield(owner).yield;
			score += owner.civilization.Adjustments.ProductionYieldBonus * t.ProductionYield(owner).yield;
			score += owner.civilization.Adjustments.CommerceYieldBonus * t.CommerceYield(owner).yield;
			if (owner.KnowsAboutResource(t.Resource)) {
				if (t.Resource.Category == ResourceCategory.STRATEGIC) {
					score += owner.civilization.Adjustments.StrategicResourceBonus;
				} else if (t.Resource.Category == ResourceCategory.LUXURY) {
					score += owner.civilization.Adjustments.LuxuryResourceBonus;
				}
			}

			memo[t] = score;
			return score;
		}

		private static bool IsInvalidCityLocation(Tile tile) {
			if (tile == Tile.NONE || tile.HasCity())
				return true;
			foreach (Tile neighbor in tile.neighbors.Values) {
				if (neighbor.HasCity()) {
					return true;
				}
				foreach (Tile neighborOfNeighbor in neighbor.neighbors.Values) {
					if (neighborOfNeighbor.HasCity()) {
						return true;
					}
				}
			}

			return false;
		}

		/// <summary>
		/// Returns true if one of the settlers in the list (which should be the list of the current AI's settlers) is
		/// already heading to a tile near the requested tile.
		/// Does not return true if only another AI's settlers are headed there, as the AI shouldn't know the other
		/// AI's plans.
		/// </summary>
		/// <param name="tile">The tile under consideration for a future city.</param>
		/// <param name="playerSettlers">The settlers owned by the AI considering building a city.</param>
		/// <returns></returns>
		private static bool SettlerAlreadyMovingTowardsTile(Tile tile, List<MapUnit> playerSettlers) {
			foreach (MapUnit otherSettler in playerSettlers) {
				if (otherSettler.currentAI is SettlerAI otherSettlerAI) {
					Tile otherDestination = otherSettlerAI.data.destination;
					if (otherDestination == tile) {
						return true;
					}
					foreach (Tile innerRingTile in otherDestination.neighbors.Values) {
						if (innerRingTile == Tile.NONE || innerRingTile.baseTerrainType.isWater()) {
							continue;
						}
						if (innerRingTile == tile) {
							return true;
						}
						foreach (Tile outerRingTile in innerRingTile.neighbors.Values) {
							if (outerRingTile == tile && outerRingTile != Tile.NONE && !outerRingTile.baseTerrainType.isWater()) {
								return true;
							}
						}
					}
				}
			}
			return false;
		}
	}
}
