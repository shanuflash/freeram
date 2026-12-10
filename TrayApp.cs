using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace FreeRam2
{
    public class TrayApp
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private readonly Settings _settings;
        private readonly CleanEngine _engine = new();
        private readonly Forms.NotifyIcon _icon;
        private readonly FlyoutWindow _flyout;
        private readonly DispatcherTimer _timer;

        private readonly Drawing.Icon _iconActive;
        private readonly Drawing.Icon _iconPaused;

        private Forms.ToolStripMenuItem _autoItem = null!;
        private Forms.ToolStripMenuItem _startupItem = null!;
        private readonly AdvancedWindow _advanced;
        private bool _lastIconActive = true;

        public TrayApp()
        {
            _settings = Settings.Load();

            _iconActive = CreateTrayIcon(true);
            _iconPaused = CreateTrayIcon(false);

            _flyout = new FlyoutWindow();
            _flyout.CleanRequested += async () => await CleanNowAsync(false);
            _flyout.AutoCleanChanged += OnAutoCleanChanged;
            _flyout.AdvancedRequested += ShowAdvanced;

            _advanced = new AdvancedWindow(_settings);
            _advanced.BackRequested += BackToFlyout;
            _advanced.DoneRequested += () =>
            {
                UpdateUi();
                BackToFlyout();
            };

            _icon = new Forms.NotifyIcon
            {
                Icon = _settings.AutoClean ? _iconActive : _iconPaused,
                Text = "FreeRam",
                Visible = true,
                ContextMenuStrip = BuildMenu()
            };
            _lastIconActive = _settings.AutoClean;

            _icon.MouseClick += (_, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                    ToggleFlyout();
            };

            _icon.MouseDoubleClick += (_, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left && !_flyout.IsVisible)
                    OpenFlyout();
            };

            if (!_settings.HasShownTrayHint)
            {
                _icon.ShowBalloonTip(5000, "FreeRam is running",
                    "It lives in the tray and cleans RAM automatically. Click the icon to see details.",
                    Forms.ToolTipIcon.Info);
                _settings.HasShownTrayHint = true;
                _settings.Save();
            }

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _timer.Tick += Timer_Tick;
            _timer.Start();

            UpdateUi();
        }

        // ---------- Tray menu ----------

        private Forms.ContextMenuStrip BuildMenu()
        {
            var menu = new Forms.ContextMenuStrip
            {
                Renderer = new DarkRenderer { RoundedEdges = false },
                BackColor = Drawing.Color.FromArgb(15, 15, 24),
                ForeColor = Drawing.Color.FromArgb(242, 242, 247),
                ShowImageMargin = false,
                ShowCheckMargin = true
            };

            var openItem = new Forms.ToolStripMenuItem("Open FreeRam")
            {
                Font = new Drawing.Font(menu.Font, Drawing.FontStyle.Bold)
            };
            openItem.Click += (_, _) => OpenFlyout();

            var cleanItem = new Forms.ToolStripMenuItem("Free up RAM now");
            cleanItem.Click += async (_, _) => await CleanNowAsync(true);

            _autoItem = new Forms.ToolStripMenuItem("Auto-clean")
            {
                CheckOnClick = true,
                Checked = _settings.AutoClean
            };
            _autoItem.Click += (_, _) => OnAutoCleanChanged(_autoItem.Checked);

            _startupItem = new Forms.ToolStripMenuItem("Start with Windows") { CheckOnClick = true };
            _startupItem.Click += async (_, _) => await ToggleStartupAsync();

            var advancedItem = new Forms.ToolStripMenuItem("Advanced…");
            advancedItem.Click += (_, _) => ShowAdvanced();

            var exitItem = new Forms.ToolStripMenuItem("Exit");
            exitItem.Click += (_, _) => ExitApplication();

            menu.Items.Add(openItem);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(cleanItem);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(_autoItem);
            menu.Items.Add(_startupItem);
            menu.Items.Add(advancedItem);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(exitItem);

            foreach (Forms.ToolStripItem item in menu.Items)
                item.ForeColor = Drawing.Color.FromArgb(242, 242, 247);

            menu.Opening += (_, _) =>
            {
                _autoItem.Checked = _settings.AutoClean;
                _startupItem.Checked = StartupTask.IsEnabled();
            };

            return menu;
        }

        private async Task ToggleStartupAsync()
        {
            bool want = _startupItem.Checked;
            bool ok = await Task.Run(() => want ? StartupTask.Enable() : StartupTask.Disable());
            if (!ok)
                _startupItem.Checked = !want;
        }

        private void ShowAdvanced()
        {
            _flyout.HideFlyout();
            _advanced.ShowPanel();
        }

        private void BackToFlyout()
        {
            _advanced.HidePanel();
            ShowFlyoutPanel();
        }

        // ---------- Flyout ----------

        private void ToggleFlyout()
        {
            if (_advanced.IsVisible)
            {
                _advanced.HidePanel();
                return;
            }

            if (_flyout.IsVisible)
            {
                _flyout.HideFlyout();
                return;
            }

            // Clicking the tray icon deactivates (and hides) a panel first; ignore the click that follows.
            if ((DateTime.UtcNow - _flyout.HiddenAt).TotalMilliseconds < 400 ||
                (DateTime.UtcNow - _advanced.HiddenAt).TotalMilliseconds < 400)
                return;

            ShowFlyoutPanel();
        }

        private void OpenFlyout()
        {
            if (_advanced.IsVisible)
                _advanced.HidePanel();
            ShowFlyoutPanel();
        }

        private void ShowFlyoutPanel()
        {
            _flyout.Update(_engine.GetMemory(), _settings, _engine.IsCleaning, _engine.LastResult);
            _flyout.ShowFlyout();
        }

        // ---------- Actions ----------

        private void OnAutoCleanChanged(bool enabled)
        {
            _settings.AutoClean = enabled;
            _settings.Save();
            UpdateUi();
        }

        private async Task CleanNowAsync(bool notify)
        {
            if (_engine.IsCleaning)
                return;

            try
            {
                var task = _engine.CleanAsync();
                UpdateUi();
                var result = await task;

                if (_settings.AutoClean)
                    _engine.MarkWaitingForDrop();

                UpdateUi();

                if (notify)
                {
                    _icon.ShowBalloonTip(3000, "FreeRam",
                        $"Freed {CleanEngine.FormatSize(result.FreedBytes)}", Forms.ToolTipIcon.Info);
                }
            }
            catch
            {
                UpdateUi();
            }
        }

        private async void Timer_Tick(object? sender, EventArgs e)
        {
            try
            {
                await _engine.TickAsync(_settings);
            }
            catch
            {
                // Ignore and try again next tick.
            }

            UpdateUi();
        }

        private void UpdateUi()
        {
            MemorySnapshot m = _engine.GetMemory();

            string text = $"FreeRam · RAM {m.LoadPercent}%";
            if (!_settings.AutoClean)
                text += " · paused";
            if (text.Length > 63)
                text = text.Substring(0, 63);
            _icon.Text = text;

            if (_settings.AutoClean != _lastIconActive)
            {
                _icon.Icon = _settings.AutoClean ? _iconActive : _iconPaused;
                _lastIconActive = _settings.AutoClean;
            }

            if (_autoItem != null && _autoItem.Checked != _settings.AutoClean)
                _autoItem.Checked = _settings.AutoClean;

            if (_flyout.IsVisible)
                _flyout.Update(m, _settings, _engine.IsCleaning, _engine.LastResult);
        }

        private void ExitApplication()
        {
            _timer.Stop();
            _icon.Visible = false;
            _icon.Dispose();
            _iconActive.Dispose();
            _iconPaused.Dispose();
            _flyout.Close();
            _advanced.Close();
            App.ReleaseMutex();
            System.Windows.Application.Current.Shutdown();
        }

        // ---------- Icon drawing ----------

        private static Drawing.Icon CreateTrayIcon(bool active)
        {
            const int size = 32;
            using var bmp = new Drawing.Bitmap(size, size);
            using var g = Drawing.Graphics.FromImage(bmp);

            g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Drawing.Color.Transparent);

            Drawing.Color circle = active
                ? Drawing.Color.FromArgb(0, 230, 118)
                : Drawing.Color.FromArgb(0x6B, 0x6B, 0x7B);

            using var fill = new Drawing.SolidBrush(circle);
            g.FillEllipse(fill, 1, 1, size - 2, size - 2);

            using var bolt = new Drawing.SolidBrush(Drawing.Color.FromArgb(10, 10, 15));
            using var path = new Drawing.Drawing2D.GraphicsPath();
            path.AddPolygon(new[]
            {
                new Drawing.PointF(18, 4),
                new Drawing.PointF(10, 16),
                new Drawing.PointF(16, 16),
                new Drawing.PointF(14, 28),
                new Drawing.PointF(22, 16),
                new Drawing.PointF(16, 16),
            });
            g.FillPath(bolt, path);

            IntPtr handle = bmp.GetHicon();
            try
            {
                using var temp = Drawing.Icon.FromHandle(handle);
                return (Drawing.Icon)temp.Clone();
            }
            finally
            {
                DestroyIcon(handle);
            }
        }

        // ---------- Dark menu colors ----------

        private sealed class DarkRenderer : Forms.ToolStripProfessionalRenderer
        {
            private static readonly Drawing.Color Bg = Drawing.Color.FromArgb(15, 15, 24);
            private static readonly Drawing.Color Line = Drawing.Color.FromArgb(28, 28, 38);
            private static readonly Drawing.Color Hover = Drawing.Color.FromArgb(32, 32, 46);

            public DarkRenderer() : base(new DarkColors()) { }

            protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e)
            {
                using var b = new Drawing.SolidBrush(Bg);
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }

            protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
            {
                using var p = new Drawing.Pen(Line, 1);
                e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }

            protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e)
            {
                using var b = new Drawing.SolidBrush(Bg);
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }

            protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
            {
                var g = e.Graphics;
                using (var bg = new Drawing.SolidBrush(Bg))
                    g.FillRectangle(bg, new Drawing.Rectangle(Drawing.Point.Empty, e.Item.Size));

                if (e.Item.Selected && e.Item.Enabled)
                {
                    var r = new Drawing.Rectangle(4, 1, e.Item.Width - 8, e.Item.Height - 2);
                    const int d = 8;
                    using var path = new Drawing.Drawing2D.GraphicsPath();
                    path.AddArc(r.X, r.Y, d, d, 180, 90);
                    path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                    path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();

                    var old = g.SmoothingMode;
                    g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using var hb = new Drawing.SolidBrush(Hover);
                    g.FillPath(hb, path);
                    g.SmoothingMode = old;
                }
            }

            protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e)
            {
                var g = e.Graphics;
                var r = e.ImageRectangle;
                var old = g.SmoothingMode;
                g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var pen = new Drawing.Pen(Drawing.Color.FromArgb(0, 230, 118), 2);
                g.DrawLines(pen, new[]
                {
                    new Drawing.PointF(r.X + 3, r.Y + r.Height / 2f),
                    new Drawing.PointF(r.X + r.Width * 0.42f, r.Y + r.Height - 4),
                    new Drawing.PointF(r.X + r.Width - 3, r.Y + 4),
                });
                g.SmoothingMode = old;
            }

            protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled
                    ? Drawing.Color.FromArgb(242, 242, 247)
                    : Drawing.Color.FromArgb(110, 110, 125);
                base.OnRenderItemText(e);
            }

            protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
            {
                using var p = new Drawing.Pen(Line, 1);
                int y = e.Item.Height / 2;
                e.Graphics.DrawLine(p, 8, y, e.Item.Width - 8, y);
            }
        }

        private sealed class DarkColors : Forms.ProfessionalColorTable
        {
            private static readonly Drawing.Color Bg = Drawing.Color.FromArgb(15, 15, 24);
            private static readonly Drawing.Color Line = Drawing.Color.FromArgb(28, 28, 38);
            private static readonly Drawing.Color Hover = Drawing.Color.FromArgb(32, 32, 46);

            public override Drawing.Color ToolStripDropDownBackground => Bg;
            public override Drawing.Color ImageMarginGradientBegin => Bg;
            public override Drawing.Color ImageMarginGradientMiddle => Bg;
            public override Drawing.Color ImageMarginGradientEnd => Bg;
            public override Drawing.Color MenuBorder => Line;
            public override Drawing.Color MenuItemBorder => Hover;
            public override Drawing.Color MenuItemSelected => Hover;
            public override Drawing.Color MenuItemSelectedGradientBegin => Hover;
            public override Drawing.Color MenuItemSelectedGradientEnd => Hover;
            public override Drawing.Color MenuItemPressedGradientBegin => Hover;
            public override Drawing.Color MenuItemPressedGradientMiddle => Hover;
            public override Drawing.Color MenuItemPressedGradientEnd => Hover;
            public override Drawing.Color CheckBackground => Hover;
            public override Drawing.Color CheckSelectedBackground => Hover;
            public override Drawing.Color CheckPressedBackground => Hover;
            public override Drawing.Color SeparatorDark => Line;
            public override Drawing.Color SeparatorLight => Line;
        }
    }
}
