using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FreeRam2
{
    public partial class AdvancedWindow : Window
    {
        private readonly Settings _settings;
        private bool _loading;
        private string _preset;

        public DateTime HiddenAt { get; private set; } = DateTime.MinValue;

        public event Action? BackRequested;
        public event Action? DoneRequested;

        public AdvancedWindow(Settings settings)
        {
            _settings = settings;
            _preset = settings.Preset;

            InitializeComponent();
            LoadFromSettings();
        }

        private void LoadFromSettings()
        {
            _preset = _settings.Preset;

            _loading = true;
            ThresholdBox.Text = _settings.Threshold.ToString();
            RecoveryBox.Text = _settings.Recovery.ToString();
            CooldownBox.Text = _settings.CooldownMinutes.ToString();
            SelectPresetRadio(_preset);
            _loading = false;

            UpdateHint();
        }

        public void ShowPanel()
        {
            LoadFromSettings();
            Show();
            Reposition();
            Activate();
        }

        public void HidePanel()
        {
            if (IsVisible)
            {
                Hide();
                HiddenAt = DateTime.UtcNow;
            }
        }

        private void Reposition()
        {
            Rect wa = SystemParameters.WorkArea;
            Left = wa.Right - ActualWidth - 12;
            Top = wa.Bottom - ActualHeight - 12;
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            Reposition();
        }

        private void Window_ContentRendered(object? sender, EventArgs e)
        {
            Reposition();
        }

        private void Window_Deactivated(object? sender, EventArgs e)
        {
            HidePanel();
        }

        private static (int Threshold, int Recovery, int Cooldown)? GetPreset(string name) => name switch
        {
            "Gentle" => (90, 75, 5),
            "Balanced" => (85, 70, 5),
            "Aggressive" => (75, 60, 3),
            _ => null
        };

        private void SelectPresetRadio(string preset)
        {
            GentleRadio.IsChecked = preset == "Gentle";
            BalancedRadio.IsChecked = preset == "Balanced";
            AggressiveRadio.IsChecked = preset == "Aggressive";
        }

        private void ApplyPreset(string name)
        {
            var p = GetPreset(name);
            if (p == null)
                return;

            _loading = true;
            _preset = name;
            ThresholdBox.Text = p.Value.Threshold.ToString();
            RecoveryBox.Text = p.Value.Recovery.ToString();
            CooldownBox.Text = p.Value.Cooldown.ToString();
            SelectPresetRadio(name);
            _loading = false;

            UpdateHint();
        }

        private void UpdateHint()
        {
            PresetHint.Text = _preset switch
            {
                "Gentle" => "Cleans only when memory is nearly full.",
                "Balanced" => "Recommended for most PCs.",
                "Aggressive" => "Cleans earlier. Good for 8 GB PCs.",
                _ => "Using your custom values."
            };
        }

        private void Preset_Checked(object sender, RoutedEventArgs e)
        {
            if (_loading)
                return;

            if (sender is RadioButton rb && rb.Tag is string name)
                ApplyPreset(name);
        }

        private void CustomBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_loading)
                return;

            _preset = "Custom";

            _loading = true;
            GentleRadio.IsChecked = false;
            BalancedRadio.IsChecked = false;
            AggressiveRadio.IsChecked = false;
            _loading = false;

            UpdateHint();
        }

        private void NumberBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private void CustomToggle_Click(object sender, RoutedEventArgs e)
        {
            bool open = CustomPanel.Visibility != Visibility.Visible;
            CustomPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            ChevronRotate.Angle = open ? 90 : 0;
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            ApplyPreset("Balanced");
        }

        private static int ParseClamped(string text, int fallback, int min, int max)
        {
            if (!int.TryParse(text, out int v))
                v = fallback;
            return Math.Clamp(v, min, max);
        }

        private void Done_Click(object sender, RoutedEventArgs e)
        {
            int threshold = ParseClamped(ThresholdBox.Text, Settings.DefaultThreshold, 50, 99);
            int recovery = ParseClamped(RecoveryBox.Text, Settings.DefaultRecovery, 30, 95);
            int cooldown = ParseClamped(CooldownBox.Text, Settings.DefaultCooldown, 1, 60);

            if (recovery >= threshold)
                recovery = threshold - 1;

            _settings.Threshold = threshold;
            _settings.Recovery = recovery;
            _settings.CooldownMinutes = cooldown;
            _settings.Preset = _preset;
            _settings.Save();

            DoneRequested?.Invoke();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                BackRequested?.Invoke();
        }
    }
}
