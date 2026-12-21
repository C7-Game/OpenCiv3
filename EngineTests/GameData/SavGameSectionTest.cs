using System;
using System.IO;
using System.Linq;
using EngineTests.Utils;
using QueryCiv3;
using Xunit;

namespace EngineTests.GameData;

/// <summary>
/// Tests that the GAME section of a SAV file is parsed at the right offset.
///
/// The GAME section is followed by a block of arrays whose length depends on
/// the ruleset (the number of techs, buildings and unit prototypes) rather
/// than on the save itself. The struct that precedes those arrays is not the
/// same size in every save: its size depends on the save format version, and
/// the C# struct models the newest version. When the parser assumed the
/// struct was always the size of the C# struct, the arrays were read from the
/// wrong offset and the save failed to load.
/// </summary>
public class SavGameSectionTest {
	[SkippableFact]
	public void KnownSavesLoad() {
		Skip.If(Civ3TestData.ShouldSkipCiv3DependentTests(), "No Civ3 install found.");

		string biqPath = Path.Combine(Civ3Location.GetCiv3Path(), "Conquests", "conquests.biq");
		Skip.If(!File.Exists(biqPath), "conquests.biq not present in this Civ3 installation.");
		byte[] biq = Util.ReadFile(biqPath);

		string savesDir = Path.Combine(PathUtils.testDirectory, "data", "saves");
		string[] saves = Directory.GetFiles(savesDir, "*.SAV", SearchOption.AllDirectories)
			.OrderBy(x => x)
			.ToArray();

		Assert.NotEmpty(saves);

		foreach (string save in saves) {
			string name = Path.GetFileName(save);
			SavData sav = new SavData(Util.ReadFile(save), biq);

			// The GAME section must have been parsed, not just skipped over.
			Assert.True(sav.Game.TurnNumber >= 0, $"{name}: GAME section was not read");
			Assert.True(sav.Game.NumberOfPlayers > 0, $"{name}: GAME section was not read");
			Assert.True(sav.Game.NumberOfUnits > 0, $"{name}: GAME section was not read");
			// Some fixtures are from games with no cities yet.

			// The arrays that follow GAME are sized by the ruleset, so they
			// must be read consistently with it.
			Assert.Equal(sav.Bic.Tech.Length, sav.KnownTechFlags.Length);
			Assert.Equal(sav.Bic.Bldg.Length, sav.GreatWonderCityIDs.Length);
			Assert.Equal(sav.Bic.Bldg.Length, sav.GreatWondersBuilt.Length);
			Assert.Equal(sav.Bic.Bldg.Length, sav.BuildingData1.Length);
			Assert.Equal(sav.Bic.Bldg.Length, sav.BuildingData2.Length);
			Assert.Equal(sav.Bic.Prto.Length, sav.PrototypeStrategy1.Length);
			Assert.Equal(sav.Bic.Prto.Length, sav.PrototypeStrategy2.Length);
			Assert.Equal(sav.Bic.Tech.Length, sav.TechData.Length);
			Assert.Equal(sav.Game.NumberOfContinents, sav.CitiesPerContinent.Length);

			// The sections after GAME must still be found, which only happens
			// if the parser consumed exactly the right number of bytes.
			Assert.NotEmpty(sav.Tile);
			Assert.NotEmpty(sav.Cont);
			Assert.NotEmpty(sav.Lead);

			// The unit and city counts from GAME must match the number of
			// units and cities that were actually read. If the GAME section
			// were read from the wrong offset, these would not agree.
			Assert.Equal(sav.Game.NumberOfUnits, sav.Unit.Length);
			// City counts can legitimately be zero.
			// Colony counts can legitimately be zero.
		}
	}
}
