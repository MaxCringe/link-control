using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace LinkControl.Core
{
    internal static class Theme
    {
        public static bool IsDark { get; private set; }
        public static bool AcrylicActive { get; private set; }

        public static void Apply(bool dark)
        {
            IsDark = dark;
            if (Application.Current == null) return;
            ResourceDictionary res = Application.Current.Resources;
            if (res == null) return;

            if (dark)
            {
                Set(res, "BgBrush", 0xFF, 0x06, 0x0B, 0x18);
                Set(res, "BgDeepBrush", 0xFF, 0x03, 0x06, 0x0E);
                Set(res, "GlowBrush", 0x66, 0x1E, 0x4A, 0xB4);
                Set(res, "GlassBrush", 0x66, 0x0B, 0x15, 0x2A);
                Set(res, "GlassSoftBrush", 0x4D, 0x0E, 0x1A, 0x30);
                Set(res, "CardBrush", 0x59, 0x0C, 0x16, 0x28);
                Set(res, "StrokeBrush", 0x3A, 0x8C, 0xAE, 0xFF);
                Set(res, "StrokeSoftBrush", 0x1E, 0x8C, 0xAE, 0xFF);
                Set(res, "TextBrush", 0xFF, 0xEA, 0xF1, 0xFF);
                Set(res, "MutedBrush", 0xFF, 0x93, 0xA4, 0xC4);
                Set(res, "FaintBrush", 0xFF, 0x6B, 0x7C, 0x9C);
                Set(res, "FieldBrush", 0x88, 0x05, 0x0A, 0x14);
                Set(res, "TrackBrush", 0x33, 0xFF, 0xFF, 0xFF);
                Set(res, "HoverBrush", 0x18, 0xFF, 0xFF, 0xFF);
                Set(res, "AccentBrush", 0xFF, 0x3D, 0x7B, 0xFF);
                Set(res, "Accent2Brush", 0xFF, 0x7C, 0xAD, 0xFF);
                Set(res, "AccentSoftBrush", 0x2E, 0x3D, 0x7B, 0xFF);
                Set(res, "DangerBrush", 0xFF, 0xFF, 0x5D, 0x6C);
                Set(res, "DangerSoftBrush", 0x24, 0xFF, 0x5D, 0x6C);
                Set(res, "GoodBrush", 0xFF, 0x36, 0xD3, 0x99);
                Set(res, "GoodSoftBrush", 0x22, 0x36, 0xD3, 0x99);
                Set(res, "KnobBrush", 0xFF, 0xF4, 0xF8, 0xFF);
            }
            else
            {
                Set(res, "BgBrush", 0xFF, 0xE6, 0xEC, 0xF6);
                Set(res, "BgDeepBrush", 0xFF, 0xD5, 0xDF, 0xEE);
                Set(res, "GlowBrush", 0x99, 0xA9, 0xC6, 0xF4);
                Set(res, "GlassBrush", 0x8A, 0xF2, 0xF7, 0xFF);
                Set(res, "GlassSoftBrush", 0x75, 0xFF, 0xFF, 0xFF);
                Set(res, "CardBrush", 0x70, 0xFF, 0xFF, 0xFF);
                Set(res, "StrokeBrush", 0x9E, 0xFF, 0xFF, 0xFF);
                Set(res, "StrokeSoftBrush", 0x66, 0x74, 0x96, 0xC8);
                Set(res, "TextBrush", 0xFF, 0x0B, 0x13, 0x22);
                Set(res, "MutedBrush", 0xFF, 0x55, 0x67, 0x83);
                Set(res, "FaintBrush", 0xFF, 0x7D, 0x8C, 0xA4);
                Set(res, "FieldBrush", 0xCC, 0xFF, 0xFF, 0xFF);
                Set(res, "TrackBrush", 0x33, 0x0B, 0x13, 0x22);
                Set(res, "HoverBrush", 0x1A, 0x0B, 0x13, 0x22);
                Set(res, "AccentBrush", 0xFF, 0x1F, 0x6B, 0xFF);
                Set(res, "Accent2Brush", 0xFF, 0x2F, 0x6F, 0xE0);
                Set(res, "AccentSoftBrush", 0x26, 0x1F, 0x6B, 0xFF);
                Set(res, "DangerBrush", 0xFF, 0xD9, 0x41, 0x4F);
                Set(res, "DangerSoftBrush", 0x1F, 0xD9, 0x41, 0x4F);
                Set(res, "GoodBrush", 0xFF, 0x12, 0xA0, 0x6A);
                Set(res, "GoodSoftBrush", 0x22, 0x12, 0xA0, 0x6A);
                Set(res, "KnobBrush", 0xFF, 0xFF, 0xFF, 0xFF);
            }
        }

        /// <summary>
        /// Windows 11 22H2+ gets the real DWM acrylic backdrop (wallpaper and
        /// icons visibly blur behind the window). Older systems keep the
        /// opaque gradient fallback.
        /// </summary>
        public static void Attach(Window window)
        {
            AcrylicActive = false;
            if (window == null) return;

            try
            {
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;

                int dark = IsDark ? 1 : 0;
                Win32.DwmSetWindowAttribute(hwnd, 20, ref dark, 4);

                int corner = 2;
                Win32.DwmSetWindowAttribute(hwnd, 33, ref corner, 4);

                if (CurrentBuild() >= 22621)
                {
                    MARGINS margins = new MARGINS();
                    margins.Left = -1;
                    margins.Right = -1;
                    margins.Top = -1;
                    margins.Bottom = -1;
                    int extend = Win32.DwmExtendFrameIntoClientArea(hwnd, ref margins);

                    int backdrop = 3; // DWMSBT_TRANSIENTWINDOW (Acrylic)
                    int applied = Win32.DwmSetWindowAttribute(hwnd, 38, ref backdrop, 4);

                    if (extend == 0 && applied == 0)
                    {
                        HwndSource source = HwndSource.FromHwnd(hwnd);
                        if (source != null && source.CompositionTarget != null)
                        {
                            source.CompositionTarget.BackgroundColor = Colors.Transparent;
                        }
                        window.Background = Brushes.Transparent;
                        AcrylicActive = true;
                    }
                }
            }
            catch (Exception)
            {
                AcrylicActive = false;
            }

            if (!AcrylicActive)
            {
                window.Background = Brushes.Transparent;
            }

            FrameworkElement fallback = window.FindName("FallbackBackdrop") as FrameworkElement;
            if (fallback != null)
            {
                fallback.Visibility = AcrylicActive ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private static int CurrentBuild()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        object value = key.GetValue("CurrentBuildNumber");
                        int build;
                        if (value != null && int.TryParse(value.ToString(), out build)) return build;
                    }
                }
            }
            catch (Exception) { }
            return Environment.OSVersion.Version.Build;
        }

        private static void Set(ResourceDictionary res, string key, byte a, byte r, byte g, byte b)
        {
            SolidColorBrush brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            brush.Freeze();
            res[key] = brush;
        }
    }
}
