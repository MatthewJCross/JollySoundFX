# JollySoundFX — Advanced Synthesis

.NET 10 Windows x64 WPF sound effects studio using NAudio 3.3.0.

## Window frame

Uses the standard Jolly frameless WPF window with the original AppCreator icon, multi-colour title, resize and caption controls, File/Edit/View/Help menus, status bar and version, dark theme (including dropdowns and scrollbars), About dialog, application log and persisted window placement. Existing sound-editor toolbar commands remain available.

## Features

- Square, sine, saw, triangle and noise oscillators with frequency slides, ADSR, vibrato, volume, distortion, echo and bit depth controls.
- Waveform selection, zoom and pan, trim, fades, normalisation, undo and redo, and spectrum preview.
- Import audio, mix multiple layers with gain, offset, mute and solo, and apply layer or master effects with amount automation.
- Export 16-bit mono WAV at 44.1 kHz, 8-bit mono WAV at 22.05 kHz, or a Jolly2DEngine asset pack.
- Save reusable synthesiser presets (`.jfxpreset`) and editable projects with embedded audio layers (`.jfx`).

## Advanced synthesis

Open **Advanced Synthesis** immediately below the oscillator selector. These settings are inspired by JollySfxr and operate within the existing JollySoundFX synthesiser, not as a separate synthesis engine.

| Setting | Behaviour |
|---|---|
| Slide curvature | Negative delays the slide, positive speeds up its start; zero is linear. |
| Minimum frequency | Pitch floor in Hz; zero disables it. |
| Pitch change / position | A one-off pitch jump in semitones at a fraction of the pitch cycle, from 0 to 1. |
| Pitch repeats | Repeats the pitch slide, jump and duty sweep in Hz; zero disables it. This does not retrigger the volume envelope. |
| Sustain punch | Emphasises the start of the sustain/decay portion. |
| Square duty / duty sweep | Pulse width and its change over the pitch cycle; only affects the square waveform. |
| Phaser offset / sweep | Short variable delay in milliseconds for comb-filter/phaser-like sounds. Zero offset and sweep bypass it. |
| Low-pass cutoff / sweep / resonance | Cutoff in Hz, total sweep in octaves and resonant emphasis at cutoff. Zero cutoff bypasses the filter. |
| High-pass cutoff / sweep | Cutoff in Hz and total sweep in octaves. Zero cutoff bypasses the filter. |

The original controls and eight original presets are retained. The reset button restores only advanced settings. Newly added settings have neutral defaults, including when reading older project and preset files. Four example presets demonstrate the additions: Retro Coin, Retro Laser, Retro Alarm and Retro Impact.

Select a preset or **Use Synth**, adjust the settings, then press **Play**. Editing synth parameters regenerates the selected layer. Use **Add Synth** to add another generated sound using the current definition. Advanced controls are disabled while processing an imported sample; the effects rack remains available for samples. Existing projects store rendered audio per layer and a single current synthesis definition, not a separate editable definition per layer. SFXR .sfs files are not supported.

## Jolly2DEngine integration

Copy the exported WAV to your game's sound assets folder, register it using the existing JollyAudioManager API, then call PlaySound with your registered sound name. The engine pack also contains an editable project and 8-bit WAV. No Jolly2DEngine modifications are required.

## Build and validate

Open `JollySoundFX.slnx` with Visual Studio and the .NET 10 Windows desktop SDK, restore NuGet, and build for x64.

Run the package-free synthesis regression tests from the solution root:

```powershell
dotnet run --project Tests/JollySoundFX.SynthTests.csproj
```

Tests compare original presets sample-for-sample with the legacy synthesiser, check the audible effect of individual controls, validate finite output, and exercise JSON preset round trips. The supplied tests require .NET 10. Windows build, playback and UI verification remain necessary.

## Known limitations

- 8-bit export uses linear interpolation resampling, not a high-quality anti-aliasing resampler.
- Presets store synthesis parameters only; use a project for audio layers and effects.
- Advanced controls use JollySoundFX units and are not numerically compatible with JollySfxr's normalised parameters.
