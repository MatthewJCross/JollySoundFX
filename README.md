# JollySoundFX

JollySoundFX is a standalone Windows sound design studio for creating, editing, synthesising and mixing sound effects for games, retro projects and interactive applications.

It combines procedural sound synthesis with sample editing, multi-layer mixing and configurable audio effects, allowing original sound assets to be created without requiring an external audio editor.

**JollySoundFX has now also been ported into Jolly2DEngine**, bringing its sound-effects functionality into the wider Jolly development ecosystem. The standalone application remains available as a dedicated sound design tool.

## Features

### Sound synthesis

- Square, sine, sawtooth, triangle and noise oscillators.
- Start and end frequencies, pitch slides and adjustable duration.
- Attack, decay, sustain and release (ADSR) envelope controls.
- Vibrato, volume, distortion, echo and bit-depth adjustment.
- Advanced pitch curvature, minimum frequency, pitch jumps and pitch repeats.
- Sustain punch, pulse-width control and duty sweep.
- Phaser offset and sweep, resonant low-pass and high-pass filtering.
- Preset library, randomisation and reusable custom presets.

### Audio editing

- Import WAV, MP3, AIFF and WMA audio.
- Interactive waveform display with selection, zoom and pan.
- Spectrum and energy preview.
- Playback of complete sounds or selected regions.
- Trim, delete, fade in, fade out and normalisation.
- Undo and redo for waveform edits.

### Multi-layer sound design

- Combine synthesised sounds and imported audio samples.
- Independent layer gain and start-time offset.
- Mute and solo individual layers.
- Preview the combined sound mix.
- Apply effects to individual layers or the master mix.

### Effects rack

| Effect | Purpose |
| --- | --- |
| Low-pass | Reduce high-frequency content |
| High-pass | Reduce low-frequency content |
| EQ | Adjust tonal balance |
| Reverb | Simulate acoustic reflections |
| Chorus | Add depth and modulation |
| Flanger | Create sweeping comb-filter effects |
| Compressor | Control dynamic range |
| Delay | Add repeating echoes |
| Bitcrusher | Produce lo-fi and retro digital sounds |

Effects can be enabled, disabled and reordered, with adjustable intensity and wet/dry mix. Automation keyframes allow effect amounts to change over the duration of a sound.

## Preset library

The built-in presets provide starting points for common game sounds:

| General sound effects | Retro sound effects |
| --- | --- |
| Laser | Retro Coin |
| Explosion | Retro Laser |
| Jump | Retro Alarm |
| Pickup | Retro Impact |
| Hit | |
| Power Up | |
| Engine | |
| Coin | |

Presets can be customised, randomised and saved for reuse in other projects.

## Getting started

1. Launch JollySoundFX and select a preset or choose **Use Synth**.
2. Adjust the oscillator, frequency, duration and envelope settings.
3. Expand **Advanced Synthesis** for additional pitch, pulse-width and filter controls.
4. Press **Play** to preview the sound.
5. Add synthesised or imported sample layers using **Add Synth** or **Add Sample**.
6. Configure the layer or master effects rack and preview the mix.
7. Save the editable project or export the finished sound.

For waveform editing, select a region of the waveform and apply the required editing operation. Use **Mix Preview** to audition the combined layers.

## File formats and export

| Format | Description |
| --- | --- |
| `.jfx` | Editable project containing audio layers, synthesis settings and effects |
| `.jfxpreset` | Reusable synthesis parameter preset |
| `.wav` | 16-bit PCM mono audio at 44.1 kHz |
| `_8bit.wav` | 8-bit unsigned PCM mono audio at 22.05 kHz |
| Engine Pack | Folder containing both WAV formats, an editable project and integration instructions |

The 8-bit export is particularly useful for retro-style games and low-fidelity audio assets.

## Jolly2DEngine integration

JollySoundFX functionality has also been ported into **Jolly2DEngine**, making sound-effects capabilities available within the engine ecosystem alongside its rendering and audio facilities.

The standalone studio can still be used to design and prepare sound assets independently of a game project.

To use exported sounds in a Jolly2DEngine game:

1. Select **Engine Pack** or export a standard WAV file.
2. Copy the exported audio into the game's `Assets/Sounds` directory.
3. Register the sound using the existing `JollyAudioManager` sound registration API.
4. Trigger playback using `PlaySound` with the registered sound name.

Keep the `.jfx` project alongside the source assets if the sound may need further editing. For engine-native functionality, refer to the Jolly2DEngine documentation and corresponding sound-effects implementation.

## Application interface

JollySoundFX uses the standard Jolly application style, including a dark WPF interface, frameless resizable window, multicolour heading, application menus, status bar, About dialog, application logging and persisted window placement.

## Technology

- C# and .NET 10
- Windows Presentation Foundation (WPF)
- Windows x64
- NAudio 3.3.0
- Custom procedural synthesis and digital signal processing
- JSON-based project and preset storage

## Building from source

Requirements: Windows, Visual Studio with .NET desktop development support, and the .NET 10 SDK.

Open `JollySoundFX.slnx`, restore NuGet packages and build for x64. Alternatively, from the solution directory:

```powershell
dotnet restore JollySoundFX.slnx
dotnet build JollySoundFX.slnx -c Release -p:PlatformTarget=x64
```

## Project structure

```text
JollySoundFX.slnx
JollySoundFX/
    Audio/       # Synthesis, playback, export and effects processing
    Models/      # Sound definitions, layers, projects and waveform editing
    Presets/     # Built-in sound presets
    Services/    # Logging, settings and application services
    Themes/      # WPF styling
    Resources/   # Application resources
    MainWindow.xaml
    JollySoundFX.csproj
```

## Current limitations

- Projects retain rendered audio for each layer and a single current synthesis definition, rather than separate editable synthesis definitions for every layer.
- Presets contain synthesis parameters only; use projects to retain layers and effects.
- Advanced synthesis parameters are not numerically compatible with SFXR, and `.sfs` files are not supported.
- 8-bit export uses linear interpolation resampling.

## About

JollySoundFX is part of the Jolly software collection, providing reusable tools and technology for game development, audio design and interactive applications.
