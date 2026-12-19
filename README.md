# HeatPad RGB

**A heat RGB effect for Razer Chroma and the Razer Laptop Cooling Pad. See how hot your laptop runs, at a glance.**
A free Windows tray app that shows the CPU temperature and the GPU temperature on the LED strip of the
Razer Laptop Cooling Pad: green when cool, red when hot.

[![Latest release](https://img.shields.io/github/v/release/npstash/heatpad_rgb?label=download)](https://github.com/npstash/heatpad_rgb/releases/latest)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
![No admin rights](https://img.shields.io/badge/admin%20rights-not%20needed-44D62C)

![The strip changes from green to red under CPU load](docs/media/demo.gif)

[Full-quality video (MP4)](docs/media/demo.mp4)

## Features

- **Live CPU and GPU temperature on the pad.** The strip updates 4 times a second.
- **Easy to read.** When the laptop is cool, the strip is green. When it gets hot, the middle turns yellow,
  orange and red, and the red spreads to the edges.
- **Small and light.** It needs no administrator rights.
- **Tray icon.** Turn the strip on or off, start the app at logon, and see the status of all requirements.
- **Works with Razer Synapse.** When the app is off or closed, Synapse controls the lighting again.

## Download and install

1. Download `HeatPadRGB-<version>.msi` from the [latest release](https://github.com/npstash/heatpad_rgb/releases/latest).
2. Open the MSI and follow the steps. The installer needs no administrator rights.
3. On the first page, keep **Start HeatPad RGB at logon** selected. On the last page, keep **Start now** selected.

> [!CAUTION]
> The MSI and the app have no digital signature. When you open the downloaded MSI, Windows SmartScreen shows a warning:
> select **More info > Run anyway**. If you do not want to install an unsigned package, build the app yourself.

At each start, the app checks the requirements below. It waits up to 60 seconds for them, e.g. after the logon.
If a requirement is still missing, it shows the reason and closes.

To remove the app, use **Settings > Apps > Installed apps**, or **Uninstall...** in the tray menu.

## Requirements

- Windows 10 (version 1903 or later) or Windows 11, x64.
- A Razer Laptop Cooling Pad, and Razer Synapse 4 with Chroma. In Synapse, enable Chroma Connect for the app.
- The NVIDIA App. It gives the app the CPU temperature and the GPU temperature.

## Colors

The app compares each temperature with its own range. The temperature that is nearer to its hot limit sets the color.

| Sensor | Green at | Red at |
|---|---|---|
| CPU | 60 °C or less | 100 °C or more |
| GPU | 50 °C or less | 75 °C or more |

For the CPU, the strip shows these colors. The GPU shows the same colors in its range.

| CPU temperature | Strip |
|---|---|
| 60 °C or less | All green. |
| 60 °C to 80 °C | The middle goes from green to yellow to orange to red. The edges stay green. |
| 80 °C | The middle is red. The edges are green. |
| 80 °C to 100 °C | The red area spreads from the middle to the edges. |
| 100 °C or more | All red. |
| No temperature | All blue. |

When the temperature rises, the colors change at once. When it falls, the colors follow slowly:
from all red to all green, the strip needs approximately 7 seconds.

## Tray icon

Point at the icon to see the temperatures and the Chroma state. Right-click the icon for the menu:

![The tray menu](docs/media/tray-menu.png)

| Item | Action |
|---|---|
| On | On: the strip shows the temperature. Off: Synapse controls the lighting of the pad. The app starts with On. |
| Status | Shows if the app and each requirement work: Chroma, CPU and GPU temperature, .NET Framework. Also shows the version and a link to this page. |
| Start at logon... | Opens **Settings > Apps > Startup**. There, switch **HeatPad RGB** on or off. |
| Uninstall... | Opens **Settings > Apps > Installed apps**. There, remove **HeatPad RGB**. |
| Exit | Stops the app. Synapse controls the lighting again. |

![The Status window](docs/media/status.png)

The Start menu entry **HeatPad RGB** starts the app again after **Exit**, or when **Start at logon** is off.

To see the colors without heat, exit the app, then run `%LOCALAPPDATA%\Programs\HeatPadRGB\HeatPadRGB.exe --demo`.
The strip then goes from green to red and back in 20 seconds.

## Limitations

- When the NVIDIA GPU is in a power-saving state, it gives no temperature. The CPU then sets the color.
- If the NVIDIA App stops giving temperatures, the strip is blue and the Status window shows the error.
- The app sends the effect through the Chroma channel for mouse mats. A connected Razer mouse mat shows the same colors.

## Trademarks

RAZER is the trademark or registered trademark of Razer Inc. NVIDIA is a trademark of NVIDIA Corporation.
This app is not a product of Razer Inc. or NVIDIA Corporation, and they do not support it.
