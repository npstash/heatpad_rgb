# Releases

## 0.1.0 — 2026-12-18 — c0094cb61a0f

### Functional changes
- The cooling pad strip shows the temperature: green at or below 70 °C, red at or above 100 °C, a gradient from the middle in between.
- The strip updates each 250 ms, or at the period of a slower temperature source.
- The temperature comes from the Windows thermal zones, or from LibreHardwareMonitor.
- The settings file `heatpad.json` selects the limits, the period, the temperature source and the Chroma device categories.
- The option `--identify` shows which Chroma device category reaches the cooling pad.
- The option `--demo` sweeps the temperature to show the gradient.

### UI changes
- A tray icon shows the temperature and the Chroma state, and has the command Exit.
