using System.Drawing;
using C7.UIElements.MiniMap;
using Xunit;

namespace UITests.UIElements;

public class MiniMapBoundsTest {

	[Fact]
	public void AreaInsideFrameIsRectangle() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(40, 50, 10, 5), true, false);
		Assert.Single(lines);
		AssertRectangle([[160, 100], [200, 110]], lines[0]);
	}

	[Fact]
	public void AreaBelowFrameIsTruncated() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(40, 50, 10, 20), true, false);
		Assert.Single(lines);
		AssertRectangle([[160, 100], [200, 120]], lines[0]);
	}

	[Fact]
	public void AreaBelowFrameWraps() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(40, 50, 10, 20), true, true);
		Assert.Equal(2, lines.Count);
		AssertRectangle([[160, 0], [200, 20]], lines[0]);
		AssertRectangle([[160, 100], [200, 120]], lines[1]);
	}

	[Fact]
	public void AreaAboveFrameIsTruncated() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(40, -10, 10, 20), true, false);
		Assert.Single(lines);
		AssertRectangle([[160, 0], [200, 20]], lines[0]);
	}

	[Fact]
	public void AreaLeftOfFrameWraps() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(-10, 20, 35, 20), true, false);
		Assert.Equal(2, lines.Count);
		AssertRectangle([[0, 40], [100, 80]], lines[0]);
		AssertRectangle([[200, 40], [240, 80]], lines[1]);
	}

	[Fact]
	public void AreaRightOfFrameWraps() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(50, 20, 35, 20), true, false);
		Assert.Equal(2, lines.Count);
		AssertRectangle([[0, 40], [100, 80]], lines[0]);
		AssertRectangle([[200, 40], [240, 80]], lines[1]);
	}

	[Fact]
	public void AreaLeftOfFrameIsTruncated() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(-10, 20, 35, 20), false, false);
		Assert.Single(lines);
		AssertRectangle([[0, 40], [100, 80]], lines[0]);
	}

	[Fact]
	public void AreaRightOfFrameIsTruncated() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(50, 20, 35, 20), false, false);
		Assert.Single(lines);
		AssertRectangle([[200, 40], [240, 80]], lines[0]);
	}

	[Fact]
	public void WrapBothAxesIsFourRectangles() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(50, 35, 30, 40), true, true);
		Assert.Equal(4, lines.Count);
		AssertRectangle([[0, 0], [80, 30]], lines[0]);
		AssertRectangle([[0, 70], [80, 120]], lines[1]);
		AssertRectangle([[200, 0], [240, 30]], lines[2]);
		AssertRectangle([[200, 70], [240, 120]], lines[3]);
	}

	[Fact]
	public void AreaBiggerThanMapIsFullRectangle() {
		var lines = MiniMapCalculator.GenerateBounds(new Size(240, 120), new Size(60, 60), new Rectangle(0, 0, 65, 70), true, false);
		Assert.Single(lines);
		AssertRectangle([[0, 0], [240, 120]], lines[0]);
	}

	static void AssertRectangle(int[][] expected, MiniMapBounds actual) {
		Assert.Equal(4, actual.Count);
		Assert.Equal(new Point(expected[0][0], expected[0][1]), actual[0]);
		Assert.Equal(new Point(expected[1][0], expected[0][1]), actual[1]);
		Assert.Equal(new Point(expected[1][0], expected[1][1]), actual[2]);
		Assert.Equal(new Point(expected[0][0], expected[1][1]), actual[3]);
	}
}
