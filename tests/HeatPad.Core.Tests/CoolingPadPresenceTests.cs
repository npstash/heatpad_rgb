using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class CoolingPadPresenceTests
{
    [Fact]
    public void Finds_the_cooling_pad_in_a_composite_device_instance_id()
    {
        string[] ids = [@"USB\VID_1532&PID_02B8\5&3122D2B5&0&10", @"USB\VID_1532&PID_0F43&MI_01\7&21503CA1&0&0001"];

        Assert.True(CoolingPadPresence.IsConnected(ids));
    }

    [Fact]
    public void Ignores_the_case_of_the_instance_id()
    {
        Assert.True(CoolingPadPresence.IsConnected([@"usb\vid_1532&pid_0f43\1234"]));
    }

    [Fact]
    public void Other_razer_devices_are_no_cooling_pad()
    {
        string[] ids = [@"USB\VID_1532&PID_02B8\5&3122D2B5&0&10", @"USB\VID_1532&PID_00A8&MI_02\6&23666BD2&1&0002"];

        Assert.False(CoolingPadPresence.IsConnected(ids));
        Assert.False(CoolingPadPresence.IsConnected([]));
    }
}
