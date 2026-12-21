using System;
using System.IO;
using System.Linq;
using EngineTests.Utils;
using QueryCiv3;
using Xunit;

namespace EngineTests.GameData;

/// <summary>
/// Tests that BIQ files whose TILE records use the longer Conquests form parse
/// correctly.
///
/// A TILE record on disk is a 4-byte Length field followed by Length bytes of
/// payload. The vanilla and PTW form has a 45-byte payload (49 bytes total,
/// which happens to match sizeof(TILE)), while the Conquests form has a
/// 49-byte payload (53 bytes total). A parser that assumes a fixed stride
/// loses sync partway through the section and then fails to find the next
/// section header.
/// </summary>
public class BiqVariableLengthTileTest {
	// Scenarios whose TILE section uses the longer 49-byte Conquests payload.
	private static readonly string[] LongerTileScenarios = {
		"7 Sengoku - Sword of the Shogun.biq",
		"9 WWII in the Pacific.biq",
		"Intro3 New Alliances.biq",
	};

	// Scenarios whose TILE section uses the shorter 45-byte payload.
	private static readonly string[] ShorterTileScenarios = {
		"4 Middle Ages.biq",
	};

	[SkippableFact]
	public void ConquestsTileRecordsParse() {
		Skip.If(Civ3TestData.ShouldSkipCiv3DependentTests(), "No Civ3 install found.");

		string conquests = Path.Combine(Civ3Location.GetCiv3Path(), "Conquests", "Conquests");
		foreach (string scenario in LongerTileScenarios.Concat(ShorterTileScenarios)) {
			string path = Path.Combine(conquests, scenario);
			Skip.If(!File.Exists(path), $"{scenario} not present in this Civ3 installation.");

			BiqData biq = BiqData.LoadFile(path);

			Assert.NotNull(biq.Tile);
			Assert.NotEmpty(biq.Tile);

			// Every record's own Length field must be readable, which only
			// holds if the parser stayed in sync across the whole section.
			Assert.All(biq.Tile, tile => Assert.InRange(tile.Length, 1, 49));

			// Sections that come after TILE must still be found, which means
			// the parser consumed exactly the right number of bytes.
			Assert.NotNull(biq.Wmap);
			Assert.NotEmpty(biq.Wmap);
		}
	}

	[SkippableFact]
	public void TileRecordCountMatchesMapSize() {
		Skip.If(Civ3TestData.ShouldSkipCiv3DependentTests(), "No Civ3 install found.");

		string conquests = Path.Combine(Civ3Location.GetCiv3Path(), "Conquests", "Conquests");
		string path = Path.Combine(conquests, "7 Sengoku - Sword of the Shogun.biq");
		Skip.If(!File.Exists(path), "Sengoku scenario not present in this Civ3 installation.");

		BiqData biq = BiqData.LoadFile(path);

		Assert.NotNull(biq.Wmap);
		Assert.Single(biq.Wmap);

		// Civ3 stores tiles in a staggered layout, so the map holds twice as
		// many tiles as width * height.
		int expectedTiles = biq.Wmap[0].Width * biq.Wmap[0].Height / 2;
		Assert.Equal(expectedTiles, biq.Tile.Length);
	}
}
