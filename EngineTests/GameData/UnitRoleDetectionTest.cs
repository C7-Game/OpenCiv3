using System.Collections.Generic;
using C7GameData;
using Xunit;

namespace EngineTests.GameData;

/// <summary>
/// Tests that unit role detection is based on what a unit can do rather than
/// on its name, so that modded units are handled like the vanilla ones.
/// </summary>
public class UnitRoleDetectionTest {
	private static UnitPrototype MakeUnit(string name, params UnitAction[] actions) {
		return new UnitPrototype {
			name = name,
			actions = new HashSet<UnitAction>(actions),
		};
	}

	[Fact]
	public void SettlerIsDetectedByTheBuildCityAction() {
		UnitPrototype settler = MakeUnit("Settler", UnitAction.BuildCity, UnitAction.Hold);
		Assert.True(settler.isSettler);
		Assert.False(settler.isWorker);
	}

	[Fact]
	public void AModdedUnitWithBuildCityIsTreatedAsASettler() {
		// A unit added by a mod does not have to be named "Settler" to be
		// treated as one by the AI.
		UnitPrototype moddedSettler = MakeUnit("Colonist", UnitAction.BuildCity, UnitAction.Hold);
		Assert.True(moddedSettler.isSettler);
	}

	[Fact]
	public void AUnitWithoutAutomateIsNotAWorker() {
		// The Crusader can build a Fortress, which is a terraform, but it is
		// not a worker: it lacks the Automate action.
		UnitPrototype crusader = MakeUnit("Medieval Infantry", UnitAction.Fortify);
		Assert.False(crusader.isWorker);
		Assert.False(crusader.isSettler);
	}

	[Fact]
	public void AnOrdinaryCombatUnitIsNeitherSettlerNorWorker() {
		UnitPrototype swordsman = MakeUnit("Swordsman", UnitAction.Fortify, UnitAction.Hold);
		Assert.False(swordsman.isSettler);
		Assert.False(swordsman.isWorker);
	}
}
