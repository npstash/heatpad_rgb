using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class HeatGradientTests
{
    private const double Cool = 70;
    private const double Hot = 100;

    private static Rgb[] Render(double celsius, int ledCount) =>
        HeatGradient.Render(celsius: celsius, ledCount: ledCount, coolCelsius: Cool, hotCelsius: Hot);

    [Theory]
    [InlineData(20.0)]
    [InlineData(69.9)]
    [InlineData(70.0)]
    public void Strip_is_all_green_at_or_below_the_cool_limit(double celsius)
    {
        Assert.All(Render(celsius: celsius, ledCount: 15), color => Assert.Equal(Rgb.Green, color));
    }

    [Theory]
    [InlineData(100.0)]
    [InlineData(105.0)]
    [InlineData(140.0)]
    public void Strip_is_all_red_at_or_above_the_hot_limit(double celsius)
    {
        Assert.All(Render(celsius: celsius, ledCount: 15), color => Assert.Equal(Rgb.Red, color));
    }

    [Fact]
    public void Middle_is_red_and_edges_are_green_at_the_center_of_the_range()
    {
        Rgb[] strip = Render(celsius: 85, ledCount: 7);

        Assert.Equal(Rgb.Green, strip[0]);
        Assert.Equal(Rgb.Red, strip[3]);
        Assert.Equal(Rgb.Green, strip[6]);
        // Between edge and middle: first yellow-like (red rises), then amber (green falls).
        Assert.Equal(255, strip[1].G);
        Assert.True(strip[1].R > 0);
        Assert.Equal(255, strip[2].R);
        Assert.True(strip[2].G is > 0 and < 255);
    }

    [Fact]
    public void Middle_turns_yellow_before_the_edges_change()
    {
        Rgb[] strip = Render(celsius: 77.5, ledCount: 15);

        Assert.Equal(new Rgb(R: 255, G: 255, B: 0), strip[7]);
        Assert.Equal(Rgb.Green, strip[0]);
        Assert.Equal(Rgb.Green, strip[14]);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(15)]
    [InlineData(20)]
    public void Strip_is_symmetric(int ledCount)
    {
        for (double celsius = 60; celsius <= 110; celsius += 0.5)
        {
            Rgb[] strip = Render(celsius: celsius, ledCount: ledCount);
            for (int i = 0; i < ledCount; i++)
            {
                Assert.Equal(strip[i], strip[ledCount - 1 - i]);
            }
        }
    }

    [Fact]
    public void Heat_of_each_led_does_not_decrease_when_the_temperature_increases()
    {
        for (int i = 0; i < 15; i++)
        {
            double distance = HeatGradient.DistanceFromMiddle(index: i, ledCount: 15);
            double previous = -1;
            for (double celsius = 60; celsius <= 110; celsius += 0.1)
            {
                double load = HeatGradient.Load(celsius: celsius, coolCelsius: Cool, hotCelsius: Hot);
                double heat = HeatGradient.LedHeat(load: load, distanceFromMiddle: distance);
                Assert.True(heat >= previous);
                previous = heat;
            }
        }
    }

    [Fact]
    public void Small_temperature_step_gives_a_small_color_step()
    {
        Rgb[] previous = Render(celsius: 69, ledCount: 15);
        for (double celsius = 69.05; celsius <= 101; celsius += 0.05)
        {
            Rgb[] strip = Render(celsius: celsius, ledCount: 15);
            for (int i = 0; i < strip.Length; i++)
            {
                Assert.True(Math.Abs(strip[i].R - previous[i].R) <= 2);
                Assert.True(Math.Abs(strip[i].G - previous[i].G) <= 2);
            }
            previous = strip;
        }
    }

    [Theory]
    [InlineData(0.0, 0, 255)]
    [InlineData(0.5, 255, 255)]
    [InlineData(0.75, 255, 128)]
    [InlineData(1.0, 255, 0)]
    public void Color_follows_green_yellow_orange_red(double heat, int red, int green)
    {
        Assert.Equal(new Rgb(R: (byte)red, G: (byte)green, B: 0), HeatGradient.ColorOf(heat));
    }

    [Fact]
    public void Single_led_shows_the_middle_color()
    {
        Assert.Equal(Rgb.Red, Render(celsius: 85, ledCount: 1)[0]);
    }

    [Fact]
    public void Missing_temperature_gives_green()
    {
        Assert.All(Render(celsius: double.NaN, ledCount: 5), color => Assert.Equal(Rgb.Green, color));
    }

    [Fact]
    public void Color_ref_has_the_layout_0x00BBGGRR()
    {
        Assert.Equal(0x00332211u, new Rgb(R: 0x11, G: 0x22, B: 0x33).ToColorRef());
    }
}
