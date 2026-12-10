using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FreeRam2
{
    public partial class FlyoutWindow : Window
    {
        private static readonly SolidColorBrush GreenBrushValue = Freeze(0x00, 0xE6, 0x76);
        private static readonly SolidColorBrush AmberBrushValue = Freeze(0xFF, 0x91, 0x00);
        private static readonly SolidColorBrush GreyBrushValue = Freeze(0x6B, 0x6B, 0x7B);

        private bool _updating;

        public DateTime HiddenAt { get; private set; } = DateTime.MinValue;

        public event Action? CleanRequested;
        public event Action<bool>? AutoCleanChanged;
        public event Action? AdvancedRequested;

        private void Advanced_Click(object sender, RoutedEventArgs e)
        {
            AdvancedRequested?.Invoke();
        }

        public FlyoutWindow()
        {
            InitializeComponent();
        }

        private static SolidColorBrush Freeze(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        public void ShowFlyout()
        {
            Show();
            Reposition();
            Activate();
        }

        public void HideFlyout()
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

        public void Update(MemorySnapshot m, Settings s, bool cleaning, CleanResult? last)
        {
            uint percent = Math.Min(m.LoadPercent, 100u);

            PercentText.Text = $"{percent}%";

            double usedGb = m.UsedBytes / (1024.0 * 1024 * 1024);
            double totalGb = Math.Round(m.TotalBytes / (1024.0 * 1024 * 1024));
            UsageText.Text = $"{usedGb:0.0} of {totalGb:0} GB";

            FillColumn.Width = new GridLength(percent, GridUnitType.Star);
            RestColumn.Width = new GridLength(100 - percent, GridUnitType.Star);
            FillBar.Background = percent >= s.Threshold ? AmberBrushValue : GreenBrushValue;

            StatusText.Text = s.AutoClean ? "Active" : "Paused";
            StatusDot.Fill = s.AutoClean ? GreenBrushValue : GreyBrushValue;

            if (cleaning)
            {
                CleanButton.Content = "Cleaning…";
                CleanButton.IsEnabled = false;
            }
            else
            {
                CleanButton.Content = "Free up RAM";
                CleanButton.IsEnabled = true;
            }

            _updating = true;
            AutoToggle.IsChecked = s.AutoClean;
            _updating = false;

            FooterText.Text = BuildFooter(s, last);
        }

        private static string BuildFooter(Settings s, CleanResult? last)
        {
            if (!s.AutoClean)
                return "Auto-clean paused";

            if (last == null)
                return $"Watching memory · cleans at {s.Threshold}%";

            TimeSpan age = DateTime.Now - last.At;
            string ago;
            if (age.TotalMinutes < 1)
                ago = "just now";
            else if (age.TotalHours < 1)
                ago = $"{(int)age.TotalMinutes} min ago";
            else
                ago = $"{(int)age.TotalHours} h ago";

            return $"Last cleaned {ago} · freed {CleanEngine.FormatSize(last.FreedBytes)}";
        }

        private void CleanButton_Click(object sender, RoutedEventArgs e)
        {
            CleanRequested?.Invoke();
        }

        private void AutoToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (_updating)
                return;

            AutoCleanChanged?.Invoke(AutoToggle.IsChecked == true);
        }

        private void Window_Deactivated(object? sender, EventArgs e)
        {
            HideFlyout();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                HideFlyout();
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            Reposition();
        }

        private void Window_ContentRendered(object? sender, EventArgs e)
        {
            Reposition();
        }
    }
}
