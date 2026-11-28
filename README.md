# LIGHT STUDIO

Independent Windows application for DMX lighting control and music-synchronized shows.

## Project direction

- Windows 11 desktop application
- C# / .NET 8 / WPF
- Independent lighting engine with a fixture model and a single shared show timeline
- Audio playback and waveform editing
- DMX output abstraction, starting with an offline simulator
- Hardware integration is isolated behind drivers and will be validated when the Nicolaudie/Sunlite Suite 2 FC controller is available

## Current status

Initial project setup. Hardware protocol support for the Suite 2 FC has not yet been verified; the simulator will be developed first so work can continue without the controller.

## Build

Open `src/LightStudio.sln` in Visual Studio 2022 (or newer) with the .NET desktop development workload installed.
