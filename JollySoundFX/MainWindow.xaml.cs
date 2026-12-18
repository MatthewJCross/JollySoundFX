using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using JollySoundFX.Audio;
using JollySoundFX.Models;
using JollySoundFX.Presets;
using Path = System.IO.Path;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using MessageBox = System.Windows.MessageBox;
using Color = System.Windows.Media.Color;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using Rectangle = System.Windows.Shapes.Rectangle;
using TextBox = System.Windows.Controls.TextBox;

namespace JollySoundFX
{
    public partial class MainWindow : Window
    {
        private readonly AudioService _audio = new();
        private SoundDefinition _definition = PresetFactory.Create("Laser");
        private readonly AudioDocument _document = new();
        private readonly List<SoundLayer> _layers = [];
        private readonly List<EffectSetting> _masterEffects = [];
        private List<EffectSetting> CurrentEffects => MasterRack.IsChecked == true ? _masterEffects : ActiveLayer?.Effects ?? _masterEffects;
        private bool _rackLoading;
        private bool _layerLoading;
        private SoundLayer? ActiveLayer => LayersList?.SelectedItem as SoundLayer;

        private void SaveActiveLayer()
        {
            if (ActiveLayer is { } layer)
                layer.Samples = (float[])_samples.Clone();
        }

        private void RefreshLayers()
        {
            var selected = ActiveLayer;
            _layerLoading = true;
            LayersList.Items.Refresh();
            if (selected != null)
                LayersList.SelectedItem = selected;

            _layerLoading = false;
        }

        private void AddLayer(string name, float[] samples)
        {
            SaveActiveLayer();
            var layer = new SoundLayer
            {
                Name = name,
                Samples = (float[])samples.Clone()
            };

            _layers.Add(layer);
            LayersList.Items.Add(layer);
            LayersList.SelectedItem = layer;
            StatusText.Text = $"Added {name}";
        }

        private void LayersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_layerLoading || LayersList.SelectedItem is not SoundLayer layer)
                return;

            if (e.RemovedItems.Count > 0 && e.RemovedItems[0] is SoundLayer previous)
                previous.Samples = (float[])_samples.Clone();

