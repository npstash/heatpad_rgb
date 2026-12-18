# razer_chroma_heat_pad

A Windows tray app that shows the laptop temperature on the LED strip of the Razer Laptop Cooling Pad.
The app uses the native Razer Chroma SDK (`RzChromaSDK64.dll`) that Razer Synapse installs.
It runs on .NET Framework 4.8, a part of Windows, and has no other dependencies.

## Colors

| Temperature | Strip |
|---|---|
| 60 °C or less | All green. |
| 60 °C to 80 °C | The middle LED goes from green to yellow to orange to red. The edges stay green. |
| 80 °C | The middle is red. The edges are green. Between them: yellow, amber. |
| 80 °C to 100 °C | The red area spreads from the middle to the edges. |
| 100 °C or more | All red. |
| Unknown | All blue. |

The change is continuous. The heat of an LED is `clamp(2t - d)`:

- `t` is the temperature in the range: 0 at the cool limit, 1 at the hot limit.
- `d` is the distance of the LED from the middle: 0 in the middle, 1 at the two edges.
- Heat 0 is green, 0.5 is yellow, 0.75 is orange, 1 is red.

The update period is 250 ms. If the temperature source updates more slowly, the app uses the period of the source.

## Requirements

- Windows 10 or later, x64.
- Razer Synapse with the Chroma SDK. In Synapse, enable Chroma Connect for the app.
- .NET Framework 4.8. Windows 10 (version 1903 and later) and Windows 11 contain it.

## Build

A push to `main` with a new version in `Directory.Build.props` makes a GitHub release with the two files.

`run.sh` installs the .NET SDK into `.local_assets/dotnet/`. Run it on Linux, WSL or Git Bash.

```bash
./run.sh build   # publishes .local_assets/publish/RazerChromaHeatPad.exe and heatpad.json
./run.sh test    # runs the tests
```

## Install

1. Download `RazerChromaHeatPad.exe` and `heatpad.json` from the latest release on the
   [Releases page](https://github.com/npstash/razer_chroma_heat_pad/releases).
   Or build them with `./run.sh build`.
2. Put the two files into one folder, e.g. `%LOCALAPPDATA%\RazerChromaHeatPad`.
3. Start `RazerChromaHeatPad.exe`. An icon appears in the notification area.
   Windows can show a SmartScreen warning, because the exe has no signature. Select **More info > Run anyway**.
4. Point at the icon to see the temperature and the Chroma state. Right-click the icon and select **Exit** to stop.
5. To start the app at logon, put a shortcut to the exe into the folder `shell:startup`.

Restart the app after a change of `heatpad.json`.

## Find the device category of the cooling pad

The Chroma SDK has no device category for a cooling pad. Synapse sends the effects of one of the old categories to it.
With Synapse 4, the Razer Laptop Cooling Pad shows the category `mousepad`. Synapse spreads LEDs 0 to 14 over the strip,
from right to left. It ignores LEDs 15 to 19 of `mousepadV2`. Thus `heatpad.json` sends the strip to `coolingPad`:
the category `mousepad` with 15 LEDs. Do the steps below if the pad stays dark.

1. Start `RazerChromaHeatPad.exe --identify`.
2. The app lights one category at a time, for 3 seconds each:

   | Color | Category |
   |---|---|
   | Red | `mousepad` |
   | Blue | `mousepadV2` |
   | White | `chromaLink` |
   | Magenta | `keyboard` |

3. Write down the colors that the cooling pad shows.
4. In `heatpad.json`, keep only these categories in `targets`. Prefer the category with the most LEDs on the pad.

`keyboard` also changes the laptop keyboard. `mousepad` also changes a Razer mouse mat.

To see the gradient without heat, start `RazerChromaHeatPad.exe --demo`. The temperature then goes from 50 °C to 110 °C and back in 20 seconds.

## Settings

The file `heatpad.json` next to the exe holds the settings, in JSON without comments.
If the file does not exist, the app uses the defaults. A setting that the file does not contain gets its default.

| Setting | Default | Description |
|---|---|---|
| `coolCelsius` | 60 | The strip is all green at or below this temperature. |
| `hotCelsius` | 100 | The strip is all red at or above this temperature. |
| `refreshMilliseconds` | 250 | The preferred update period. A slower temperature source makes the period longer. |
| `source.kind` | `thermalZone` | The temperature source: `thermalZone` or `libreHardwareMonitor`. See below. |
| `source.thermalZone` | `null` | A part of a thermal zone name. `null` uses the hottest zone. |
| `source.libreHardwareMonitorUrl` | `http://localhost:8085/data.json` | The data address of LibreHardwareMonitor. |
| `source.libreHardwareMonitorSensorId` | `null` | The SensorId of the sensor. `null` uses `CPU Package`. |
| `source.libreHardwareMonitorPeriodMilliseconds` | 1000 | The update period of LibreHardwareMonitor. |
| `targets` | one `coolingPad` target | The device categories that show the strip. |
| `targets[].device` | `coolingPad` | `coolingPad` (15 LEDs), `mousepad` (15), `mousepadV2` (20), `chromaLink` (5) or `keyboard` (22 columns). `coolingPad` sends to the mousepad category, see above. |
| `targets[].firstLed` | 0 | The first LED of the strip in the category. |
| `targets[].ledCount` | `null` | The number of LEDs of the strip. `null` uses all LEDs from `firstLed` to the end. |

## Temperature sources

### thermalZone

The ACPI thermal zones of Windows, through the performance counter
`\Thermal Zone Information(*)\High Precision Temperature`. It needs no administrator rights and no other program.
The app uses the hottest zone. Set `source.thermalZone` to a part of a zone name to use one zone.

To see the zones, run this command in PowerShell. The values are in tenths of a kelvin.

```powershell
(Get-Counter '\Thermal Zone Information(*)\High Precision Temperature').CounterSamples | Select InstanceName, CookedValue
```

The firmware of the laptop sets the zones. A zone can show a different value than the CPU package.

### libreHardwareMonitor

The web server of [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor).
It gives the CPU package temperature.

1. Start LibreHardwareMonitor as administrator.
2. Select **Options > Remote Web Server > Run**.
3. Set `source.kind` to `libreHardwareMonitor`.

The app uses the sensor `CPU Package`. Set `source.libreHardwareMonitorSensorId` to use a different sensor,
e.g. `/gpu-nvidia/0/temperature/0`. The SensorId values are in `http://localhost:8085/data.json`.
The app reads the source each `libreHardwareMonitorPeriodMilliseconds` (1000 ms), the default update period of LibreHardwareMonitor.

## Structure

| Folder | Content |
|---|---|
| `src/HeatPad.Core/` | Gradient, settings. netstandard2.0, for the tests on Linux. The exe compiles these sources in. |
| `src/HeatPad/` | Windows app: Chroma SDK, temperature sources, tray icon. |
| `tests/HeatPad.Core.Tests/` | Tests of `HeatPad.Core`. |
