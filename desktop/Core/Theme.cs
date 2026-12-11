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

        public static void Apply(bool dark)
        {
            IsDark = dark;
            if (Application.Current == null) return;
            ResourceDictionary res = Application.Current.Resources;
            if (res == null) return;

            if (dark)
            {
                Set(res, "BgBrush", 0xFF, 0x06, 0x0E, 0x20);
                Set(res, "BgDeepBrush", 0xFF, 0x04, 0x09, 0x16);
                Set(res, "GlowBrush", 0x72, 0x24, 0x62, 0xE0);
                Set(res, "GlassBrush", 0x86, 0x0A, 0x16, 0x30);
                Set(res, "GlassSoftBrush", 0x64, 0x0F, 0x21, 0x45);
                Set(res, "CardBrush", 0x74, 0x0C, 0x1B, 0x3A);
                Set(res, "StrokeBrush", 0x56, 0x9E, 0xC4, 0xFF);
                Set(res, "StrokeSoftBrush", 0x2E, 0x8C, 0xAE, 0xFF);
                Set(res, "TextBrush", 0xFF, 0xF0, 0xF5, 0xFF);
                Set(res, "MutedBrush", 0xFF, 0x9C, 0xAF, 0xD2);
                Set(res, "FaintBrush", 0xFF, 0x74, 0x87, 0xAB);
                Set(res, "FieldBrush", 0x70, 0x05, 0x0C, 0x1C);
                Set(res, "TrackBrush", 0x36, 0xFF, 0xFF, 0xFF);
                Set(res, "HoverBrush", 0x1E, 0xFF, 0xFF, 0xFF);
                Set(res, "AccentBrush", 0xFF, 0x3D, 0x7B, 0xFF);
                Set(res, "Accent2Brush", 0xFF, 0x86, 0xB4, 0xFF);
                Set(res, "AccentSoftBrush", 0x36, 0x3D, 0x7B, 0xFF);
                Set(res, "DangerBrush", 0xFF, 0xFF, 0x5D, 0x6C);
                Set(res, "DangerSoftBrush", 0x28, 0xFF, 0x5D, 0x6C);
                Set(res, "GoodBrush", 0xFF, 0x36, 0xD3, 0x99);
                Set(res, "GoodSoftBrush", 0x28, 0x36, 0xD3, 0x99);
                Set(res, "KnobBrush", 0xFF, 0xF6, 0xFA, 0xFF);
            }
            else
            {
                Set(res, "BgBrush", 0xFF, 0xE6, 0xED, 0xF7);
                Set(res, "BgDeepBrush", 0xFF, 0xD6, 0xE1, 0xF0);
                Set(res, "GlowBrush", 0x90, 0xA8, 0xC6, 0xF4);
                Set(res, "GlassBrush", 0x96, 0xEE, 0xF4, 0xFC);
                Set(res, "GlassSoftBrush", 0x84, 0xFF, 0xFF, 0xFF);
                Set(res, "CardBrush", 0x94, 0xFF, 0xFF, 0xFF);
                Set(res, "StrokeBrush", 0xCC, 0xFF, 0xFF, 0xFF);
                Set(res, "StrokeSoftBrush", 0x58, 0x74, 0x96, 0xC8);
                Set(res, "TextBrush", 0xFF, 0x0B, 0x13, 0x22);
                Set(res, "MutedBrush", 0xFF, 0x50, 0x62, 0x7E);
                Set(res, "FaintBrush", 0xFF, 0x75, 0x85, 0x9E);
                Set(res, "FieldBrush", 0xB0, 0xFF, 0xFF, 0xFF);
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

        public static void Attach(Window window)
        {
            if (window == null) return;
            try
            {
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;

                int dark = IsDark ? 1 : 0;
                Win32.DwmSetWindowAttribute(hwnd, 20, ref dark, 4);
                int corner = 2;
                Win32.DwmSetWindowAttribute(hwnd, 33, ref corner, 4);

                bool acrylicOk = false;
                if (GetBuild() >= 22621)
                {
                    MARGINS margins = new MARGINS();
                    margins.Left = -1; margins.Right = -1; margins.Top = -1; margins.Bottom = -1;
                    Win32.DwmExtendFrameIntoClientArea(hwnd, ref margins);
                    int backdrop = 3; // Acrylic
                    acrylicOk = Win32.DwmSetWindowAttribute(hwnd, 38, ref backdrop, 4) == 0;
                }

                HwndSource src = HwndSource.FromHwnd(hwnd);
                if (acrylicOk && src != null && src.CompositionTarget != null)
                {
                    src.CompositionTarget.BackgroundColor = Colors.Transparent;
                    window.Background = Brushes.Transparent;
                }
            }
            catch (Exception) { }
        }

        private static int GetBuild()
        {
            try
            {
                object v = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", "0");
                int build;
                if (v != null && int.TryParse(v.ToString(), out build)) return build;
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
