using C7GameData;
using Xunit;

namespace EngineTests.GameData {
	public class CodexLinkKeyTest {
		[Fact]
		public void Parse_ReturnsKeyForCodexLink() {
			Assert.Equal("PRTO_Swordsman", CodexLinkKey.Parse("key:PRTO_Swordsman"));
		}

		[Fact]
		public void Parse_IsCaseInsensitiveAndTrims() {
			Assert.Equal("TECH_Writing", CodexLinkKey.Parse("KEY:  TECH_Writing  "));
		}

		[Fact]
		public void Parse_RejectsMissingOrNonCodexValues() {
			Assert.Null(CodexLinkKey.Parse(null));
			Assert.Null(CodexLinkKey.Parse(""));
			Assert.Null(CodexLinkKey.Parse("   "));
			Assert.Null(CodexLinkKey.Parse("https://example.com"));
			Assert.Null(CodexLinkKey.Parse("key:"));
			Assert.Null(CodexLinkKey.Parse("key:   "));
		}

		[Fact]
		public void Normalize_TrimsKey() {
			Assert.Equal("MENU_Governments", CodexLinkKey.Normalize(" MENU_Governments "));
			Assert.Equal("TECH_Pottery", CodexLinkKey.Normalize("TECH_Pottery"));
			Assert.Null(CodexLinkKey.Normalize("   "));
		}

		[Theory]
		[InlineData("MENU_Civilizations", "Civilizations")]
		[InlineData("MENU_Technologies", "Technologies")]
		[InlineData("MENU_GreatWonders", "GreatWonders")]
		[InlineData("MENU_Great_Wonders", "GreatWonders")]
		[InlineData("MENU_SmallWonders", "SmallWonders")]
		[InlineData("MENU_City_Improvements", "CityImprovements")]
		[InlineData("MENU_Governments", "Governments")]
		[InlineData("MENU_Units", "Units")]
		[InlineData("MENU_TerrainImprovements", "TerrainImprovements")]
		[InlineData("MENU_Terrain", "Terrain")]
		[InlineData("MENU_Resources", "Resources")]
		[InlineData("MENU_Game_Concepts", "GameConcepts")]
		public void ParseMenuSectionName_ReturnsSectionName(string key, string expected) {
			Assert.Equal(expected, CodexLinkKey.ParseMenuSectionName(key));
		}

		[Fact]
		public void ParseMenuSectionName_RejectsNonMenuKeys() {
			Assert.Null(CodexLinkKey.ParseMenuSectionName("TECH_Pottery"));
			Assert.Null(CodexLinkKey.ParseMenuSectionName("MENU_"));
			Assert.Null(CodexLinkKey.ParseMenuSectionName(null));
		}
	}
}
