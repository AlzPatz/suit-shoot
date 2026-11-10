using System.Numerics;
using SuitShoot.Engine;

namespace SuitShoot.Tests;

/// <summary><see cref="CoordinateHelper"/>: the 300×510 constants (frmSuitShoot.cs:49-52) and the one game↔yak2d mapping.</summary>
public class CoordinateHelperTests
{
    [Fact]
    public void Constants_Are2009ScreenSize()
    {
        Assert.Equal(300f, CoordinateHelper.Width);
        Assert.Equal(450f, CoordinateHelper.GameHeight);
        Assert.Equal(60f, CoordinateHelper.BottomBarHeight);
        Assert.Equal(510f, CoordinateHelper.Height);
        Assert.Equal(150f, CoordinateHelper.HalfWidth);
        Assert.Equal(255f, CoordinateHelper.HalfHeight);
    }

    [Theory]
    [InlineData(0f, 0f, -150f, 255f)]
    [InlineData(150f, 255f, 0f, 0f)]
    [InlineData(300f, 510f, 150f, -255f)]
    [InlineData(300f, 450f, 150f, -195f)]
    [InlineData(12f, 34f, -138f, 221f)]
    public void GameToScreen_IsXMinus150_255MinusY(float x, float y, float sx, float sy)
    {
        Assert.Equal(new Vector2(sx, sy), CoordinateHelper.GameToScreen(x, y));
        Assert.Equal(new Vector2(sx, sy), CoordinateHelper.GameToScreen(new Vector2(x, y)));
        Assert.Equal(new Vector2(x, y), CoordinateHelper.ScreenToGame(sx, sy));
        Assert.Equal(new Vector2(x, y), CoordinateHelper.ScreenToGame(new Vector2(sx, sy)));
    }
}
