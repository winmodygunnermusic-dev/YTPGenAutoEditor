# YTPGen Auto Editor

YTPGen Auto Editor is a Sony Vegas Pro 10-14 C# script that imports folders of media and builds a chaotic YouTube Poop style edit automatically. It creates tracks, cuts random segments, shuffles timing, splices dialogue-like audio fragments, inserts images, adds background music, and applies random stutters, reverse patterns, playback-rate changes, safe volume spikes, video FX, pan/zoom attempts, and frame-repeat glitches.

## Project Files

- `YTPGen.cs` - Vegas script entry point.
- `UI.cs` - Windows Forms settings dialog.
- `MediaManager.cs` - Folder scanning and media import.
- `TimelineBuilder.cs` - Main automatic edit generation.
- `AudioProcessor.cs` - Sentence-mixing slices and background music.
- `EffectsEngine.cs` - Random YTP effects and compatibility-safe FX helpers.
- `YTPGen.csproj` - Visual Studio project file.

## Supported Versions

Targeted for Sony Vegas Pro 10, 11, 12, 13, and 14 using the legacy `Sony.Vegas` scripting API. The project targets .NET Framework 4.0, which is appropriate for Vegas Pro 10-14-era scripting hosts.

## Compile

1. Open `YTPGen.csproj` in Visual Studio.
2. Add or fix the reference to `Sony.Vegas.dll` for your Vegas installation. Common locations include:
   - `C:\Program Files\Sony\Vegas Pro 10.0\Script Menu\Sony.Vegas.dll`
   - `C:\Program Files\Sony\Vegas Pro 11.0\Script Menu\Sony.Vegas.dll`
   - `C:\Program Files\Sony\Vegas Pro 12.0\Script Menu\Sony.Vegas.dll`
   - `C:\Program Files\Sony\Vegas Pro 13.0\Script Menu\Sony.Vegas.dll`
   - `C:\Program Files\Sony\Vegas Pro 14.0\Script Menu\Sony.Vegas.dll`
3. Build in `Release`.

## Install

This is a multi-file C# project, so install the compiled assembly for release use:

1. Build the project.
2. Copy `bin\Release\YTPGen.dll` into the Vegas `Script Menu` folder.
3. Run it from `Tools > Scripting`.

Single-file source scripts can be run directly by Vegas, but this project is intentionally split into modules for maintainability. Use the Visual Studio build output for the script menu.

## Use

1. Open a Vegas project.
2. Run `YTPGen Auto Editor`.
3. Add one or more media folders.
4. Set chaos level, maximum clip length, timeline duration, intensity, and effect toggles.
5. Click `Generate`.

The script skips unsupported or broken media files instead of stopping the whole generation. It creates four new tracks named for YTPGen output.

## Safety And Performance Notes

- Safe volume spikes are clamped and background music gain is reduced automatically. Still review levels before rendering, especially with headphones.
- Heavy chaos levels can create many tiny events and FX. Save your project before running and test with short durations first.
- Vegas FX names differ between installations and plugin packs. Missing effects are ignored gracefully.
- Pan/zoom keyframes use reflection because the motion API changed across older Vegas versions. If a host version does not expose compatible keyframe members, the script simply skips that part.
- For best stability, use intraframe-friendly media or generate proxies before running high-chaos edits.