            _audio.Stop();
            _layerLoading = true;
            _document.SetSamples(layer.Samples);
            LayerGain.Value = layer.Gain;
            LayerOffset.Value = layer.OffsetSeconds;
            LayerMute.IsChecked = layer.Muted;
            LayerSolo.IsChecked = layer.Solo;
            _layerLoading = false;
            UpdateDocumentView();
            RefreshRack();
        }

        private void LayerProperties_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) => UpdateLayerProperties();

        private void LayerProperties_Click(object sender, RoutedEventArgs e) => UpdateLayerProperties();

        private void UpdateLayerProperties()
        {
            if (_layerLoading || ActiveLayer is not { } layer || LayerGain == null || LayerOffset == null || LayerMute == null || LayerSolo == null)
                return;

            layer.Gain = LayerGain.Value;
            layer.OffsetSeconds = LayerOffset.Value;
            layer.Muted = LayerMute.IsChecked == true;
            layer.Solo = LayerSolo.IsChecked == true;
            RefreshLayers();
        }

        private void AddSynthLayer_Click(object sender, RoutedEventArgs e) => AddLayer($"Synth {_layers.Count + 1}", SoundSynthesizer.Generate(_definition));

        private void AddSampleLayer_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Audio files|*.wav;*.mp3;*.aiff;*.wma|All files|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                AddLayer(Path.GetFileNameWithoutExtension(dialog.FileName), AudioService.Import(dialog.FileName));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Import failed");
            }
        }

        private void RemoveLayer_Click(object sender, RoutedEventArgs e)
        {
            if (ActiveLayer is not { } layer)
                return;

            int index = LayersList.SelectedIndex;
            _layerLoading = true;
            _layers.Remove(layer);
            LayersList.Items.Remove(layer);
            _layerLoading = false;
            if (_layers.Count > 0)
                LayersList.SelectedIndex = Math.Min(index, _layers.Count - 1);
            else
            {
                _document.SetSamples([]);
                UpdateDocumentView();
            }
        }

        private float[] MixLayers()
        {
            SaveActiveLayer();
            bool solo = _layers.Any(x => x.Solo);
            var audible = _layers.Where(x => !x.Muted && (!solo || x.Solo)).ToList();
            int length = 0;
            foreach (var layer in audible)
            {
                int offset = (int)(Math.Clamp(layer.OffsetSeconds, 0, 10) * SoundSynthesizer.SampleRate);
                length = Math.Max(length, offset + layer.Samples.Length);
            }

            float[] mixed = new float[length];
            foreach (var layer in audible)
            {
                int offset = (int)(Math.Clamp(layer.OffsetSeconds, 0, 10) * SoundSynthesizer.SampleRate);
                float[] effected = EffectsRack.Process(layer.Samples, layer.Effects);
                for (int i = 0; i < effected.Length; i++)
                    mixed[offset + i] += effected[i] * (float)layer.Gain;
            }

            for (int i = 0; i < mixed.Length; i++)
                mixed[i] = Math.Clamp(mixed[i], -1f, 1f);

            return EffectsRack.Process(mixed, _masterEffects);
        }

        private void MixPreview_Click(object sender, RoutedEventArgs e)
        {
            _audio.Play(MixLayers());
            StatusText.Text = "Playing mix";
        }

        private void UpdateDocumentView()
        {
            _viewStart = 0;
            _viewFraction = 1;
            WaveInfo.Text = $"{_samples.Length / (double)SoundSynthesizer.SampleRate:0.000} seconds • {_samples.Length:N0} samples • mono";
            DrawWave();
            DrawSpectrum();
        }

        private float[] _samples => _document.Samples;
        private double _viewStart;
        private double _viewFraction = 1;
        private bool _selecting;
        private int _anchor;
        private float[]? _imported;
        private bool _loading;
        private readonly Dictionary<string, Slider> _sliders = [];
        private readonly (string Name, double Min, double Max, double Step)[] _parameters =
        [ ("Frequency", 20, 3000, 1), ("EndFrequency", 20, 3000, 1), ("Duration", .05, 5, .01),
      ("Attack", 0, 2, .005), ("Decay", 0, 2, .005), ("Sustain", 0, 1, .01), ("Release", 0, 2, .005),
      ("Volume", 0, 1, .01), ("VibratoHz", 0, 40, .1), ("VibratoDepth", 0, .5, .005),
      ("Distortion", 0, 1, .01), ("Echo", 0, 1, .01), ("BitDepth", 2, 16, 1) ];
        private readonly (string Group, string Name, string Label, double Min, double Max, double Step, string Tip)[] _advancedParameters =
        [
            ("Pitch", "PitchCurve", "Slide curvature", -1, 1, .01, "Negative delays the start-to-end pitch slide; positive makes it faster at the beginning."),
            ("Pitch", "MinimumFrequency", "Minimum frequency (Hz)", 0, 3000, 1, "Pitch floor; 0 disables the limit."),
            ("Pitch", "PitchStepSemitones", "Pitch change (semitones)", -24, 24, 1, "Instant pitch shift; 0 disables it."),
            ("Pitch", "PitchStepPosition", "Pitch change position (0–1)", 0, 1, .01, "Position in each pitch cycle at which the pitch shift occurs."),
            ("Pitch", "RepeatHz", "Pitch repeats (Hz)", 0, 30, .1, "Repeats the pitch slide and pitch step without restarting the envelope; 0 disables repeat."),
            ("Envelope / oscillator", "SustainPunch", "Sustain punch", 0, 1, .01, "Adds emphasis after attack, fading away during decay."),
            ("Envelope / oscillator", "PulseWidth", "Square duty", .05, .95, .01, "Fraction of each square-wave cycle that is positive; .5 is the classic square wave."),
            ("Envelope / oscillator", "PulseWidthSweep", "Duty sweep", -.9, .9, .01, "Changes square duty over the sound, or over each pitch repeat."),
            ("Phaser", "PhaserOffsetMs", "Phaser offset (ms)", 0, 20, .1, "Short delayed copy creates a comb-filter / phaser-like effect; 0 with no sweep bypasses it."),
            ("Phaser", "PhaserSweepMs", "Phaser sweep (ms)", -20, 20, .1, "Signed change in the delay over the sound."),
            ("Filters", "LowPassHz", "Low-pass cutoff (Hz)", 0, 18000, 10, "Removes high frequencies; 0 bypasses the low-pass filter."),
            ("Filters", "LowPassSweep", "Low-pass sweep (octaves)", -6, 6, .1, "Changes the enabled low-pass cutoff over the sound."),
            ("Filters", "LowPassResonance", "Low-pass resonance", 0, 1, .01, "Emphasises frequencies around the enabled low-pass cutoff."),
            ("Filters", "HighPassHz", "High-pass cutoff (Hz)", 0, 18000, 10, "Removes low frequencies; 0 bypasses the high-pass filter."),
            ("Filters", "HighPassSweep", "High-pass sweep (octaves)", -6, 6, .1, "Changes the enabled high-pass cutoff over the sound.")
        ];

        public MainWindow()
        {
            InitializeComponent();
            InitializeFrame();
            PresetsList.ItemsSource = PresetFactory.Names;
            EffectType.ItemsSource = EffectsRack.Types;
            EffectType.SelectedIndex = 0;
            foreach (var parameter in _parameters)
            {
                AddParameterSlider(ParameterPanel, parameter.Name, parameter.Name, parameter.Min, parameter.Max, parameter.Step, null, false);
            }

            string group = "";
            foreach (var parameter in _advancedParameters)
            {
                if (group != parameter.Group)
                {
                    group = parameter.Group;
                    AdvancedParameterPanel.Children.Add(new TextBlock
                    {
                        Text = group,
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.MediumSpringGreen,
                        Margin = new Thickness(0, 12, 0, 2)
                    });
                }

                AddParameterSlider(AdvancedParameterPanel, parameter.Name, parameter.Label, parameter.Min, parameter.Max, parameter.Step, parameter.Tip, true);
            }

            LoadDefinition(_definition);
            AddLayer("Laser", _samples);
            RefreshRack();
            Closed += (_, _) => _audio.Dispose();
        }

        private void AddParameterSlider(StackPanel panel, string name, string label, double minimum, double maximum, double step, string? tooltip, bool advanced)
        {
            var property = typeof(SoundDefinition).GetProperty(name)!;
            var caption = new TextBlock
            {
                Margin = new Thickness(0, 6, 0, 0),
                FontWeight = FontWeights.Normal,
                ToolTip = tooltip
            };

            var slider = new Slider
            {
                Minimum = minimum,
                Maximum = maximum,
                TickFrequency = step,
                IsSnapToTickEnabled = name is "BitDepth" or "PitchStepSemitones",
                ToolTip = tooltip
            };

            void UpdateCaption()
            {
                caption.Text = $"{label}: {slider.Value:0.###}";
            }

            UpdateCaption();
            _sliders[name] = slider;
            panel.Children.Add(caption);
            panel.Children.Add(slider);
            slider.ValueChanged += (_, _) =>
            {
                UpdateCaption();
                if (_loading)
                {
                    return;
                }

                property.SetValue(_definition, slider.Value);
                if (!advanced || _imported is null)
                {
                    Regenerate();
                }
            };
        }

        private void ResetAdvanced_Click(object sender, RoutedEventArgs e)
        {
            var defaults = new SoundDefinition();
            _loading = true;
            foreach (var parameter in _advancedParameters)
            {
                var property = typeof(SoundDefinition).GetProperty(parameter.Name)!;
                double value = (double)property.GetValue(defaults)!;
                property.SetValue(_definition, value);
                _sliders[parameter.Name].Value = value;
            }

            _loading = false;
            if (_imported is null)
            {
                Regenerate();
            }

            StatusText.Text = "Advanced synthesis reset";
        }

        private void LoadDefinition(SoundDefinition definition)
        {
            _loading = true;
            _audio.Stop();
            _definition = definition;
            _imported = null;
            SoundName.Text = definition.Name;
            for (int i = 0; i < WaveformBox.Items.Count; i++)
                if ((string)((ComboBoxItem)WaveformBox.Items[i]).Content == definition.Waveform)
                    WaveformBox.SelectedIndex = i;

            foreach (var entry in _sliders)
                entry.Value.Value = (double)typeof(SoundDefinition).GetProperty(entry.Key)!.GetValue(definition)!;

            _loading = false;
            Regenerate();
        }

        private void Regenerate()
        {
            if (_loading)
                return;

            _audio.Stop();
            _document.SetSamples(_imported is null ? SoundSynthesizer.Generate(_definition) : ProcessImported(_imported));
            if (ActiveLayer is { } current)
            {
                current.Samples = (float[])_samples.Clone();
                RefreshLayers();
            }

            _viewStart = 0;
            _viewFraction = 1;
            ModeLabel.Text = _imported is null ? "SYNTHESIS MODE" : "SAMPLE MODE";
            AdvancedExpander.IsEnabled = _imported is null;
            WaveInfo.Text = $"{_samples.Length / (double)SoundSynthesizer.SampleRate:0.000} seconds  •  {_samples.Length:N0} samples  •  mono";
            DrawWave();
            DrawSpectrum();
        }

        private float[] ProcessImported(float[] original)
        {
            float[] result = new float[original.Length];
            int delay = (int)(.17 * SoundSynthesizer.SampleRate);
            for (int i = 0; i < result.Length; i++)
            {
                double value = original[i] * _definition.Volume;
                if (_definition.Distortion > 0)
                    value = Math.Tanh(value * (1 + _definition.Distortion * 12)) / Math.Tanh(1 + _definition.Distortion * 12);

                if (i >= delay)
                    value += result[i - delay] * _definition.Echo * .65;

                result[i] = (float)Math.Clamp(value, -1, 1);
            }

            return result;
        }

        private int SampleAt(double x)
        {
            double width = Math.Max(1, WaveCanvas.ActualWidth);
            return Math.Clamp((int)((_viewStart + Math.Clamp(x / width, 0, 1) * _viewFraction) * _samples.Length), 0, _samples.Length);
        }

        private void DrawWave()
        {
            WaveCanvas.Children.Clear();
            double w = WaveCanvas.ActualWidth, h = WaveCanvas.ActualHeight;
            if (w <= 0 || h <= 0 || _samples.Length == 0)
                return;

            int first = Math.Clamp((int)(_viewStart * _samples.Length), 0, _samples.Length);
            int last = Math.Clamp((int)((_viewStart + _viewFraction) * _samples.Length), first, _samples.Length);
            int columns = Math.Max(1, (int)w);
            if (_document.HasSelection)
            {
                double x1 = (_document.SelectionStart / (double)_samples.Length - _viewStart) / _viewFraction * w;
                double x2 = (_document.SelectionEnd / (double)_samples.Length - _viewStart) / _viewFraction * w;
                var selection = new Rectangle
                {
                    Width = Math.Max(0, x2 - x1),
                    Height = h,
                    Fill = new SolidColorBrush(Color.FromArgb(65, 85, 170, 240))
                };

                Canvas.SetLeft(selection, x1);
                WaveCanvas.Children.Add(selection);
            }

            WaveCanvas.Children.Add(new Line
            {
                X1 = 0,
                Y1 = h / 2,
                X2 = w,
                Y2 = h / 2,
                Stroke = Brushes.SlateGray,
                StrokeThickness = 1
            });
            for (int x = 0; x < columns; x++)
            {
                int start = first + (int)((long)x * (last - first) / columns);
                int end = Math.Min(last, Math.Max(start + 1, first + (int)((long)(x + 1) * (last - first) / columns)));
                float min = 1, max = -1;
                for (int i = start; i < end; i++)
                {
                    min = Math.Min(min, _samples[i]);
                    max = Math.Max(max, _samples[i]);
                }

                WaveCanvas.Children.Add(new Line
                {
                    X1 = x,
                    Y1 = (1 - max) * h / 2,
                    X2 = x,
                    Y2 = (1 - min) * h / 2,
                    Stroke = Brushes.MediumSpringGreen,
                    StrokeThickness = 1
                });
            }

            SelectionInfo.Text = _document.HasSelection ? $"Selection: {_document.SelectionStart / 44100.0:0.000} – {_document.SelectionEnd / 44100.0:0.000} s" : "Drag waveform to select • Mouse wheel to zoom";
        }

        private void Wave_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _anchor = SampleAt(e.GetPosition(WaveCanvas).X);
            _selecting = true;
            WaveCanvas.CaptureMouse();
            _document.Select(_anchor, _anchor);
            DrawWave();
        }

        private void Wave_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_selecting)
                return;

            _document.Select(_anchor, SampleAt(e.GetPosition(WaveCanvas).X));
            DrawWave();
        }

        private void Wave_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!_selecting)
                return;

            _selecting = false;
            _document.Select(_anchor, SampleAt(e.GetPosition(WaveCanvas).X));
            WaveCanvas.ReleaseMouseCapture();
            DrawWave();
        }

        private void Wave_MouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            double pointer = Math.Clamp(e.GetPosition(WaveCanvas).X / Math.Max(1, WaveCanvas.ActualWidth), 0, 1);
            double focus = _viewStart + pointer * _viewFraction;
            _viewFraction = Math.Clamp(_viewFraction * (e.Delta > 0 ? .8 : 1.25), .002, 1);
            _viewStart = Math.Clamp(focus - pointer * _viewFraction, 0, 1 - _viewFraction);
            DrawWave();
            e.Handled = true;
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            _viewFraction = Math.Max(.002, _viewFraction / 2);
            _viewStart = Math.Min(_viewStart, 1 - _viewFraction);
            DrawWave();
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            _viewFraction = Math.Min(1, _viewFraction * 2);
            _viewStart = Math.Min(_viewStart, 1 - _viewFraction);
            DrawWave();
        }

        private void ZoomFit_Click(object sender, RoutedEventArgs e)
        {
            _viewFraction = 1;
            _viewStart = 0;
            DrawWave();
        }

        private void Pan_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_samples.Length == 0)
                return;

            _viewStart = e.NewValue * (1 - _viewFraction);
            DrawWave();
        }

        private void Edit(string operation)
        {
            _audio.Stop();
            switch (operation)
            {
                case "Undo": _document.Undo(); break;
                case "Redo": _document.Redo(); break;
                case "Trim": _document.Trim(); break;
                case "Delete": _document.Delete(); break;
                case "Fade In": _document.Fade(true); break;
                case "Fade Out": _document.Fade(false); break;
                case "Normalise": _document.Normalise(); break;
            }

            SaveActiveLayer();
            WaveInfo.Text = $"{_samples.Length / 44100.0:0.000} seconds • {_samples.Length:N0} samples • mono";
            DrawWave();
            DrawSpectrum();
            StatusText.Text = operation;
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is string operation)
            {
                Edit(operation);
            }
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (System.Windows.Input.Keyboard.FocusedElement is TextBox)
                return;

            bool ctrl = (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0;
            if (ctrl && e.Key == System.Windows.Input.Key.Z)
                Edit("Undo");
            else if (ctrl && e.Key == System.Windows.Input.Key.Y)
                Edit("Redo");
            else if (e.Key == System.Windows.Input.Key.Delete)
                Edit("Delete");
            else if (e.Key == System.Windows.Input.Key.Space)
            {
                _audio.Play(EffectsRack.Process(_document.PlaybackSamples(), ActiveLayer?.Effects ?? []));
                StatusText.Text = "Playing";
            }
            else
                return;

            e.Handled = true;
        }

        private void DrawSpectrum()
        {
            SpectrumCanvas.Children.Clear();
            double w = SpectrumCanvas.ActualWidth, h = SpectrumCanvas.ActualHeight;
            if (w <= 0 || h <= 0 || _samples.Length == 0)
                return;

            const int bins = 64, fftSize = 2048;
            int start = Math.Max(0, (_samples.Length - fftSize) / 2);
            // Small direct DFT at logarithmically spaced frequencies; sufficient for a static preview.
            for (int b = 0; b < bins; b++)
            {
                double freq = 40 * Math.Pow(16000.0 / 40, b / (double)(bins - 1));
                double real = 0, imag = 0;
                for (int n = 0; n < fftSize; n += 4)
                {
                    int index = start + n;
                    if (index >= _samples.Length)
                        break;

                    double window = .5 - .5 * Math.Cos(2 * Math.PI * n / (fftSize - 1));
                    double angle = 2 * Math.PI * freq * n / SoundSynthesizer.SampleRate;
                    real += _samples[index] * window * Math.Cos(angle);
                    imag += _samples[index] * window * Math.Sin(angle);
                }

                double magnitude = Math.Sqrt(real * real + imag * imag) / fftSize * 8;
                double height = Math.Clamp(Math.Log10(1 + magnitude * 40) * h * .65, 2, h);
                double barWidth = w / bins;
                SpectrumCanvas.Children.Add(new Rectangle
                {
                    Width = Math.Max(1, barWidth - 2),
                    Height = height,
                    Fill = new SolidColorBrush(Color.FromRgb(72, 172, 224))
                });
                Canvas.SetLeft(SpectrumCanvas.Children[SpectrumCanvas.Children.Count - 1], b * barWidth);
                Canvas.SetTop(SpectrumCanvas.Children[SpectrumCanvas.Children.Count - 1], h - height);
            }
        }

        private void New_Click(object sender, RoutedEventArgs e) => LoadDefinition(new SoundDefinition());

        private void PresetsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PresetsList.SelectedItem is string name)
                LoadDefinition(PresetFactory.Create(name));
        }

        private void WaveformBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || _definition is null || WaveformBox.SelectedItem is not ComboBoxItem item)
                return;

            _definition.Waveform = (string)item.Content;
            Regenerate();
        }

        private void Randomise_Click(object sender, RoutedEventArgs e)
        {
            var random = new Random();
            var d = new SoundDefinition
            {
                Name = "Random FX",
                Waveform = new[]
            {
                "Sine",
                "Square",
                "Saw",
                "Triangle",
                "Noise"
            }[random.Next(5)],
                Frequency = random.Next(120, 1800),
                EndFrequency = random.Next(50, 1500),
                Duration = .15 + random.NextDouble(),
                Decay = .05 + random.NextDouble() * .3,
                Release = .05 + random.NextDouble() * .2,
                Distortion = random.NextDouble() * .5
            };

            LoadDefinition(d);
        }

        private void Play_Click(object sender, RoutedEventArgs e)
        {
            _audio.Play(EffectsRack.Process(_document.PlaybackSamples(), ActiveLayer?.Effects ?? []));
            StatusText.Text = "Playing";
        }

        private void Stop_Click(object sender, RoutedEventArgs e)
        {
            _audio.Stop();
            StatusText.Text = "Stopped";
        }

        private void Regenerate_Click(object sender, RoutedEventArgs e) => Regenerate();

        private void UseSynth_Click(object sender, RoutedEventArgs e)
        {
            _imported = null;
            _definition.SamplePath = null;
            Regenerate();
        }

        private void Import_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Audio files|*.wav;*.mp3;*.aiff;*.wma|All files|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                _audio.Stop();
                _imported = AudioService.Import(dialog.FileName);
                _definition.SamplePath = dialog.FileName;
                SoundName.Text = Path.GetFileNameWithoutExtension(dialog.FileName);
                Regenerate();
                StatusText.Text = "Imported audio";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Import failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "WAV audio|*.wav",
                FileName = SoundName.Text + ".wav"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                AudioService.ExportWav(dialog.FileName, MixLayers());
                StatusText.Text = "WAV exported";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Export failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Export8_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "8-bit mono WAV|*.wav",
                FileName = SafeFileName(SoundName.Text) + "_8bit.wav"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                AudioService.ExportWav8(dialog.FileName, MixLayers());
                StatusText.Text = "8-bit 22.05 kHz WAV exported";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Export failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string SafeFileName(string name)
        {
            string cleaned = new string(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
            return string.IsNullOrWhiteSpace(cleaned) ? "Sound" : cleaned;
        }

        private void ExportEngine_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Choose a folder for the Jolly2DEngine sound pack"
            };

            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;

            try
            {
                var folder = Path.Combine(dialog.SelectedPath, SafeFileName(SoundName.Text) + "_SoundPack");
                Directory.CreateDirectory(folder);
                var name = SafeFileName(SoundName.Text);
                AudioService.ExportWav(Path.Combine(folder, name + ".wav"), MixLayers());
                AudioService.ExportWav8(Path.Combine(folder, name + "_8bit.wav"), MixLayers());
                _definition.Name = SoundName.Text;
                var project = SoundProject.Capture(_definition, _layers, LayersList.SelectedIndex);
                project.MasterEffects = _masterEffects;
                File.WriteAllText(Path.Combine(folder, name + ".jfx"), JsonSerializer.Serialize(project, new JsonSerializerOptions
                {
                    WriteIndented = true
                }));
                File.WriteAllText(Path.Combine(folder, "README.txt"), "Jolly2DEngine sound pack\r\n" + "Copy the WAV file to your game's Assets/Sounds folder.\r\n" + "Load it using the existing JollyAudioManager sound registration method, then PlaySound(\"" + name + "\").\r\n" + "The .jfx file is the editable JollySoundFX project.\r\n" + "The _8bit.wav file is 8-bit unsigned PCM mono at 22050 Hz.\r\n");
                StatusText.Text = "Engine pack exported: " + folder;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Pack export failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SavePreset_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "JollySoundFX preset|*.jfxpreset",
                FileName = SafeFileName(SoundName.Text) + ".jfxpreset"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                _definition.Name = SoundName.Text;
                File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(_definition, new JsonSerializerOptions
                {
                    WriteIndented = true
                }));
                StatusText.Text = "Preset saved";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Preset save failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadPreset_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JollySoundFX preset|*.jfxpreset"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var preset = JsonSerializer.Deserialize<SoundDefinition>(File.ReadAllText(dialog.FileName)) ?? throw new InvalidDataException("Invalid preset");
                preset.SamplePath = null;
                LoadDefinition(preset);
                StatusText.Text = "Preset loaded";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Preset load failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveProject_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "JollySoundFX project|*.jfx",
                FileName = SoundName.Text + ".jfx"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                _definition.Name = SoundName.Text;
                SaveActiveLayer();
                var project = SoundProject.Capture(_definition, _layers, LayersList.SelectedIndex);
                project.MasterEffects = _masterEffects;
                File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(project, new JsonSerializerOptions
                {
                    WriteIndented = true
                }));
                StatusText.Text = "Project saved with audio layers";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Save failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenProject_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JollySoundFX project|*.jfx"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                string json = File.ReadAllText(dialog.FileName);
                using var root = JsonDocument.Parse(json);
                if (root.RootElement.TryGetProperty("Layers", out _))
                {
                    var project = JsonSerializer.Deserialize<SoundProject>(json) ?? throw new InvalidDataException("Invalid project");
                    var restored = project.RestoreLayers();
                    _masterEffects.Clear();
                    _masterEffects.AddRange(project.MasterEffects ?? []);
                    _layerLoading = true;
                    _layers.Clear();
                    LayersList.Items.Clear();
                    _layerLoading = false;
                    LoadDefinition(project.Definition);
                    foreach (var layer in restored)
                    {
                        _layers.Add(layer);
                        LayersList.Items.Add(layer);
                    }

                    if (_layers.Count > 0)
                        LayersList.SelectedIndex = Math.Clamp(project.ActiveLayer, 0, _layers.Count - 1);
                    else
                        AddLayer("Synth", _samples);
                }
                else
                {
                    var d = JsonSerializer.Deserialize<SoundDefinition>(json) ?? throw new InvalidDataException("Invalid legacy project");
                    _layerLoading = true;
                    _layers.Clear();
                    LayersList.Items.Clear();
                    _layerLoading = false;
                    LoadDefinition(d);
                    if (!string.IsNullOrEmpty(d.SamplePath) && File.Exists(d.SamplePath))
                    {
                        _imported = AudioService.Import(d.SamplePath);
                        Regenerate();
                    }

                    AddLayer(d.Name, _samples);
                }

                RefreshRack();
                StatusText.Text = "Project loaded";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Open failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshRack()
        {
            if (EffectsList == null)
                return;

            _rackLoading = true;
            EffectsList.ItemsSource = null;
            EffectsList.ItemsSource = CurrentEffects;
            EffectsList.SelectedIndex = CurrentEffects.Count > 0 ? 0 : -1;
            _rackLoading = false;
            RackSelectionChanged(null!, null!);
        }

        private void RackScopeChanged(object sender, RoutedEventArgs e)
        {
            if (EffectsList != null)
                RefreshRack();
        }

        private void RackSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _rackLoading = true;
            var effect = EffectsList.SelectedItem as EffectSetting;
            if (EffectAmount != null)
            {
                EffectAmount.Value = effect?.Amount ?? .5;
                EffectMix.Value = effect?.Mix ?? .5;
                EffectEnabled.IsChecked = effect?.Enabled ?? false;
            }

            _rackLoading = false;
        }

        private void RackAdd_Click(object sender, RoutedEventArgs e)
        {
            if (EffectType.SelectedItem is not string type)
                return;

            CurrentEffects.Add(new EffectSetting
            {
                Type = type
            });
            RefreshRack();
            EffectsList.SelectedIndex = CurrentEffects.Count - 1;
        }

        private void RackRemove_Click(object sender, RoutedEventArgs e)
        {
            if (EffectsList.SelectedItem is EffectSetting effect)
            {
                CurrentEffects.Remove(effect);
                RefreshRack();
            }
        }

        private void RackMove_Click(object sender, RoutedEventArgs e)
        {
            int index = EffectsList.SelectedIndex;
            int target = index + ((sender as Button)?.Tag as string == "Up" ? -1 : 1);
            if (index < 0 || target < 0 || target >= CurrentEffects.Count)
                return;

            (CurrentEffects[index], CurrentEffects[target]) = (CurrentEffects[target], CurrentEffects[index]);
            RefreshRack();
            EffectsList.SelectedIndex = target;
        }

        private void RackParameterChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => UpdateRackParameter();

        private void RackEnabledChanged(object sender, RoutedEventArgs e) => UpdateRackParameter();

        private void UpdateRackParameter()
        {
            if (_rackLoading || EffectsList?.SelectedItem is not EffectSetting effect || EffectAmount == null)
                return;

            effect.Amount = EffectAmount.Value;
            effect.Mix = EffectMix.Value;
            effect.Enabled = EffectEnabled.IsChecked == true;
            EffectsList.Items.Refresh();
        }

        private void RackKeyframe_Click(object sender, RoutedEventArgs e)
        {
            if (EffectsList.SelectedItem is not EffectSetting effect)
                return;

            double time = _document.SelectionStart / (double)SoundSynthesizer.SampleRate;
            effect.Automation.RemoveAll(p => Math.Abs(p.Time - time) < .001);
            effect.Automation.Add(new AutomationPoint
            {
                Time = time,
                Value = EffectAmount.Value
            });
            StatusText.Text = $"Keyframe at {time:0.000}s ({effect.Automation.Count} total)";
        }

        private void RackClearKeyframes_Click(object sender, RoutedEventArgs e)
        {
            if (EffectsList.SelectedItem is EffectSetting effect)
            {
                effect.Automation.Clear();
                StatusText.Text = "Automation cleared";
            }
        }

        private void WaveCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => DrawWave();

        private void SpectrumCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => DrawSpectrum();
    }
}