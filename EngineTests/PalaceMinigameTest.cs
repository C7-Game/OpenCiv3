using System;
using System.Collections.Generic;
using System.IO;
using C7Engine.PalaceMinigame;
using Xunit;

namespace EngineTests;

public class PalaceMinigameTest {
	[Fact]
	public void MissingConfigFileReturnsEmptyConfig() {
		string missingPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "PalaceView.txt");

		Dictionary<string, Culture> config = new ConfigParser().Parse(missingPath);

		Assert.NotNull(config);
		Assert.Empty(config);
	}

	[Fact]
	public void EmptyConfigPathReturnsEmptyConfig() {
		Dictionary<string, Culture> config = new ConfigParser().Parse("");

		Assert.NotNull(config);
		Assert.Empty(config);
	}

	[Fact]
	public void ExistingConfigFileStillParses() {
		string path = Path.GetTempFileName();
		File.WriteAllText(path, """
		#PVFNAME_TEST
		palace.png
		building1.png
		building2.png
		#PV_SPRITE_XLOCS
		10
		20
		#PV_SPRITE_YLOCS
		30
		40
		#PVICONS_TEST
		normal.png
		hover.png
		pressed.png
		""");

		Dictionary<string, Culture> config;
		try {
			config = new ConfigParser().Parse(path);
		} finally {
			File.Delete(path);
		}

		Assert.True(config.TryGetValue("test", out Culture culture));
		Assert.Equal(2, culture.Buildings.Count);
		Assert.Equal(Path.Combine("Art", "PalaceView", "building1.png"), culture.Buildings[0].TexturePath);
		Assert.Equal(Path.Combine("Art", "PalaceView", "building2.png"), culture.Buildings[1].TexturePath);
		Assert.Equal(10, culture.Buildings[0].X);
		Assert.Equal(30, culture.Buildings[0].Y);
		Assert.Equal(20, culture.Buildings[1].X);
		Assert.Equal(40, culture.Buildings[1].Y);
		Assert.Equal(Path.Combine("Art", "PalaceView", "normal.png"), culture.ButtonTextures.Normal);
		Assert.Equal(Path.Combine("Art", "PalaceView", "hover.png"), culture.ButtonTextures.Hover);
		Assert.Equal(Path.Combine("Art", "PalaceView", "pressed.png"), culture.ButtonTextures.Pressed);
	}
}
