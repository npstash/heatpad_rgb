using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class StripFrameTests
{
    private static readonly uint Green = Rgb.Green.ToColorRef();
    private static readonly uint Red = Rgb.Red.ToColorRef();

    [Theory]
    [InlineData(ChromaDevice.CoolingPad, 15)]
    [InlineData(ChromaDevice.Mousepad, 15)]
    [InlineData(ChromaDevice.MousepadV2, 20)]
    [InlineData(ChromaDevice.ChromaLink, 5)]
    [InlineData(ChromaDevice.Keyboard, 6 * 22)]
    public void Frame_has_one_color_for_each_led_of_the_device(ChromaDevice device, int expected)
    {
        uint[] frame = StripFrame.Render(
            celsius: 85, target: new TargetSettings { Device = device }, coolCelsius: 70, hotCelsius: 100);

        Assert.Equal(expected, frame.Length);
    }

    [Fact]
    public void Leds_outside_the_strip_are_black()
    {
        var target = new TargetSettings { Device = ChromaDevice.ChromaLink, FirstLed = 1, LedCount = 3 };

        uint[] frame = StripFrame.Render(celsius: 85, target: target, coolCelsius: 70, hotCelsius: 100);

        Assert.Equal([0u, Green, Red, Green, 0u], frame);
    }

    [Fact]
    public void Unknown_temperature_gives_a_blue_strip()
    {
        var target = new TargetSettings { Device = ChromaDevice.ChromaLink, FirstLed = 1, LedCount = 3 };
        uint blue = Rgb.Blue.ToColorRef();

        Assert.Equal([0u, blue, blue, blue, 0u], StripFrame.Unknown(target));
    }

    [Fact]
    public void Each_keyboard_row_repeats_the_strip()
    {
        uint[] frame = StripFrame.Render(
            celsius: 85, target: new TargetSettings { Device = ChromaDevice.Keyboard }, coolCelsius: 70, hotCelsius: 100);

        uint[] firstRow = frame[..22];
        Assert.Equal(Green, firstRow[0]);
        Assert.Equal(Green, firstRow[21]);
        for (int row = 1; row < 6; row++)
        {
            Assert.Equal(firstRow, frame[(row * 22)..((row + 1) * 22)]);
        }
    }

    [Fact]
    public void Solid_frame_fills_only_the_strip()
    {
        var target = new TargetSettings { Device = ChromaDevice.Mousepad, FirstLed = 14 };
        uint white = new Rgb(R: 255, G: 255, B: 255).ToColorRef();

        uint[] frame = StripFrame.Solid(target: target, color: new Rgb(R: 255, G: 255, B: 255));

        Assert.Equal(white, frame[14]);
        Assert.All(frame[..14], color => Assert.Equal(0u, color));
    }

    [Fact]
    public void Overlay_merges_two_parts_of_one_device()
    {
        var left = new TargetSettings { Device = ChromaDevice.ChromaLink, FirstLed = 0, LedCount = 2 };
        var right = new TargetSettings { Device = ChromaDevice.ChromaLink, FirstLed = 3, LedCount = 2 };
        uint[] frame = StripFrame.Render(celsius: 100, target: left, coolCelsius: 70, hotCelsius: 100);

        StripFrame.Overlay(
            destination: frame, source: StripFrame.Render(celsius: 100, target: right, coolCelsius: 70, hotCelsius: 100));

        Assert.Equal([Red, Red, 0u, Red, Red], frame);
    }

    [Fact]
    public void Effective_period_is_the_slower_of_the_two()
    {
        Assert.Equal(
            TimeSpan.FromMilliseconds(250),
            RefreshPeriod.Effective(preferred: TimeSpan.FromMilliseconds(250), sourcePeriod: TimeSpan.Zero));
        Assert.Equal(
            TimeSpan.FromSeconds(1),
            RefreshPeriod.Effective(preferred: TimeSpan.FromMilliseconds(250), sourcePeriod: TimeSpan.FromSeconds(1)));
    }
}
