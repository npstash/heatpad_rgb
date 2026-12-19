# Architecture decision log

- 20261218-01 Nestor c0094cb61a0f Show the laptop temperature on the LED strip of the Razer Laptop Cooling Pad through the Razer Chroma SDK
- 20261218-02 Nestor c0094cb61a0f Show an all-green strip at or below 70 °C and an all-red strip at or above 100 °C
- 20261218-03 Nestor c0094cb61a0f Between the limits, change the middle of the strip from green over yellow and orange to red, then spread the red to the edges
- 20261218-04 Nestor c0094cb61a0f Update the strip each 250 ms, or at the period of the temperature source if it is longer
- 20261218-05 Opus-5.5 c0094cb61a0f Calculate the heat of an LED as clamp(2t - d) and map it on the hue path green, yellow, orange, red
- 20261218-06 Opus-5.5 c0094cb61a0f Write the app in C# on .NET 10 as a Windows tray app, published as one self-contained exe
- 20261218-07 Opus-5.5 c0094cb61a0f Call the native Chroma SDK RzChromaSDK64.dll of Synapse through P/Invoke, not the REST API
- 20261218-08 Opus-5.5 c0094cb61a0f Read the temperature from the ACPI thermal zone performance counters of Windows by default, with the web server of LibreHardwareMonitor as the alternative source
- 20261218-09 Opus-5.5 c0094cb61a0f Send the strip to the Chroma SDK categories that the settings file selects, by default mousepad and chromaLink
- 20261218-10 Opus-5.5 c0094cb61a0f Show an all-blue strip when the temperature is not available
- 20261218-11 Nestor 23699db3d66e Show an all-green strip at or below 60 °C; the middle of the strip is red at 80 °C
- 20261218-12 Opus-5.5 a23f60bfd0d4 Send the strip to the Chroma SDK category mousepadV2 by default
- 20261218-13 Nestor 77378a20410c Name the default target coolingPad; it sends to the mousepad category with 20 LEDs
- 20261218-14 Nestor 651be2aa85b2 Run the app on .NET Framework 4.8, which Windows contains, instead of a self-contained .NET 10 exe
- 20261218-15 Opus-5.5 651be2aa85b2 Read the settings file with the JSON serializer of the framework, with no other dependency
- 20261218-16 Nestor 2820a66d64f4 Write the settings file as JSON without comments; the README describes each setting
- 20261218-17 Opus-5.5 89c866f6419f Send the cooling pad strip as the 15 LEDs of the mousepad category; Synapse ignores LEDs 15 to 19
