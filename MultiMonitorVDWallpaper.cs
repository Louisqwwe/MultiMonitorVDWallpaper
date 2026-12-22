using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

[assembly: AssemblyTitle("MultiMonitorVDWallpaper")]
[assembly: AssemblyDescription("Standalone per-monitor virtual desktop wallpaper manager for Windows 10")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace MultiMonitorVDWallpaper
{
    internal static class Program
    {
        private const string MutexName = @"Local\MultiMonitorVDWallpaper_SingleInstance_Mutex";

        [STAThread]
        private static void Main()
        {
            EnablePerMonitorV2DpiFallback();

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                using (WallpaperApp app = new WallpaperApp())
                {
                    Application.Run(app);
                }

                GC.KeepAlive(mutex);
            }
        }

        private static void EnablePerMonitorV2DpiFallback()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = (DPI_AWARENESS_CONTEXT)-4
                if (NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    return;
                }
            }
            catch
            {
            }

            try
            {
                // PROCESS_PER_MONITOR_DPI_AWARE = 2
                NativeMethods.SetProcessDpiAwareness(2);
                return;
            }
            catch
            {
            }

            try
            {
                NativeMethods.SetProcessDPIAware();
            }
            catch
            {
            }
        }
    }

    internal static class NativeMethods
    {
        public static readonly IntPtr HKEY_CURRENT_USER = new IntPtr(unchecked((int)0x80000001));
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        public const int KEY_QUERY_VALUE = 0x0001;
        public const int KEY_NOTIFY = 0x0010;
        public const uint REG_NOTIFY_CHANGE_LAST_SET = 0x00000004;
        public const uint REG_NOTIFY_THREAD_AGNOSTIC = 0x10000000;

        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int WM_DISPLAYCHANGE = 0x007E;
        public const int WM_NCHITTEST = 0x0084;
        public const int HTTRANSPARENT = -1;
        public const int MA_NOACTIVATE = 3;

        public const int WS_VISIBLE = 0x10000000;
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int SW_HIDE = 0;
        public const int SW_SHOWNOACTIVATE = 4;

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;

        public const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
        public const uint MONITORINFOF_PRIMARY = 0x00000001;
        public const int MDT_EFFECTIVE_DPI = 0;

        public const int SM_CXSMICON = 49;

        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x02;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public int Width
            {
                get { return Right - Left; }
            }

            public int Height
            {
                get { return Bottom - Top; }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;

            public POINT(int x, int y)
            {
                X = x;
                Y = y;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int Width;
            public int Height;

            public SIZE(int width, int height)
            {
                Width = width;
                Height = height;
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("shcore.dll")]
        public static extern int SetProcessDpiAwareness(int awareness);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessDPIAware();

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentProcessId();

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ProcessIdToSessionId(uint dwProcessId, out uint pSessionId);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int RegOpenKeyEx(IntPtr hKey, string lpSubKey, uint ulOptions, int samDesired, out IntPtr phkResult);

        [DllImport("advapi32.dll")]
        public static extern int RegCloseKey(IntPtr hKey);

        [DllImport("advapi32.dll")]
        public static extern int RegNotifyChangeKeyValue(
            IntPtr hKey,
            [MarshalAs(UnmanagedType.Bool)] bool bWatchSubtree,
            uint dwNotifyFilter,
            SafeWaitHandle hEvent,
            [MarshalAs(UnmanagedType.Bool)] bool fAsynchronous);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int RegisterWindowMessage(string lpString);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromRect(ref RECT lprc, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("shcore.dll")]
        public static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd,
            IntPtr hdcDst,
            ref POINT pptDst,
            ref SIZE psize,
            IntPtr hdcSrc,
            ref POINT pptSrc,
            uint crKey,
            ref BLENDFUNCTION pblend,
            uint dwFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteObject(IntPtr hObject);
    }

    internal static class DesktopWallpaperInterop
    {
        public static readonly Guid CLSID_DesktopWallpaper = new Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD");

        public const int DWPOS_CENTER = 0;
        public const int DWPOS_TILE = 1;
        public const int DWPOS_STRETCH = 2;
        public const int DWPOS_FIT = 3;
        public const int DWPOS_FILL = 4;
        public const int DWPOS_SPAN = 5;

        [ComImport]
        [Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IDesktopWallpaper
        {
            [PreserveSig]
            int SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID, [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);

            [PreserveSig]
            int GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID, out IntPtr wallpaper);

            [PreserveSig]
            int GetMonitorDevicePathAt(uint monitorIndex, out IntPtr monitorID);

            [PreserveSig]
            int GetMonitorDevicePathCount(out uint count);

            [PreserveSig]
            int GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorID, out NativeMethods.RECT displayRect);

            [PreserveSig]
            int SetBackgroundColor(uint color);

            [PreserveSig]
            int GetBackgroundColor(out uint color);

            [PreserveSig]
            int SetPosition(int position);

            [PreserveSig]
            int GetPosition(out int position);

            [PreserveSig]
            int SetSlideshow(IntPtr items);

            [PreserveSig]
            int GetSlideshow(out IntPtr items);

            [PreserveSig]
            int SetSlideshowOptions(int options, uint slideshowTick);

            [PreserveSig]
            int GetSlideshowOptions(out int options, out uint slideshowTick);

            [PreserveSig]
            int AdvanceSlideshow([MarshalAs(UnmanagedType.LPWStr)] string monitorID, int direction);

            [PreserveSig]
            int GetStatus(out int state);

            [PreserveSig]
            int Enable([MarshalAs(UnmanagedType.Bool)] bool enable);
        }
    }

    internal sealed class AppLogger
    {
        private const long MaxLogBytes = 2 * 1024 * 1024;
        private readonly string _logPath;
        private readonly object _lock = new object();
        private readonly HashSet<string> _loggedOnceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public string LogPath
        {
            get { return _logPath; }
        }

        public AppLogger(string logPath)
        {
            _logPath = logPath;
        }

        public void Info(string message)
        {
            Write("INFO", message);
        }

        public void Warn(string message)
        {
            Write("WARN", message);
        }

        public void Error(string message)
        {
            Write("ERROR", message);
        }

        public void WarnOnce(string dedupeKey, string message)
        {
            lock (_lock)
            {
                if (!_loggedOnceKeys.Add(dedupeKey))
                {
                    return;
                }
            }
            Write("WARN", message);
        }

        public void InfoOnce(string dedupeKey, string message)
        {
            lock (_lock)
            {
                if (!_loggedOnceKeys.Add(dedupeKey))
                {
                    return;
                }
            }
            Write("INFO", message);
        }

        public void ClearOnceCache()
        {
            lock (_lock)
            {
                _loggedOnceKeys.Clear();
            }
        }

        private void Write(string level, string message)
        {
            try
            {
                string line = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] {2}{3}",
                    DateTime.Now,
                    level,
                    message,
                    Environment.NewLine);

                lock (_lock)
                {
                    FileInfo fi = new FileInfo(_logPath);
                    if (fi.Exists && fi.Length > MaxLogBytes)
                    {
                        string bak = _logPath + ".bak";
                        try
                        {
                            if (File.Exists(bak))
                            {
                                File.Delete(bak);
                            }
                            File.Move(_logPath, bak);
                        }
                        catch
                        {
                        }
                    }

                    File.AppendAllText(_logPath, line, new UTF8Encoding(false));
                }
            }
            catch
            {
            }
        }
    }

    internal sealed class AppConfig
    {
        private readonly string _path;

        public string Path { get { return _path; } }
        public string FitMode { get; set; }
        public double FocusX { get; set; }
        public double FocusY { get; set; }
        public string BackgroundColorHex { get; set; }
        public int JpegQuality { get; set; }
        public string MissingImagePolicy { get; set; }
        public int SwitchDelayMs { get; set; }
        public int PollIntervalMs { get; set; }
        public int InitialDesktopCount { get; set; }
        public bool OsdEnabled { get; set; }
        public int OsdDurationMs { get; set; }
        public string OsdPosition { get; set; }
        public bool ShowTrayNumber { get; set; }
        public bool Paused { get; set; }
        public int CacheEpoch { get; set; }
        public Dictionary<int, string> DesktopNames { get; private set; }
        public Dictionary<int, string> Monitors { get; private set; }

        public AppConfig(string path)
        {
            _path = path;
            FitMode = "cover";
            FocusX = 0.50;
            FocusY = 0.50;
            BackgroundColorHex = "#000000";
            JpegQuality = 95;
            MissingImagePolicy = "keep";
            SwitchDelayMs = 30;
            PollIntervalMs = 500;
            InitialDesktopCount = 0;
            OsdEnabled = true;
            OsdDurationMs = 800;
            OsdPosition = "current";
            ShowTrayNumber = true;
            Paused = false;
            CacheEpoch = 0;
            DesktopNames = new Dictionary<int, string>();
            Monitors = new Dictionary<int, string>();
        }

        public Color GetBackgroundColor()
        {
            string s = (BackgroundColorHex ?? "#000000").Trim();
            if (s.StartsWith("#"))
            {
                s = s.Substring(1);
            }
            int rgb;
            if (s.Length == 6 && int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb))
            {
                return Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
            }
            return Color.Black;
        }

        public string GetDesktopDisplayName(int index, int total)
        {
            string customName;
            if (DesktopNames.TryGetValue(index, out customName) && !string.IsNullOrWhiteSpace(customName))
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}（{1} / {2}）", customName.Trim(), index, total);
            }
            return string.Format(CultureInfo.InvariantCulture, "桌面 {0} / {1}", index, total);
        }

        public string GetDesktopShortName(int index)
        {
            string customName;
            if (DesktopNames.TryGetValue(index, out customName) && !string.IsNullOrWhiteSpace(customName))
            {
                return customName.Trim();
            }
            return string.Format(CultureInfo.InvariantCulture, "桌面 {0}", index);
        }

        public bool Load(AppLogger logger)
        {
            if (!File.Exists(_path))
            {
                return false;
            }

            DesktopNames.Clear();
            Monitors.Clear();
            HashSet<string> seenMonitorPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string section = string.Empty;
            string[] lines = File.ReadAllLines(_path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i].Trim();
                if (raw.Length == 0 || raw.StartsWith(";") || raw.StartsWith("#"))
                {
                    continue;
                }

                if (raw.StartsWith("[") && raw.EndsWith("]"))
                {
                    section = raw.Substring(1, raw.Length - 2).Trim();
                    continue;
                }

                int eq = raw.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                string key = raw.Substring(0, eq).Trim();
                string val = raw.Substring(eq + 1).Trim();

                if (string.Equals(section, "General", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyGeneralValue(key, val);
                }
                else if (string.Equals(section, "DesktopNames", StringComparison.OrdinalIgnoreCase))
                {
                    int idx;
                    if (int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out idx) && idx >= 1)
                    {
                        if (val.Length > 0)
                        {
                            DesktopNames[idx] = val;
                        }
                    }
                }
                else if (string.Equals(section, "Monitors", StringComparison.OrdinalIgnoreCase))
                {
                    int num;
                    if (int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out num) && num >= 1 && val.Length > 0)
                    {
                        if (Monitors.ContainsKey(num))
                        {
                            logger.Warn(string.Format(CultureInfo.InvariantCulture, "config.ini [Monitors] 存在重复编号 {0}，保留首个。", num));
                        }
                        else if (!seenMonitorPaths.Add(val))
                        {
                            logger.Warn(string.Format(CultureInfo.InvariantCulture, "config.ini [Monitors] 存在重复设备路径，跳过编号 {0}。", num));
                        }
                        else
                        {
                            Monitors[num] = val;
                        }
                    }
                }
            }

            Normalize();
            return true;
        }

        private void ApplyGeneralValue(string key, string val)
        {
            if (string.Equals(key, "FitMode", StringComparison.OrdinalIgnoreCase))
            {
                FitMode = string.Equals(val, "contain", StringComparison.OrdinalIgnoreCase) ? "contain" : "cover";
            }
            else if (string.Equals(key, "FocusX", StringComparison.OrdinalIgnoreCase))
            {
                double d;
                if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                {
                    FocusX = d;
                }
            }
            else if (string.Equals(key, "FocusY", StringComparison.OrdinalIgnoreCase))
            {
                double d;
                if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                {
                    FocusY = d;
                }
            }
            else if (string.Equals(key, "BackgroundColor", StringComparison.OrdinalIgnoreCase))
            {
                BackgroundColorHex = NormalizeColorHex(val);
            }
            else if (string.Equals(key, "JpegQuality", StringComparison.OrdinalIgnoreCase))
            {
                int q;
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out q))
                {
                    JpegQuality = q;
                }
            }
            else if (string.Equals(key, "MissingImagePolicy", StringComparison.OrdinalIgnoreCase))
            {
                MissingImagePolicy = string.Equals(val, "default", StringComparison.OrdinalIgnoreCase) ? "default" : "keep";
            }
            else if (string.Equals(key, "SwitchDelayMs", StringComparison.OrdinalIgnoreCase))
            {
                int ms;
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out ms))
                {
                    SwitchDelayMs = ms;
                }
            }
            else if (string.Equals(key, "PollIntervalMs", StringComparison.OrdinalIgnoreCase))
            {
                int ms;
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out ms))
                {
                    PollIntervalMs = ms;
                }
            }
            else if (string.Equals(key, "InitialDesktopCount", StringComparison.OrdinalIgnoreCase))
            {
                int cnt;
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out cnt))
                {
                    InitialDesktopCount = cnt;
                }
            }
            else if (string.Equals(key, "OsdEnabled", StringComparison.OrdinalIgnoreCase))
            {
                OsdEnabled = ParseBool(val, true);
            }
            else if (string.Equals(key, "OsdDurationMs", StringComparison.OrdinalIgnoreCase))
            {
                int ms;
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out ms))
                {
                    OsdDurationMs = ms;
                }
            }
            else if (string.Equals(key, "OsdPosition", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(val, "primary", StringComparison.OrdinalIgnoreCase))
                {
                    OsdPosition = "primary";
                }
                else if (string.Equals(val, "all", StringComparison.OrdinalIgnoreCase))
                {
                    OsdPosition = "all";
                }
                else
                {
                    OsdPosition = "current";
                }
            }
            else if (string.Equals(key, "ShowTrayNumber", StringComparison.OrdinalIgnoreCase))
            {
                ShowTrayNumber = ParseBool(val, true);
            }
            else if (string.Equals(key, "Paused", StringComparison.OrdinalIgnoreCase))
            {
                Paused = ParseBool(val, false);
            }
            else if (string.Equals(key, "CacheEpoch", StringComparison.OrdinalIgnoreCase))
            {
                int ep;
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out ep) && ep >= 0)
                {
                    CacheEpoch = ep;
                }
            }
        }

        private void Normalize()
        {
            if (FitMode != "contain") FitMode = "cover";
            FocusX = ClampDouble(FocusX, 0.0, 1.0);
            FocusY = ClampDouble(FocusY, 0.0, 1.0);
            BackgroundColorHex = NormalizeColorHex(BackgroundColorHex);
            JpegQuality = ClampInt(JpegQuality, 60, 100);
            if (MissingImagePolicy != "default") MissingImagePolicy = "keep";
            SwitchDelayMs = ClampInt(SwitchDelayMs, 0, 2000);
            PollIntervalMs = ClampInt(PollIntervalMs, 100, 10000);
            if (InitialDesktopCount < 0) InitialDesktopCount = 0;
            OsdDurationMs = ClampInt(OsdDurationMs, 100, 10000);
            if (OsdPosition != "primary" && OsdPosition != "all") OsdPosition = "current";
            if (CacheEpoch < 0) CacheEpoch = 0;
        }

        public void Save(AppLogger logger)
        {
            Normalize();
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; MultiMonitorVDWallpaper 配置文件 (UTF-8)");
            sb.AppendLine("; 修改 [Monitors] 或 [DesktopNames] 后，点击托盘“立即重新生成缓存”或重启程序即可生效。");
            sb.AppendLine();
            sb.AppendLine("[General]");
            sb.AppendLine("FitMode=" + FitMode);
            sb.AppendLine("FocusX=" + FocusX.ToString("0.00", CultureInfo.InvariantCulture));
            sb.AppendLine("FocusY=" + FocusY.ToString("0.00", CultureInfo.InvariantCulture));
            sb.AppendLine("BackgroundColor=" + BackgroundColorHex);
            sb.AppendLine("JpegQuality=" + JpegQuality.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("MissingImagePolicy=" + MissingImagePolicy);
            sb.AppendLine("SwitchDelayMs=" + SwitchDelayMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("PollIntervalMs=" + PollIntervalMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("InitialDesktopCount=" + InitialDesktopCount.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("OsdEnabled=" + (OsdEnabled ? "true" : "false"));
            sb.AppendLine("OsdDurationMs=" + OsdDurationMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("OsdPosition=" + OsdPosition);
            sb.AppendLine("ShowTrayNumber=" + (ShowTrayNumber ? "true" : "false"));
            sb.AppendLine("Paused=" + (Paused ? "true" : "false"));
            sb.AppendLine("CacheEpoch=" + CacheEpoch.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine();
            sb.AppendLine("[DesktopNames]");
            sb.AppendLine("; 可为任意编号的虚拟桌面自定义显示名称，例如：");
            sb.AppendLine("; 1=工作");
            sb.AppendLine("; 2=娱乐");
            sb.AppendLine("; 10=测试");

            List<int> desktopKeys = new List<int>(DesktopNames.Keys);
            desktopKeys.Sort();
            for (int i = 0; i < desktopKeys.Count; i++)
            {
                int k = desktopKeys[i];
                sb.AppendLine(k.ToString(CultureInfo.InvariantCulture) + "=" + DesktopNames[k]);
            }

            sb.AppendLine();
            sb.AppendLine("[Monitors]");
            sb.AppendLine("; 自动维护显示器编号与设备路径映射；暂时断开的显示器不会被删除或重排。");

            List<int> monitorKeys = new List<int>(Monitors.Keys);
            monitorKeys.Sort();
            for (int i = 0; i < monitorKeys.Count; i++)
            {
                int k = monitorKeys[i];
                sb.AppendLine(k.ToString(CultureInfo.InvariantCulture) + "=" + Monitors[k]);
            }

            string tmp = _path + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".tmp";
            try
            {
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(_path))
                {
                    File.Delete(_path);
                }
                File.Move(tmp, _path);
            }
            catch (Exception ex)
            {
                logger.Error("保存 config.ini 失败: " + ex.Message);
                try
                {
                    if (File.Exists(tmp))
                    {
                        File.Delete(tmp);
                    }
                }
                catch
                {
                }
            }
        }

        private static bool ParseBool(string val, bool fallback)
        {
            if (string.Equals(val, "true", StringComparison.OrdinalIgnoreCase) || val == "1" || string.Equals(val, "yes", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (string.Equals(val, "false", StringComparison.OrdinalIgnoreCase) || val == "0" || string.Equals(val, "no", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return fallback;
        }

        private static string NormalizeColorHex(string raw)
        {
            string s = (raw ?? "#000000").Trim();
            if (s.StartsWith("#"))
            {
                s = s.Substring(1);
            }
            int parsed;
            if (s.Length == 6 && int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out parsed))
            {
                return "#" + s.ToUpperInvariant();
            }
            return "#000000";
        }

        private static double ClampDouble(double v, double min, double max)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return min;
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private static int ClampInt(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }

    internal sealed class MonitorInfo
    {
        public int Number { get; set; }
        public string DevicePath { get; set; }
        public NativeMethods.RECT Rect { get; set; }
        public uint DpiX { get; set; }
        public bool IsPrimary { get; set; }

        public int Width { get { return Rect.Width; } }
        public int Height { get { return Rect.Height; } }
        public double CenterY { get { return Rect.Top + Rect.Height * 0.5; } }

        public string GetShortDeviceId()
        {
            if (string.IsNullOrEmpty(DevicePath))
            {
                return "UNKNOWN";
            }
            string trimmed = DevicePath;
            int idx = trimmed.IndexOf('#');
            if (idx >= 0 && idx + 1 < trimmed.Length)
            {
                trimmed = trimmed.Substring(idx + 1);
            }
            if (trimmed.Length > 48)
            {
                return "..." + trimmed.Substring(trimmed.Length - 45);
            }
            return trimmed;
        }
    }

    internal sealed class MonitorRow
    {
        public List<MonitorInfo> Items { get; set; }
        public double AvgCenterY { get; set; }
        public double RefHeight { get; set; }
    }

    internal static class MonitorManager
    {
        public static List<MonitorInfo> AssignPersistentNumbers(List<MonitorInfo> activeMonitors, AppConfig config, AppLogger logger, out bool configChanged)
        {
            configChanged = false;

            Dictionary<string, int> pathToNum = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            HashSet<int> usedNumbers = new HashSet<int>();

            foreach (KeyValuePair<int, string> kv in config.Monitors)
            {
                usedNumbers.Add(kv.Key);
                if (!string.IsNullOrEmpty(kv.Value) && !pathToNum.ContainsKey(kv.Value))
                {
                    pathToNum[kv.Value] = kv.Key;
                }
            }

            List<MonitorInfo> unassigned = new List<MonitorInfo>();
            for (int i = 0; i < activeMonitors.Count; i++)
            {
                MonitorInfo m = activeMonitors[i];
                int existingNum;
                if (pathToNum.TryGetValue(m.DevicePath, out existingNum))
                {
                    m.Number = existingNum;
                }
                else
                {
                    unassigned.Add(m);
                }
            }

            if (unassigned.Count > 0)
            {
                List<MonitorInfo> orderedNew = OrderBySpatialLayout(unassigned);
                for (int i = 0; i < orderedNew.Count; i++)
                {
                    MonitorInfo m = orderedNew[i];
                    int nextNum = 1;
                    while (usedNumbers.Contains(nextNum))
                    {
                        nextNum++;
                    }
                    m.Number = nextNum;
                    usedNumbers.Add(nextNum);
                    config.Monitors[nextNum] = m.DevicePath;
                    pathToNum[m.DevicePath] = nextNum;
                    configChanged = true;

                    logger.Info(string.Format(
                        CultureInfo.InvariantCulture,
                        "发现新显示器并分配编号 #{0}: {1}x{2} ({3},{4}) DPI={5} [{6}]",
                        m.Number, m.Width, m.Height, m.Rect.Left, m.Rect.Top, m.DpiX, m.DevicePath));
                }
            }

            activeMonitors.Sort(CompareByNumber);
            return activeMonitors;
        }

        private static List<MonitorInfo> OrderBySpatialLayout(List<MonitorInfo> list)
        {
            List<MonitorInfo> byCy = new List<MonitorInfo>(list);
            byCy.Sort(CompareByCenterY);

            List<MonitorRow> rows = new List<MonitorRow>();
            for (int i = 0; i < byCy.Count; i++)
            {
                MonitorInfo m = byCy[i];
                double cy = m.CenterY;
                MonitorRow matched = null;

                for (int r = 0; r < rows.Count; r++)
                {
                    MonitorRow row = rows[r];
                    double threshold = Math.Min(m.Height, row.RefHeight) * 0.5;
                    if (Math.Abs(cy - row.AvgCenterY) <= threshold)
                    {
                        matched = row;
                        break;
                    }
                }

                if (matched == null)
                {
                    matched = new MonitorRow();
                    matched.Items = new List<MonitorInfo>();
                    matched.AvgCenterY = cy;
                    matched.RefHeight = m.Height;
                    rows.Add(matched);
                }

                matched.Items.Add(m);

                double sum = 0.0;
                double minH = double.MaxValue;
                for (int k = 0; k < matched.Items.Count; k++)
                {
                    sum += matched.Items[k].CenterY;
                    if (matched.Items[k].Height < minH)
                    {
                        minH = matched.Items[k].Height;
                    }
                }
                matched.AvgCenterY = sum / matched.Items.Count;
                matched.RefHeight = minH;
            }

            rows.Sort(CompareRowByCenterY);

            List<MonitorInfo> result = new List<MonitorInfo>();
            for (int r = 0; r < rows.Count; r++)
            {
                rows[r].Items.Sort(CompareByLeftTopPath);
                result.AddRange(rows[r].Items);
            }
            return result;
        }

        private static int CompareByCenterY(MonitorInfo a, MonitorInfo b)
        {
            int c = a.CenterY.CompareTo(b.CenterY);
            if (c != 0) return c;
            return CompareByLeftTopPath(a, b);
        }

        private static int CompareRowByCenterY(MonitorRow a, MonitorRow b)
        {
            return a.AvgCenterY.CompareTo(b.AvgCenterY);
        }

        private static int CompareByLeftTopPath(MonitorInfo a, MonitorInfo b)
        {
            int c = a.Rect.Left.CompareTo(b.Rect.Left);
            if (c != 0) return c;
            c = a.Rect.Top.CompareTo(b.Rect.Top);
            if (c != 0) return c;
            return string.Compare(a.DevicePath, b.DevicePath, StringComparison.OrdinalIgnoreCase);
        }

        private static int CompareByNumber(MonitorInfo a, MonitorInfo b)
        {
            return a.Number.CompareTo(b.Number);
        }
    }

    internal sealed class DesktopState
    {
        public int Index { get; set; }
        public int Total { get; set; }
        public Guid CurrentGuid { get; set; }
        public bool MatchedCurrent { get; set; }

        public DesktopState(int index, int total, Guid currentGuid, bool matchedCurrent)
        {
            Index = index;
            Total = total;
            CurrentGuid = currentGuid;
            MatchedCurrent = matchedCurrent;
        }
    }

    internal static class VirtualDesktopReader
    {
        public const string RootVirtualDesktopsKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops";

        public static uint GetCurrentSessionId()
        {
            try
            {
                uint pid = NativeMethods.GetCurrentProcessId();
                uint sid;
                if (NativeMethods.ProcessIdToSessionId(pid, out sid))
                {
                    return sid;
                }
            }
            catch
            {
            }

            try
            {
                return (uint)Process.GetCurrentProcess().SessionId;
            }
            catch
            {
                return 1;
            }
        }

        public static string GetSessionVirtualDesktopsKey(uint sessionId)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\SessionInfo\{0}\VirtualDesktops",
                sessionId);
        }

        public static DesktopState ReadState(uint sessionId)
        {
            byte[] allBytes = null;
            byte[] curBytes = null;

            try
            {
                using (RegistryKey sessionKey = Registry.CurrentUser.OpenSubKey(GetSessionVirtualDesktopsKey(sessionId), false))
                {
                    if (sessionKey != null)
                    {
                        curBytes = sessionKey.GetValue("CurrentVirtualDesktop") as byte[];
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (RegistryKey rootKey = Registry.CurrentUser.OpenSubKey(RootVirtualDesktopsKey, false))
                {
                    if (rootKey != null)
                    {
                        allBytes = rootKey.GetValue("VirtualDesktopIDs") as byte[];
                        if (curBytes == null || curBytes.Length != 16)
                        {
                            curBytes = rootKey.GetValue("CurrentVirtualDesktop") as byte[];
                        }
                    }
                }
            }
            catch
            {
            }

            const int guidLen = 16;
            int total = 1;
            if (allBytes != null && allBytes.Length >= guidLen)
            {
                total = allBytes.Length / guidLen;
            }

            if (curBytes == null || curBytes.Length != guidLen)
            {
                Guid fallbackGuid = Guid.Empty;
                if (allBytes != null && allBytes.Length >= guidLen)
                {
                    byte[] first = new byte[guidLen];
                    Buffer.BlockCopy(allBytes, 0, first, 0, guidLen);
                    fallbackGuid = new Guid(first);
                }
                return new DesktopState(1, total, fallbackGuid, true);
            }

            Guid currentGuid = new Guid(curBytes);

            if (allBytes == null || allBytes.Length < guidLen)
            {
                return new DesktopState(1, 1, currentGuid, true);
            }

            byte[] slot = new byte[guidLen];
            for (int i = 0; i < total; i++)
            {
                Buffer.BlockCopy(allBytes, i * guidLen, slot, 0, guidLen);
                if (new Guid(slot) == currentGuid)
                {
                    return new DesktopState(i + 1, total, currentGuid, true);
                }
            }

            return new DesktopState(1, total, currentGuid, false);
        }
    }

    internal sealed class VirtualDesktopWatcher : IDisposable
    {
        private readonly uint _sessionId;
        private readonly Func<int> _getPollIntervalMs;
        private readonly Action<DesktopState> _onStateChanged;
        private readonly AppLogger _logger;
        private readonly ManualResetEvent _exitEvent = new ManualResetEvent(false);
        private Thread _thread;
        private bool _disposed;

        private DesktopState _lastEmitted;

        public VirtualDesktopWatcher(uint sessionId, DesktopState initialState, Func<int> getPollIntervalMs, Action<DesktopState> onStateChanged, AppLogger logger)
        {
            _sessionId = sessionId;
            _lastEmitted = initialState;
            _getPollIntervalMs = getPollIntervalMs;
            _onStateChanged = onStateChanged;
            _logger = logger;
        }

        public void Start()
        {
            if (_thread != null) return;
            _thread = new Thread(WatchLoop);
            _thread.Name = "VDRegistryWatcher";
            _thread.IsBackground = true;
            _thread.Start();
        }

        private void WatchLoop()
        {
            string rootPath = VirtualDesktopReader.RootVirtualDesktopsKey;
            string sessionPath = VirtualDesktopReader.GetSessionVirtualDesktopsKey(_sessionId);

            IntPtr hRoot = IntPtr.Zero;
            IntPtr hSession = IntPtr.Zero;
            bool watchingRoot = false;
            bool watchingSession = false;

            using (AutoResetEvent evRoot = new AutoResetEvent(false))
            using (AutoResetEvent evSession = new AutoResetEvent(false))
            {
                WaitHandle[] handles = new WaitHandle[] { _exitEvent, evRoot, evSession };

                try
                {
                    while (!_exitEvent.WaitOne(0))
                    {
                        EnsureWatch(rootPath, ref hRoot, evRoot, ref watchingRoot);
                        EnsureWatch(sessionPath, ref hSession, evSession, ref watchingSession);

                        CheckAndEmit();

                        int timeout = _getPollIntervalMs();
                        if (timeout < 100) timeout = 100;

                        int signaled = WaitHandle.WaitAny(handles, timeout);
                        if (signaled == 0)
                        {
                            break;
                        }
                        if (signaled == 1)
                        {
                            watchingRoot = false;
                        }
                        else if (signaled == 2)
                        {
                            watchingSession = false;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error("虚拟桌面监听线程异常退出: " + ex.Message);
                }
                finally
                {
                    CloseKey(ref hRoot);
                    CloseKey(ref hSession);
                    GC.KeepAlive(evRoot);
                    GC.KeepAlive(evSession);
                }
            }
        }

        private void EnsureWatch(string subKey, ref IntPtr hKey, AutoResetEvent ev, ref bool isWatching)
        {
            if (hKey == IntPtr.Zero)
            {
                IntPtr opened;
                int openErr = NativeMethods.RegOpenKeyEx(
                    NativeMethods.HKEY_CURRENT_USER,
                    subKey,
                    0,
                    NativeMethods.KEY_NOTIFY | NativeMethods.KEY_QUERY_VALUE,
                    out opened);

                if (openErr != 0)
                {
                    isWatching = false;
                    return;
                }

                hKey = opened;
                isWatching = false;
            }

            if (!isWatching)
            {
                uint filter = NativeMethods.REG_NOTIFY_CHANGE_LAST_SET | NativeMethods.REG_NOTIFY_THREAD_AGNOSTIC;
                int err = NativeMethods.RegNotifyChangeKeyValue(hKey, false, filter, ev.SafeWaitHandle, true);
                if (err != 0)
                {
                    // 键可能已被 Explorer 重建或删除，关闭后下次超时重试
                    CloseKey(ref hKey);
                    isWatching = false;
                }
                else
                {
                    isWatching = true;
                }
            }
        }

        private static void CloseKey(ref IntPtr hKey)
        {
            if (hKey != IntPtr.Zero)
            {
                try
                {
                    NativeMethods.RegCloseKey(hKey);
                }
                catch
                {
                }
                hKey = IntPtr.Zero;
            }
        }

        private void CheckAndEmit()
        {
            DesktopState state = VirtualDesktopReader.ReadState(_sessionId);

            // 若当前 GUID 暂未匹配到列表（例如增删桌面瞬间），暂不误跳回桌面 1，等待下次通知或轮询确认
            if (!state.MatchedCurrent && _lastEmitted != null)
            {
                return;
            }

            if (_lastEmitted == null ||
                state.Index != _lastEmitted.Index ||
                state.Total != _lastEmitted.Total ||
                state.CurrentGuid != _lastEmitted.CurrentGuid)
            {
                _lastEmitted = state;
                _onStateChanged(state);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _exitEvent.Set();
            if (_thread != null && _thread.IsAlive)
            {
                _thread.Join(1500);
            }
            _exitEvent.Dispose();
        }
    }

    internal sealed class DesktopFolderEntry
    {
        public int Index { get; set; }
        public string FullPath { get; set; }
    }

    internal static class ImageProcessor
    {
        private static readonly string[] SupportedExtensions = new string[] { ".jpg", ".jpeg", ".png", ".bmp", ".webp" };
        private static readonly Regex DesktopDirRegex = new Regex(@"^[dD][eE][sS][kK][tT][oO][pP]([0-9]+)$", RegexOptions.Compiled);

        private static readonly Color[] PreviewPalette = new Color[]
        {
            Color.FromArgb(24, 90, 189),
            Color.FromArgb(20, 132, 92),
            Color.FromArgb(176, 62, 42),
            Color.FromArgb(116, 62, 168),
            Color.FromArgb(196, 118, 22),
            Color.FromArgb(16, 126, 146),
            Color.FromArgb(168, 42, 108),
            Color.FromArgb(62, 126, 36),
            Color.FromArgb(72, 86, 112),
            Color.FromArgb(138, 92, 44)
        };

        public static string GetDesktopFolderPath(string wallpapersDir, int desktopIndex)
        {
            return Path.Combine(wallpapersDir, "desktop" + desktopIndex.ToString(CultureInfo.InvariantCulture));
        }

        public static string GetDefaultFolderPath(string wallpapersDir)
        {
            return Path.Combine(wallpapersDir, "default");
        }

        public static List<DesktopFolderEntry> ScanDesktopFolders(string wallpapersDir)
        {
            List<DesktopFolderEntry> entries = new List<DesktopFolderEntry>();
            if (!Directory.Exists(wallpapersDir))
            {
                return entries;
            }

            string[] dirs;
            try
            {
                dirs = Directory.GetDirectories(wallpapersDir);
            }
            catch
            {
                return entries;
            }

            for (int i = 0; i < dirs.Length; i++)
            {
                string name = Path.GetFileName(dirs[i]);
                Match m = DesktopDirRegex.Match(name);
                if (!m.Success) continue;

                int idx;
                if (int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out idx) && idx >= 1)
                {
                    DesktopFolderEntry entry = new DesktopFolderEntry();
                    entry.Index = idx;
                    entry.FullPath = dirs[i];
                    entries.Add(entry);
                }
            }

            entries.Sort(CompareDesktopFolder);
            return entries;
        }

        private static int CompareDesktopFolder(DesktopFolderEntry a, DesktopFolderEntry b)
        {
            return a.Index.CompareTo(b.Index);
        }

        public static string FindSourceImage(string folderPath, int monitorNumber, AppLogger logger)
        {
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                return null;
            }

            string baseName = monitorNumber.ToString(CultureInfo.InvariantCulture);
            string found = null;
            int duplicateCount = 0;

            for (int i = 0; i < SupportedExtensions.Length; i++)
            {
                string candidate = Path.Combine(folderPath, baseName + SupportedExtensions[i]);
                if (File.Exists(candidate))
                {
                    if (found == null)
                    {
                        found = candidate;
                    }
                    else
                    {
                        duplicateCount++;
                    }
                }
            }

            if (duplicateCount > 0 && logger != null)
            {
                logger.WarnOnce(
                    "dup|" + folderPath + "|" + baseName,
                    string.Format(CultureInfo.InvariantCulture, "目录 {0} 中存在多张编号为 {1} 的图片，按优先级使用: {2}", folderPath, baseName, Path.GetFileName(found)));
            }

            return found;
        }

        public static string BuildCachePath(string cacheDir, string sourcePath, MonitorInfo monitor, AppConfig config)
        {
            FileInfo fi = new FileInfo(sourcePath);
            long size = fi.Exists ? fi.Length : 0;
            long ticks = fi.Exists ? fi.LastWriteTimeUtc.Ticks : 0;

            string rawKey = string.Format(
                CultureInfo.InvariantCulture,
                "v2|{0}|{1}|{2}|{3}|{4:0.0000}|{5:0.0000}|{6}|{7}|{8}x{9}|{10}",
                Path.GetFullPath(sourcePath).ToLowerInvariant(),
                size,
                ticks,
                config.FitMode,
                config.FocusX,
                config.FocusY,
                config.BackgroundColorHex,
                config.JpegQuality,
                monitor.Width,
                monitor.Height,
                config.CacheEpoch);

            string hash10 = ComputeSha256Hex10(rawKey);
            string fileName = string.Format(
                CultureInfo.InvariantCulture,
                "m{0}_{1}x{2}_{3}.jpg",
                monitor.Number,
                monitor.Width,
                monitor.Height,
                hash10);

            return Path.Combine(cacheDir, fileName);
        }

        public static string EnsureRenderedCache(string cacheDir, string sourcePath, MonitorInfo monitor, AppConfig config, AppLogger logger, out bool failedDecode)
        {
            failedDecode = false;
            if (!Directory.Exists(cacheDir))
            {
                Directory.CreateDirectory(cacheDir);
            }

            string targetPath = BuildCachePath(cacheDir, sourcePath, monitor, config);
            if (File.Exists(targetPath))
            {
                return targetPath;
            }

            Bitmap sourceBmp = LoadImageBitmap(sourcePath, logger);
            if (sourceBmp == null)
            {
                failedDecode = true;
                return null;
            }

            try
            {
                int dstW = monitor.Width;
                int dstH = monitor.Height;
                Color bgColor = config.GetBackgroundColor();

                using (Bitmap canvas = new Bitmap(dstW, dstH, PixelFormat.Format24bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(canvas))
                    {
                        g.Clear(bgColor);
                        g.CompositingMode = CompositingMode.SourceOver;
                        g.CompositingQuality = CompositingQuality.HighQuality;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.SmoothingMode = SmoothingMode.HighQuality;

                        float srcW = sourceBmp.Width;
                        float srcH = sourceBmp.Height;
                        float srcRatio = srcW / srcH;
                        float dstRatio = (float)dstW / (float)dstH;

                        using (ImageAttributes attrs = new ImageAttributes())
                        {
                            attrs.SetWrapMode(WrapMode.TileFlipXY);

                            if (config.FitMode == "contain")
                            {
                                float drawW;
                                float drawH;
                                if (srcRatio > dstRatio)
                                {
                                    drawW = dstW;
                                    drawH = dstW / srcRatio;
                                }
                                else
                                {
                                    drawH = dstH;
                                    drawW = dstH * srcRatio;
                                }

                                int x = (int)Math.Round((dstW - drawW) * 0.5f);
                                int y = (int)Math.Round((dstH - drawH) * 0.5f);
                                int w = Math.Max(1, Math.Min(dstW - x, (int)Math.Round(drawW)));
                                int h = Math.Max(1, Math.Min(dstH - y, (int)Math.Round(drawH)));
                                Rectangle destRect = new Rectangle(x, y, w, h);

                                g.DrawImage(sourceBmp, destRect, 0f, 0f, srcW, srcH, GraphicsUnit.Pixel, attrs);
                            }
                            else
                            {
                                float cropX = 0f;
                                float cropY = 0f;
                                float cropW = srcW;
                                float cropH = srcH;

                                if (srcRatio > dstRatio)
                                {
                                    cropH = srcH;
                                    cropW = srcH * dstRatio;
                                    if (cropW > srcW) cropW = srcW;
                                    cropX = (srcW - cropW) * (float)config.FocusX;
                                    if (cropX < 0f) cropX = 0f;
                                    if (cropX + cropW > srcW) cropX = srcW - cropW;
                                }
                                else
                                {
                                    cropW = srcW;
                                    cropH = srcW / dstRatio;
                                    if (cropH > srcH) cropH = srcH;
                                    cropY = (srcH - cropH) * (float)config.FocusY;
                                    if (cropY < 0f) cropY = 0f;
                                    if (cropY + cropH > srcH) cropY = srcH - cropH;
                                }

                                Rectangle destRect = new Rectangle(0, 0, dstW, dstH);
                                g.DrawImage(sourceBmp, destRect, cropX, cropY, cropW, cropH, GraphicsUnit.Pixel, attrs);
                            }
                        }
                    }

                    SaveJpegAtomic(canvas, targetPath, config.JpegQuality);
                }

                return targetPath;
            }
            catch (Exception ex)
            {
                logger.Error("渲染缓存失败 [" + sourcePath + "]: " + ex.Message);
                return null;
            }
            finally
            {
                sourceBmp.Dispose();
            }
        }

        public static string GeneratePreviewImage(string cacheDir, MonitorInfo monitor, string nonce, int jpegQuality)
        {
            if (!Directory.Exists(cacheDir))
            {
                Directory.CreateDirectory(cacheDir);
            }

            string fileName = string.Format(
                CultureInfo.InvariantCulture,
                "preview_m{0}_{1}x{2}_{3}.jpg",
                monitor.Number,
                monitor.Width,
                monitor.Height,
                nonce);
            string targetPath = Path.Combine(cacheDir, fileName);

            int w = monitor.Width;
            int h = monitor.Height;
            int minDim = Math.Min(w, h);
            Color baseColor = PreviewPalette[(Math.Max(1, monitor.Number) - 1) % PreviewPalette.Length];
            Color darkColor = Color.FromArgb(
                Math.Max(0, baseColor.R - 45),
                Math.Max(0, baseColor.G - 45),
                Math.Max(0, baseColor.B - 45));

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                    using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, w, h), baseColor, darkColor, 45f))
                    {
                        g.FillRectangle(bg, 0, 0, w, h);
                    }

                    int margin = Math.Max(12, minDim / 36);
                    int penW = Math.Max(3, minDim / 180);
                    using (Pen borderPen = new Pen(Color.FromArgb(215, 255, 255, 255), penW))
                    {
                        g.DrawRectangle(borderPen, margin, margin, w - margin * 2, h - margin * 2);
                    }

                    using (Pen gridPen = new Pen(Color.FromArgb(45, 255, 255, 255), 1f))
                    {
                        g.DrawLine(gridPen, w / 2, 0, w / 2, h);
                        g.DrawLine(gridPen, 0, h / 2, w, h / 2);
                    }

                    string numText = monitor.Number.ToString(CultureInfo.InvariantCulture);
                    float numSize = minDim * (numText.Length >= 2 ? 0.34f : 0.42f);
                    using (Font numFont = new Font("Segoe UI", numSize, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (StringFormat sf = new StringFormat())
                    using (Brush shadowBrush = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
                    using (Brush whiteBrush = new SolidBrush(Color.White))
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        RectangleF numRect = new RectangleF(0, h * 0.08f, w, h * 0.56f);
                        RectangleF shadowRect = new RectangleF(numRect.X + 4f, numRect.Y + 4f, numRect.Width, numRect.Height);
                        g.DrawString(numText, numFont, shadowBrush, shadowRect, sf);
                        g.DrawString(numText, numFont, whiteBrush, numRect, sf);
                    }

                    int scalePct = (int)Math.Round(monitor.DpiX * 100.0 / 96.0);
                    string titleLine = string.Format(
                        CultureInfo.InvariantCulture,
                        "显示器 #{0}{1}",
                        monitor.Number,
                        monitor.IsPrimary ? "  (主屏幕)" : string.Empty);
                    string detailLine1 = string.Format(
                        CultureInfo.InvariantCulture,
                        "分辨率: {0} x {1}    DPI: {2} ({3}%)",
                        w, h, monitor.DpiX, scalePct);
                    string detailLine2 = string.Format(
                        CultureInfo.InvariantCulture,
                        "坐标: ({0}, {1}) -> ({2}, {3})",
                        monitor.Rect.Left, monitor.Rect.Top, monitor.Rect.Right, monitor.Rect.Bottom);
                    string detailLine3 = "设备标识: " + monitor.GetShortDeviceId();

                    float infoSize = Math.Max(14f, minDim * 0.036f);
                    float smallSize = Math.Max(12f, minDim * 0.025f);
                    using (Font titleFont = new Font("Microsoft YaHei UI", infoSize * 1.25f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (Font infoFont = new Font("Microsoft YaHei UI", infoSize, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (Font idFont = new Font("Consolas", smallSize, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (StringFormat sf = new StringFormat())
                    using (Brush whiteBrush = new SolidBrush(Color.White))
                    using (Brush dimBrush = new SolidBrush(Color.FromArgb(225, 240, 245, 255)))
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Near;
                        sf.Trimming = StringTrimming.EllipsisCharacter;

                        float y = h * 0.63f;
                        g.DrawString(titleLine, titleFont, whiteBrush, new RectangleF(margin * 2, y, w - margin * 4, infoSize * 1.9f), sf);
                        y += infoSize * 1.9f;
                        g.DrawString(detailLine1, infoFont, dimBrush, new RectangleF(margin * 2, y, w - margin * 4, infoSize * 1.6f), sf);
                        y += infoSize * 1.6f;
                        g.DrawString(detailLine2, infoFont, dimBrush, new RectangleF(margin * 2, y, w - margin * 4, infoSize * 1.6f), sf);
                        y += infoSize * 1.8f;
                        g.DrawString(detailLine3, idFont, dimBrush, new RectangleF(margin * 2, y, w - margin * 4, smallSize * 2.4f), sf);
                    }
                }

                SaveJpegAtomic(bmp, targetPath, jpegQuality);
            }

            return targetPath;
        }

        public static void CleanupOldCache(string cacheDir, string wallpapersDir, List<MonitorInfo> activeMonitors, AppConfig config, HashSet<string> activeAppliedPaths, AppLogger logger)
        {
            if (!Directory.Exists(cacheDir))
            {
                return;
            }

            HashSet<string> keepPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (activeAppliedPaths != null)
            {
                foreach (string p in activeAppliedPaths)
                {
                    if (!string.IsNullOrEmpty(p))
                    {
                        keepPaths.Add(Path.GetFullPath(p));
                    }
                }
            }

            List<string> candidateDirs = new List<string>();
            List<DesktopFolderEntry> desktopFolders = ScanDesktopFolders(wallpapersDir);
            for (int i = 0; i < desktopFolders.Count; i++)
            {
                candidateDirs.Add(desktopFolders[i].FullPath);
            }
            string defDir = GetDefaultFolderPath(wallpapersDir);
            if (Directory.Exists(defDir))
            {
                candidateDirs.Add(defDir);
            }

            for (int m = 0; m < activeMonitors.Count; m++)
            {
                MonitorInfo mon = activeMonitors[m];
                for (int d = 0; d < candidateDirs.Count; d++)
                {
                    string src = FindSourceImage(candidateDirs[d], mon.Number, null);
                    if (src != null)
                    {
                        try
                        {
                            string expectedCache = BuildCachePath(cacheDir, src, mon, config);
                            keepPaths.Add(Path.GetFullPath(expectedCache));
                        }
                        catch
                        {
                        }
                    }
                }
            }

            int deleted = 0;
            try
            {
                string[] files = Directory.GetFiles(cacheDir);
                for (int i = 0; i < files.Length; i++)
                {
                    string full = Path.GetFullPath(files[i]);
                    if (keepPaths.Contains(full))
                    {
                        continue;
                    }

                    string ext = Path.GetExtension(full);
                    if (string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(ext, ".tmp", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            File.Delete(full);
                            deleted++;
                        }
                        catch
                        {
                            // 若 Explorer 仍短暂占用旧图，保留待下次清理
                        }
                    }
                }
            }
            catch
            {
            }

            if (deleted > 0 && logger != null)
            {
                logger.Info(string.Format(CultureInfo.InvariantCulture, "已安全清理 {0} 个过期缓存文件。", deleted));
            }
        }

        private static Bitmap LoadImageBitmap(string path, AppLogger logger)
        {
            string ext = Path.GetExtension(path);
            if (string.Equals(ext, ".webp", StringComparison.OrdinalIgnoreCase))
            {
                return LoadWebPWithWic(path, logger);
            }

            try
            {
                byte[] bytes;
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    bytes = new byte[fs.Length];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int read = fs.Read(bytes, offset, bytes.Length - offset);
                        if (read <= 0) break;
                        offset += read;
                    }
                }

                using (MemoryStream ms = new MemoryStream(bytes, false))
                using (Image img = Image.FromStream(ms, false, false))
                {
                    int orient = ReadExifOrientation(img);
                    Bitmap bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
                    bmp.SetResolution(96f, 96f);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.DrawImage(img, 0, 0, img.Width, img.Height);
                    }
                    ApplyExifOrientation(bmp, orient);
                    return bmp;
                }
            }
            catch (Exception ex)
            {
                logger.WarnOnce("load|" + path, string.Format(CultureInfo.InvariantCulture, "读取图片失败 [{0}]: {1}", path, ex.Message));
                return null;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Bitmap LoadWebPWithWic(string path, AppLogger logger)
        {
            try
            {
                byte[] bytes;
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    bytes = new byte[fs.Length];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int read = fs.Read(bytes, offset, bytes.Length - offset);
                        if (read <= 0) break;
                        offset += read;
                    }
                }

                using (MemoryStream ms = new MemoryStream(bytes, false))
                {
                    System.Windows.Media.Imaging.BitmapDecoder decoder = System.Windows.Media.Imaging.BitmapDecoder.Create(
                        ms,
                        System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                        System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);

                    if (decoder.Frames == null || decoder.Frames.Count == 0)
                    {
                        logger.WarnOnce("webp_empty|" + path, "WebP 图片不含有效帧，已跳过: " + path);
                        return null;
                    }

                    System.Windows.Media.Imaging.BitmapFrame frame = decoder.Frames[0];
                    int orient = TryReadWicOrientation(frame);

                    System.Windows.Media.Imaging.BitmapSource source = frame;
                    if (source.Format != System.Windows.Media.PixelFormats.Bgra32)
                    {
                        System.Windows.Media.Imaging.FormatConvertedBitmap converted = new System.Windows.Media.Imaging.FormatConvertedBitmap();
                        converted.BeginInit();
                        converted.Source = source;
                        converted.DestinationFormat = System.Windows.Media.PixelFormats.Bgra32;
                        converted.EndInit();
                        source = converted;
                    }

                    int w = source.PixelWidth;
                    int h = source.PixelHeight;
                    if (w <= 0 || h <= 0)
                    {
                        return null;
                    }

                    Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                    bmp.SetResolution(96f, 96f);
                    BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                    try
                    {
                        source.CopyPixels(new System.Windows.Int32Rect(0, 0, w, h), data.Scan0, data.Stride * h, data.Stride);
                    }
                    finally
                    {
                        bmp.UnlockBits(data);
                    }

                    ApplyExifOrientation(bmp, orient);
                    return bmp;
                }
            }
            catch (NotSupportedException ex)
            {
                logger.WarnOnce(
                    "webp_codec|" + path,
                    "无法解码 .webp 图片，可能缺少 Microsoft Store「WebP 映像扩展」组件，已跳过: " + path + " (" + ex.Message + ")");
                return null;
            }
            catch (FileFormatException ex)
            {
                logger.WarnOnce(
                    "webp_format|" + path,
                    "WebP 图片格式异常或缺少「WebP 映像扩展」，已跳过: " + path + " (" + ex.Message + ")");
                return null;
            }
            catch (COMException ex)
            {
                if (ex.ErrorCode == unchecked((int)0x88982F50))
                {
                    logger.WarnOnce(
                        "webp_codec_com",
                        "系统未安装 Microsoft Store「WebP 映像扩展」（WIC 错误 0x88982F50），已跳过 .webp 文件: " + path);
                }
                else
                {
                    logger.WarnOnce("webp_com|" + path, "WIC 解码 .webp 失败，已跳过: " + path + " (" + ex.Message + ")");
                }
                return null;
            }
            catch (Exception ex)
            {
                logger.WarnOnce("webp_err|" + path, "读取 .webp 图片失败，已跳过: " + path + " (" + ex.Message + ")");
                return null;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int TryReadWicOrientation(System.Windows.Media.Imaging.BitmapFrame frame)
        {
            try
            {
                System.Windows.Media.Imaging.BitmapMetadata meta = frame.Metadata as System.Windows.Media.Imaging.BitmapMetadata;
                if (meta != null)
                {
                    object val = null;
                    if (meta.ContainsQuery("/app1/ifd/{ushort=274}"))
                    {
                        val = meta.GetQuery("/app1/ifd/{ushort=274}");
                    }
                    else if (meta.ContainsQuery("/ifd/{ushort=274}"))
                    {
                        val = meta.GetQuery("/ifd/{ushort=274}");
                    }

                    if (val is ushort)
                    {
                        return (ushort)val;
                    }
                    if (val is short)
                    {
                        return (short)val;
                    }
                }
            }
            catch
            {
            }
            return 1;
        }

        private static int ReadExifOrientation(Image img)
        {
            const int orientationTag = 0x0112;
            try
            {
                int[] ids = img.PropertyIdList;
                if (ids == null) return 1;
                bool found = false;
                for (int i = 0; i < ids.Length; i++)
                {
                    if (ids[i] == orientationTag)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) return 1;

                PropertyItem prop = img.GetPropertyItem(orientationTag);
                if (prop != null && prop.Value != null && prop.Value.Length >= 2)
                {
                    return BitConverter.ToUInt16(prop.Value, 0);
                }
            }
            catch
            {
            }
            return 1;
        }

        private static void ApplyExifOrientation(Bitmap bmp, int orientation)
        {
            switch (orientation)
            {
                case 2: bmp.RotateFlip(RotateFlipType.RotateNoneFlipX); break;
                case 3: bmp.RotateFlip(RotateFlipType.Rotate180FlipNone); break;
                case 4: bmp.RotateFlip(RotateFlipType.Rotate180FlipX); break;
                case 5: bmp.RotateFlip(RotateFlipType.Rotate90FlipX); break;
                case 6: bmp.RotateFlip(RotateFlipType.Rotate90FlipNone); break;
                case 7: bmp.RotateFlip(RotateFlipType.Rotate270FlipX); break;
                case 8: bmp.RotateFlip(RotateFlipType.Rotate270FlipNone); break;
                default: break;
            }
        }

        private static void SaveJpegAtomic(Bitmap bmp, string targetPath, int quality)
        {
            ImageCodecInfo jpegCodec = FindJpegCodec();
            if (jpegCodec == null)
            {
                throw new InvalidOperationException("未找到 JPEG 图像编码器。");
            }

            string tmpPath = targetPath + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".tmp";
            try
            {
                using (EncoderParameters ep = new EncoderParameters(1))
                using (EncoderParameter qp = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality))
                {
                    ep.Param[0] = qp;
                    using (FileStream fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        bmp.Save(fs, jpegCodec, ep);
                        fs.Flush(true);
                    }
                }

                if (File.Exists(targetPath))
                {
                    File.Delete(targetPath);
                }
                File.Move(tmpPath, targetPath);
            }
            catch
            {
                try
                {
                    if (File.Exists(tmpPath))
                    {
                        File.Delete(tmpPath);
                    }
                }
                catch
                {
                }
                throw;
            }
        }

        private static ImageCodecInfo FindJpegCodec()
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
            for (int i = 0; i < codecs.Length; i++)
            {
                if (codecs[i].FormatID == ImageFormat.Jpeg.Guid)
                {
                    return codecs[i];
                }
            }
            return null;
        }

        private static string ComputeSha256Hex10(string input)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder sb = new StringBuilder(10);
                for (int i = 0; i < 5; i++)
                {
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                }
                return sb.ToString();
            }
        }
    }

    internal sealed class WallpaperComClient : IDisposable
    {
        private readonly AppLogger _logger;
        private DesktopWallpaperInterop.IDesktopWallpaper _instance;

        public WallpaperComClient(AppLogger logger)
        {
            _logger = logger;
        }

        private DesktopWallpaperInterop.IDesktopWallpaper GetInstance()
        {
            if (_instance == null)
            {
                Type comType = Type.GetTypeFromCLSID(DesktopWallpaperInterop.CLSID_DesktopWallpaper, true);
                _instance = (DesktopWallpaperInterop.IDesktopWallpaper)Activator.CreateInstance(comType);
            }
            return _instance;
        }

        public void ResetInstance()
        {
            if (_instance != null)
            {
                try
                {
                    Marshal.FinalReleaseComObject(_instance);
                }
                catch
                {
                }
                _instance = null;
            }
        }

        private static bool IsDisconnectHResult(int hr)
        {
            return hr == unchecked((int)0x800706BA) ||
                   hr == unchecked((int)0x80010108) ||
                   hr == unchecked((int)0x80010105) ||
                   hr == unchecked((int)0x800706BE) ||
                   hr == unchecked((int)0x800706BF);
        }

        public List<MonitorInfo> GetActiveMonitors()
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    DesktopWallpaperInterop.IDesktopWallpaper wall = GetInstance();
                    uint count;
                    int hr = wall.GetMonitorDevicePathCount(out count);
                    if (hr != 0)
                    {
                        if (attempt == 0 && IsDisconnectHResult(hr))
                        {
                            _logger.Warn(string.Format(CultureInfo.InvariantCulture, "COM 连接断开 (0x{0:X8})，重建 IDesktopWallpaper 并重试枚举显示器。", hr));
                            ResetInstance();
                            continue;
                        }
                        _logger.Error(string.Format(CultureInfo.InvariantCulture, "GetMonitorDevicePathCount 失败: 0x{0:X8}", hr));
                        return new List<MonitorInfo>();
                    }

                    List<MonitorInfo> active = new List<MonitorInfo>();
                    for (uint i = 0; i < count; i++)
                    {
                        string path = null;
                        IntPtr ptr = IntPtr.Zero;
                        try
                        {
                            hr = wall.GetMonitorDevicePathAt(i, out ptr);
                            if (hr != 0)
                            {
                                if (attempt == 0 && IsDisconnectHResult(hr))
                                {
                                    throw new COMException("COM disconnected", hr);
                                }
                                continue;
                            }
                            if (ptr != IntPtr.Zero)
                            {
                                path = Marshal.PtrToStringUni(ptr);
                            }
                        }
                        finally
                        {
                            if (ptr != IntPtr.Zero)
                            {
                                Marshal.FreeCoTaskMem(ptr);
                            }
                        }

                        if (string.IsNullOrEmpty(path))
                        {
                            continue;
                        }

                        NativeMethods.RECT rect;
                        hr = wall.GetMonitorRECT(path, out rect);
                        if (hr != 0)
                        {
                            if (attempt == 0 && IsDisconnectHResult(hr))
                            {
                                throw new COMException("COM disconnected", hr);
                            }
                            continue;
                        }

                        if (rect.Width <= 0 || rect.Height <= 0)
                        {
                            continue;
                        }

                        uint dpiX = 96;
                        bool isPrimary = (rect.Left == 0 && rect.Top == 0);
                        try
                        {
                            NativeMethods.RECT copyRect = rect;
                            IntPtr hMon = NativeMethods.MonitorFromRect(ref copyRect, NativeMethods.MONITOR_DEFAULTTONEAREST);
                            if (hMon != IntPtr.Zero)
                            {
                                uint dx;
                                uint dy;
                                if (NativeMethods.GetDpiForMonitor(hMon, NativeMethods.MDT_EFFECTIVE_DPI, out dx, out dy) == 0 && dx > 0)
                                {
                                    dpiX = dx;
                                }

                                NativeMethods.MONITORINFO mi = new NativeMethods.MONITORINFO();
                                mi.cbSize = Marshal.SizeOf(typeof(NativeMethods.MONITORINFO));
                                if (NativeMethods.GetMonitorInfo(hMon, ref mi))
                                {
                                    isPrimary = (mi.dwFlags & NativeMethods.MONITORINFOF_PRIMARY) != 0;
                                }
                            }
                        }
                        catch
                        {
                        }

                        MonitorInfo info = new MonitorInfo();
                        info.DevicePath = path;
                        info.Rect = rect;
                        info.DpiX = dpiX;
                        info.IsPrimary = isPrimary;
                        active.Add(info);
                    }

                    return active;
                }
                catch (COMException ex)
                {
                    if (attempt == 0 && IsDisconnectHResult(ex.ErrorCode))
                    {
                        _logger.Warn(string.Format(CultureInfo.InvariantCulture, "枚举显示器遇到断开异常 (0x{0:X8})，正在重建 COM 实例。", ex.ErrorCode));
                        ResetInstance();
                        continue;
                    }
                    _logger.Error("枚举显示器异常: " + ex.Message);
                    return new List<MonitorInfo>();
                }
                catch (Exception ex)
                {
                    _logger.Error("枚举显示器失败: " + ex.Message);
                    return new List<MonitorInfo>();
                }
            }

            return new List<MonitorInfo>();
        }

        public bool EnsurePosition(string fitMode)
        {
            int targetPos = string.Equals(fitMode, "contain", StringComparison.OrdinalIgnoreCase)
                ? DesktopWallpaperInterop.DWPOS_FIT
                : DesktopWallpaperInterop.DWPOS_FILL;

            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    DesktopWallpaperInterop.IDesktopWallpaper wall = GetInstance();
                    int currentPos;
                    int hr = wall.GetPosition(out currentPos);
                    if (hr != 0)
                    {
                        if (attempt == 0 && IsDisconnectHResult(hr))
                        {
                            ResetInstance();
                            continue;
                        }
                        _logger.Warn(string.Format(CultureInfo.InvariantCulture, "GetPosition 失败: 0x{0:X8}", hr));
                        return false;
                    }

                    if (currentPos == targetPos)
                    {
                        return true;
                    }

                    hr = wall.SetPosition(targetPos);
                    if (hr != 0)
                    {
                        if (attempt == 0 && IsDisconnectHResult(hr))
                        {
                            ResetInstance();
                            continue;
                        }
                        _logger.Warn(string.Format(CultureInfo.InvariantCulture, "SetPosition({0}) 失败: 0x{1:X8}", targetPos, hr));
                        return false;
                    }

                    _logger.Info(string.Format(
                        CultureInfo.InvariantCulture,
                        "已将壁纸模式从 {0} 调整为 {1} ({2})。",
                        currentPos, targetPos, fitMode));
                    return true;
                }
                catch (COMException ex)
                {
                    if (attempt == 0 && IsDisconnectHResult(ex.ErrorCode))
                    {
                        ResetInstance();
                        continue;
                    }
                    _logger.Error("设置壁纸位置模式异常: " + ex.Message);
                    return false;
                }
                catch (Exception ex)
                {
                    _logger.Error("设置壁纸位置模式失败: " + ex.Message);
                    return false;
                }
            }

            return false;
        }

        public bool SetWallpaper(string devicePath, string imagePath)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    DesktopWallpaperInterop.IDesktopWallpaper wall = GetInstance();
                    int hr = wall.SetWallpaper(devicePath, imagePath);
                    if (hr == 0)
                    {
                        return true;
                    }

                    if (attempt == 0 && IsDisconnectHResult(hr))
                    {
                        _logger.Warn(string.Format(CultureInfo.InvariantCulture, "SetWallpaper 遇到断开错误 (0x{0:X8})，重建 COM 并重试一次。", hr));
                        ResetInstance();
                        continue;
                    }

                    _logger.Warn(string.Format(CultureInfo.InvariantCulture, "SetWallpaper 失败 (0x{0:X8}): {1}", hr, imagePath));
                    return false;
                }
                catch (COMException ex)
                {
                    if (attempt == 0 && IsDisconnectHResult(ex.ErrorCode))
                    {
                        ResetInstance();
                        continue;
                    }
                    _logger.Error("SetWallpaper 异常: " + ex.Message);
                    return false;
                }
                catch (Exception ex)
                {
                    _logger.Error("SetWallpaper 失败: " + ex.Message);
                    return false;
                }
            }

            return false;
        }

        public void Dispose()
        {
            ResetInstance();
        }
    }

    internal sealed class OsdWindow : Form
    {
        private bool _isShown;
        private Bitmap _cachedBitmap;
        private int _lastX;
        private int _lastY;
        private int _lastW;
        private int _lastH;

        public OsdWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            DoubleBuffered = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style = NativeMethods.WS_POPUP;
                cp.Style &= ~NativeMethods.WS_VISIBLE;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED |
                              NativeMethods.WS_EX_TRANSPARENT |
                              NativeMethods.WS_EX_TOPMOST |
                              NativeMethods.WS_EX_TOOLWINDOW |
                              NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
            {
                m.Result = new IntPtr(NativeMethods.MA_NOACTIVATE);
                return;
            }
            if (m.Msg == NativeMethods.WM_NCHITTEST)
            {
                m.Result = new IntPtr(NativeMethods.HTTRANSPARENT);
                return;
            }
            base.WndProc(ref m);
        }

        public void ShowTextCentered(string text, MonitorInfo monitor, byte alpha)
        {
            IntPtr hwnd = Handle;
            float scale = monitor.DpiX / 96.0f;
            if (scale < 0.75f) scale = 1.0f;
            if (scale > 4.0f) scale = 4.0f;

            DisposeBitmap();
            _cachedBitmap = RenderOsdBitmap(text, monitor.Width, scale);
            _lastW = _cachedBitmap.Width;
            _lastH = _cachedBitmap.Height;
            _lastX = monitor.Rect.Left + (monitor.Width - _lastW) / 2;
            _lastY = monitor.Rect.Top + (monitor.Height - _lastH) / 2;

            PushLayeredBitmap(hwnd, _cachedBitmap, _lastX, _lastY, alpha);

            if (!_isShown)
            {
                NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOWNOACTIVATE);
                _isShown = true;
            }
            NativeMethods.SetWindowPos(
                hwnd,
                NativeMethods.HWND_TOPMOST,
                _lastX,
                _lastY,
                _lastW,
                _lastH,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }

        public void UpdateAlpha(byte alpha)
        {
            if (!_isShown || _cachedBitmap == null || IsDisposed || !IsHandleCreated)
            {
                return;
            }
            PushLayeredBitmap(Handle, _cachedBitmap, _lastX, _lastY, alpha);
        }

        public void HideOsd()
        {
            if (_isShown && IsHandleCreated && !IsDisposed)
            {
                NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
            }
            _isShown = false;
            DisposeBitmap();
        }

        private void DisposeBitmap()
        {
            if (_cachedBitmap != null)
            {
                _cachedBitmap.Dispose();
                _cachedBitmap = null;
            }
        }

        private static Bitmap RenderOsdBitmap(string text, int monitorWidth, float scale)
        {
            float fontSize = 26f * scale;
            float padX = 34f * scale;
            float padY = 18f * scale;
            float shadowPad = 8f * scale;
            float maxBoxW = Math.Max(200f * scale, monitorWidth * 0.78f);
            float minBoxW = 190f * scale;
            float maxTextW = Math.Max(80f, maxBoxW - padX * 2f);

            using (Font font = new Font("Microsoft YaHei UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;

                SizeF measured;
                using (Bitmap tmp = new Bitmap(1, 1, PixelFormat.Format32bppPArgb))
                using (Graphics tg = Graphics.FromImage(tmp))
                {
                    tg.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    measured = tg.MeasureString(text, font, (int)Math.Ceiling(maxTextW), sf);
                }

                float boxW = Math.Max(minBoxW, Math.Min(maxBoxW, measured.Width + padX * 2f + 4f * scale));
                float boxH = Math.Max(64f * scale, measured.Height + padY * 2f + 2f * scale);
                int canvasW = (int)Math.Ceiling(boxW + shadowPad * 2f);
                int canvasH = (int)Math.Ceiling(boxH + shadowPad * 2f);

                Bitmap bmp = new Bitmap(canvasW, canvasH, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                    RectangleF boxRect = new RectangleF(shadowPad, shadowPad, boxW, boxH);
                    float radius = Math.Min(18f * scale, boxH * 0.35f);

                    for (int s = 3; s >= 1; s--)
                    {
                        float expand = s * 1.8f * scale;
                        RectangleF sr = new RectangleF(boxRect.X - expand * 0.5f, boxRect.Y + expand * 0.35f, boxRect.Width + expand, boxRect.Height + expand * 0.6f);
                        using (GraphicsPath sp = CreateRoundedRect(sr, radius + expand * 0.3f))
                        using (Brush sb = new SolidBrush(Color.FromArgb(20, 0, 0, 0)))
                        {
                            g.FillPath(sb, sp);
                        }
                    }

                    using (GraphicsPath path = CreateRoundedRect(boxRect, radius))
                    using (Brush bg = new SolidBrush(Color.FromArgb(222, 24, 26, 34)))
                    using (Pen border = new Pen(Color.FromArgb(75, 255, 255, 255), Math.Max(1f, 1.2f * scale)))
                    {
                        g.FillPath(bg, path);
                        g.DrawPath(border, path);
                    }

                    RectangleF textRect = new RectangleF(boxRect.X + padX * 0.5f, boxRect.Y, boxRect.Width - padX, boxRect.Height);
                    using (Brush fg = new SolidBrush(Color.FromArgb(248, 255, 255, 255)))
                    {
                        g.DrawString(text, font, fg, textRect, sf);
                    }
                }

                return bmp;
            }
        }

        private static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        private static void PushLayeredBitmap(IntPtr hwnd, Bitmap bmp, int x, int y, byte alpha)
        {
            IntPtr screenDc = IntPtr.Zero;
            IntPtr memDc = IntPtr.Zero;
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                screenDc = NativeMethods.GetDC(IntPtr.Zero);
                memDc = NativeMethods.CreateCompatibleDC(screenDc);
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                NativeMethods.POINT dst = new NativeMethods.POINT(x, y);
                NativeMethods.SIZE size = new NativeMethods.SIZE(bmp.Width, bmp.Height);
                NativeMethods.POINT src = new NativeMethods.POINT(0, 0);
                NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = alpha;
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                NativeMethods.UpdateLayeredWindow(hwnd, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, NativeMethods.ULW_ALPHA);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero && memDc != IntPtr.Zero)
                {
                    NativeMethods.SelectObject(memDc, oldBitmap);
                }
                if (hBitmap != IntPtr.Zero)
                {
                    NativeMethods.DeleteObject(hBitmap);
                }
                if (memDc != IntPtr.Zero)
                {
                    NativeMethods.DeleteDC(memDc);
                }
                if (screenDc != IntPtr.Zero)
                {
                    NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeBitmap();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class OsdManager : IDisposable
    {
        private readonly List<OsdWindow> _pool = new List<OsdWindow>();
        private readonly System.Windows.Forms.Timer _holdTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer _fadeTimer = new System.Windows.Forms.Timer();
        private int _fadeStep;
        private int _activeCount;
        private const int FadeSteps = 7;

        public OsdManager()
        {
            _holdTimer.Tick += OnHoldTimerTick;
            _fadeTimer.Interval = 18;
            _fadeTimer.Tick += OnFadeTimerTick;
        }

        public void Show(string text, List<MonitorInfo> activeMonitors, string positionMode, int durationMs)
        {
            if (activeMonitors == null || activeMonitors.Count == 0)
            {
                return;
            }

            List<MonitorInfo> targets = ResolveTargetMonitors(activeMonitors, positionMode);
            if (targets.Count == 0)
            {
                return;
            }

            _holdTimer.Stop();
            _fadeTimer.Stop();
            _fadeStep = 0;

            while (_pool.Count < targets.Count)
            {
                OsdWindow win = new OsdWindow();
                IntPtr h = win.Handle;
                GC.KeepAlive(h);
                _pool.Add(win);
            }

            for (int i = 0; i < targets.Count; i++)
            {
                _pool[i].ShowTextCentered(text, targets[i], 255);
            }

            for (int i = targets.Count; i < _pool.Count; i++)
            {
                _pool[i].HideOsd();
            }

            _activeCount = targets.Count;
            _holdTimer.Interval = Math.Max(100, durationMs);
            _holdTimer.Start();
        }

        public void HideAll()
        {
            _holdTimer.Stop();
            _fadeTimer.Stop();
            for (int i = 0; i < _pool.Count; i++)
            {
                _pool[i].HideOsd();
            }
            _activeCount = 0;
        }

        private void OnHoldTimerTick(object sender, EventArgs e)
        {
            _holdTimer.Stop();
            if (_activeCount <= 0)
            {
                return;
            }
            _fadeStep = 0;
            _fadeTimer.Start();
        }

        private void OnFadeTimerTick(object sender, EventArgs e)
        {
            _fadeStep++;
            if (_fadeStep >= FadeSteps)
            {
                HideAll();
                return;
            }

            byte alpha = (byte)Math.Max(0, (int)Math.Round(255.0 * (1.0 - (double)_fadeStep / (double)FadeSteps)));
            for (int i = 0; i < _activeCount && i < _pool.Count; i++)
            {
                _pool[i].UpdateAlpha(alpha);
            }
        }

        private static List<MonitorInfo> ResolveTargetMonitors(List<MonitorInfo> activeMonitors, string mode)
        {
            List<MonitorInfo> targets = new List<MonitorInfo>();
            if (string.Equals(mode, "all", StringComparison.OrdinalIgnoreCase))
            {
                targets.AddRange(activeMonitors);
                return targets;
            }

            if (string.Equals(mode, "primary", StringComparison.OrdinalIgnoreCase))
            {
                MonitorInfo primary = FindPrimaryMonitor(activeMonitors);
                if (primary != null) targets.Add(primary);
                return targets;
            }

            MonitorInfo current = FindCurrentMonitor(activeMonitors);
            if (current != null) targets.Add(current);
            return targets;
        }

        private static MonitorInfo FindPrimaryMonitor(List<MonitorInfo> monitors)
        {
            for (int i = 0; i < monitors.Count; i++)
            {
                if (monitors[i].IsPrimary) return monitors[i];
            }
            for (int i = 0; i < monitors.Count; i++)
            {
                if (monitors[i].Rect.Left == 0 && monitors[i].Rect.Top == 0) return monitors[i];
            }
            return monitors[0];
        }

        private static MonitorInfo FindCurrentMonitor(List<MonitorInfo> monitors)
        {
            try
            {
                IntPtr fg = NativeMethods.GetForegroundWindow();
                if (fg != IntPtr.Zero && !NativeMethods.IsIconic(fg))
                {
                    IntPtr hMon = NativeMethods.MonitorFromWindow(fg, NativeMethods.MONITOR_DEFAULTTONEAREST);
                    MonitorInfo matched = MatchByHMonitor(hMon, monitors);
                    if (matched != null) return matched;
                }
            }
            catch
            {
            }

            try
            {
                NativeMethods.POINT pt;
                if (NativeMethods.GetCursorPos(out pt))
                {
                    IntPtr hMon = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);
                    MonitorInfo matched = MatchByHMonitor(hMon, monitors);
                    if (matched != null) return matched;
                }
            }
            catch
            {
            }

            return FindPrimaryMonitor(monitors);
        }

        private static MonitorInfo MatchByHMonitor(IntPtr hMon, List<MonitorInfo> monitors)
        {
            if (hMon == IntPtr.Zero) return null;
            NativeMethods.MONITORINFO mi = new NativeMethods.MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(NativeMethods.MONITORINFO));
            if (!NativeMethods.GetMonitorInfo(hMon, ref mi))
            {
                return null;
            }

            for (int i = 0; i < monitors.Count; i++)
            {
                MonitorInfo m = monitors[i];
                if (m.Rect.Left == mi.rcMonitor.Left &&
                    m.Rect.Top == mi.rcMonitor.Top &&
                    m.Rect.Right == mi.rcMonitor.Right &&
                    m.Rect.Bottom == mi.rcMonitor.Bottom)
                {
                    return m;
                }
            }

            int cx = (mi.rcMonitor.Left + mi.rcMonitor.Right) / 2;
            int cy = (mi.rcMonitor.Top + mi.rcMonitor.Bottom) / 2;
            for (int i = 0; i < monitors.Count; i++)
            {
                MonitorInfo m = monitors[i];
                if (cx >= m.Rect.Left && cx < m.Rect.Right && cy >= m.Rect.Top && cy < m.Rect.Bottom)
                {
                    return m;
                }
            }

            return null;
        }

        public void Dispose()
        {
            _holdTimer.Stop();
            _holdTimer.Dispose();
            _fadeTimer.Stop();
            _fadeTimer.Dispose();
            for (int i = 0; i < _pool.Count; i++)
            {
                _pool[i].HideOsd();
                _pool[i].Dispose();
            }
            _pool.Clear();
        }
    }

    internal static class TrayIconFactory
    {
        public static IntPtr CreateDesktopNumberIconHandle(int desktopIndex, bool paused)
        {
            int size = GetIconSize();
            string label = desktopIndex >= 100
                ? "99+"
                : Math.Max(1, desktopIndex).ToString(CultureInfo.InvariantCulture);

            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                Color c1 = paused ? Color.FromArgb(118, 124, 134) : Color.FromArgb(30, 126, 232);
                Color c2 = paused ? Color.FromArgb(84, 88, 96) : Color.FromArgb(18, 86, 178);
                RectangleF rect = new RectangleF(0.5f, 0.5f, size - 1f, size - 1f);
                float radius = Math.Max(3f, size * 0.22f);

                using (GraphicsPath path = CreateRounded(rect, radius))
                using (LinearGradientBrush bg = new LinearGradientBrush(rect, c1, c2, 90f))
                using (Pen border = new Pen(Color.FromArgb(85, 255, 255, 255), 1f))
                {
                    g.FillPath(bg, path);
                    g.DrawPath(border, path);
                }

                float fontSize;
                if (label.Length == 1)
                {
                    fontSize = size * 0.78f;
                }
                else if (label.Length == 2)
                {
                    fontSize = size * 0.62f;
                }
                else
                {
                    fontSize = size * 0.46f;
                }

                using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags |= StringFormatFlags.NoWrap;

                    float maxW = size * 0.90f;
                    Font chosen = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
                    try
                    {
                        while (fontSize > 7f && g.MeasureString(label, chosen, 200, sf).Width > maxW)
                        {
                            chosen.Dispose();
                            fontSize -= 0.75f;
                            chosen = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
                        }

                        using (Brush white = new SolidBrush(Color.White))
                        {
                            float yOffset = label.Length == 1 ? -size * 0.02f : 0f;
                            g.DrawString(label, chosen, white, new RectangleF(0f, yOffset, size, size), sf);
                        }
                    }
                    finally
                    {
                        chosen.Dispose();
                    }
                }

                return bmp.GetHicon();
            }
        }

        public static IntPtr CreateStaticMultiScreenIconHandle(bool paused)
        {
            int size = GetIconSize();
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                Color back = paused ? Color.FromArgb(128, 134, 144) : Color.FromArgb(24, 108, 204);
                Color front = paused ? Color.FromArgb(172, 178, 188) : Color.FromArgb(56, 178, 232);
                float pad = Math.Max(1f, size * 0.08f);
                float bw = size * 0.58f;
                float bh = size * 0.44f;

                using (GraphicsPath p1 = CreateRounded(new RectangleF(pad, pad, bw, bh), Math.Max(2f, size * 0.1f)))
                using (Brush b1 = new SolidBrush(back))
                using (Pen pen1 = new Pen(Color.White, 1f))
                {
                    g.FillPath(b1, p1);
                    g.DrawPath(pen1, p1);
                }

                using (GraphicsPath p2 = CreateRounded(new RectangleF(size - pad - bw, size - pad - bh - size * 0.10f, bw, bh), Math.Max(2f, size * 0.1f)))
                using (Brush b2 = new SolidBrush(front))
                using (Pen pen2 = new Pen(Color.White, 1f))
                {
                    g.FillPath(b2, p2);
                    g.DrawPath(pen2, p2);
                }

                float standY = size - pad - size * 0.08f;
                using (Pen stand = new Pen(Color.White, Math.Max(1.2f, size * 0.07f)))
                {
                    g.DrawLine(stand, size * 0.48f, standY, size * 0.78f, standY);
                }

                return bmp.GetHicon();
            }
        }

        private static int GetIconSize()
        {
            int sz = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSMICON);
            if (sz < 16) sz = 16;
            if (sz > 64) sz = 64;
            return sz;
        }

        private static GraphicsPath CreateRounded(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class MessageHostForm : Form
    {
        private readonly int _wmTaskbarCreated;
        private readonly Action _onDisplayChange;
        private readonly Action _onTaskbarCreated;

        public MessageHostForm(Action onDisplayChange, Action onTaskbarCreated)
        {
            _onDisplayChange = onDisplayChange;
            _onTaskbarCreated = onTaskbarCreated;
            _wmTaskbarCreated = NativeMethods.RegisterWindowMessage("TaskbarCreated");

            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            Size = new Size(1, 1);
            Text = "MultiMonitorVDWallpaper_Host";
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style &= ~NativeMethods.WS_VISIBLE;
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_DISPLAYCHANGE)
            {
                if (_onDisplayChange != null)
                {
                    _onDisplayChange();
                }
            }
            else if (_wmTaskbarCreated != 0 && m.Msg == _wmTaskbarCreated)
            {
                if (_onTaskbarCreated != null)
                {
                    _onTaskbarCreated();
                }
            }
            base.WndProc(ref m);
        }
    }

    internal sealed class WallpaperApp : ApplicationContext
    {
        private const string AutoStartRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AutoStartValueName = "MultiMonitorVDWallpaper";

        private readonly string _baseDir;
        private readonly string _wallpapersDir;
        private readonly string _cacheDir;
        private readonly AppLogger _logger;
        private readonly AppConfig _config;
        private readonly uint _sessionId;
        private readonly WallpaperComClient _comClient;
        private readonly OsdManager _osdManager;
        private readonly MessageHostForm _messageForm;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;

        private readonly System.Windows.Forms.Timer _switchTimer;
        private readonly System.Windows.Forms.Timer _displayTimer;

        private VirtualDesktopWatcher _watcher;
        private DesktopState _currentState;
        private DesktopState _pendingState;
        private List<MonitorInfo> _activeMonitors = new List<MonitorInfo>();
        private readonly Dictionary<string, string> _lastAppliedPathByDevice = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private Icon _trayIconObj;
        private IntPtr _trayHicon = IntPtr.Zero;
        private int _lastTrayIconIndex = -1;
        private bool _lastTrayIconShowNum = true;
        private bool _lastTrayIconPaused;
        private bool _previewMode;
        private bool _hasInitializedTrayIcon;
        private bool _exiting;

        private ToolStripMenuItem _miStatus;
        private ToolStripMenuItem _miPreview;
        private ToolStripMenuItem _miRestore;
        private ToolStripMenuItem _miFitCover;
        private ToolStripMenuItem _miFitContain;
        private ToolStripMenuItem _miFocusCenter;
        private ToolStripMenuItem _miFocusUpper;
        private ToolStripMenuItem _miFocusTop;
        private ToolStripMenuItem _miMissingKeep;
        private ToolStripMenuItem _miMissingDefault;
        private ToolStripMenuItem _miOsdEnabled;
        private ToolStripMenuItem _miOsdCurrent;
        private ToolStripMenuItem _miOsdPrimary;
        private ToolStripMenuItem _miOsdAll;
        private ToolStripMenuItem _miOsd500;
        private ToolStripMenuItem _miOsd800;
        private ToolStripMenuItem _miOsd1500;
        private ToolStripMenuItem _miTrayNumber;
        private ToolStripMenuItem _miPause;
        private ToolStripMenuItem _miAutoStart;

        public WallpaperApp()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _wallpapersDir = Path.Combine(_baseDir, "wallpapers");
            _cacheDir = Path.Combine(_baseDir, "cache");
            _logger = new AppLogger(Path.Combine(_baseDir, "app.log"));
            _config = new AppConfig(Path.Combine(_baseDir, "config.ini"));
            _sessionId = VirtualDesktopReader.GetCurrentSessionId();
            _comClient = new WallpaperComClient(_logger);
            _osdManager = new OsdManager();

            _switchTimer = new System.Windows.Forms.Timer();
            _switchTimer.Tick += OnSwitchTimerTick;

            _displayTimer = new System.Windows.Forms.Timer();
            _displayTimer.Interval = 450;
            _displayTimer.Tick += OnDisplayTimerTick;

            _messageForm = new MessageHostForm(ScheduleDisplayRescan, OnTaskbarCreated);
            IntPtr h = _messageForm.Handle;
            GC.KeepAlive(h);

            _menu = BuildContextMenu();
            _notifyIcon = new NotifyIcon();
            _notifyIcon.ContextMenuStrip = _menu;
            _notifyIcon.DoubleClick += OnTrayDoubleClick;

            SystemEvents.DisplaySettingsChanged += OnSystemDisplaySettingsChanged;

            Initialize();
        }

        private void Initialize()
        {
            bool existed = _config.Load(_logger);
            _currentState = VirtualDesktopReader.ReadState(_sessionId);
            _logger.Info(string.Format(
                CultureInfo.InvariantCulture,
                "程序启动 (Session={0})，当前桌面 {1}/{2}。",
                _sessionId, _currentState.Index, _currentState.Total));

            EnsureDirectoryStructure(existed);

            if (!Directory.Exists(_cacheDir))
            {
                Directory.CreateDirectory(_cacheDir);
            }

            _comClient.EnsurePosition(_config.FitMode);
            RescanMonitors(true);

            if (!existed)
            {
                _config.Save(_logger);
            }

            if (!_config.Paused)
            {
                ApplyCurrentDesktopWallpapers(true, true);
            }

            UpdateTrayVisuals(true);
            _notifyIcon.Visible = true;

            _watcher = new VirtualDesktopWatcher(
                _sessionId,
                _currentState,
                GetPollInterval,
                OnWatcherStateChanged,
                _logger);
            _watcher.Start();
        }

        private int GetPollInterval()
        {
            return _config.PollIntervalMs;
        }

        private void EnsureDirectoryStructure(bool configExisted)
        {
            bool wallpapersExisted = Directory.Exists(_wallpapersDir);
            if (!wallpapersExisted)
            {
                Directory.CreateDirectory(_wallpapersDir);
            }

            string defaultDir = ImageProcessor.GetDefaultFolderPath(_wallpapersDir);
            if (!Directory.Exists(defaultDir))
            {
                Directory.CreateDirectory(defaultDir);
            }

            List<DesktopFolderEntry> existing = ImageProcessor.ScanDesktopFolders(_wallpapersDir);
            if (!configExisted || !wallpapersExisted || existing.Count == 0)
            {
                int targetCount = Math.Max(1, Math.Max(_currentState.Total, _config.InitialDesktopCount));
                for (int i = 1; i <= targetCount; i++)
                {
                    string dir = ImageProcessor.GetDesktopFolderPath(_wallpapersDir, i);
                    if (!Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                }
                _logger.Info(string.Format(CultureInfo.InvariantCulture, "已初始化模板目录: desktop1 ~ desktop{0} 及 default。", targetCount));
            }
        }

        private void OnWatcherStateChanged(DesktopState newState)
        {
            if (_exiting || _messageForm.IsDisposed || !_messageForm.IsHandleCreated)
            {
                return;
            }

            try
            {
                _messageForm.BeginInvoke((Action)delegate
                {
                    HandleDesktopStateNotification(newState);
                });
            }
            catch
            {
            }
        }

        private void HandleDesktopStateNotification(DesktopState newState)
        {
            if (_exiting) return;
            _pendingState = newState;
            _switchTimer.Stop();
            int delay = _config.SwitchDelayMs;
            if (delay <= 0)
            {
                ProcessPendingDesktopState();
            }
            else
            {
                _switchTimer.Interval = delay;
                _switchTimer.Start();
            }
        }

        private void OnSwitchTimerTick(object sender, EventArgs e)
        {
            _switchTimer.Stop();
            ProcessPendingDesktopState();
        }

        private void ProcessPendingDesktopState()
        {
            if (_pendingState == null || _exiting) return;
            DesktopState next = _pendingState;
            _pendingState = null;

            bool desktopIdentityChanged = next.Index != _currentState.Index || next.CurrentGuid != _currentState.CurrentGuid;
            bool totalChanged = next.Total != _currentState.Total;
            _currentState = next;

            if (!desktopIdentityChanged && !totalChanged)
            {
                return;
            }

            UpdateTrayVisuals(false);

            if (!desktopIdentityChanged)
            {
                // 仅其他桌面被增删导致总数变化，更新状态栏即可，避免无意义切图或弹窗
                return;
            }

            _logger.Info(string.Format(
                CultureInfo.InvariantCulture,
                "切换至桌面 {0} / {1} ({2})",
                _currentState.Index,
                _currentState.Total,
                _config.GetDesktopShortName(_currentState.Index)));

            if (_config.OsdEnabled)
            {
                string osdText = _config.GetDesktopDisplayName(_currentState.Index, _currentState.Total);
                _osdManager.Show(osdText, _activeMonitors, _config.OsdPosition, _config.OsdDurationMs);
            }

            if (!_config.Paused && !_previewMode)
            {
                ApplyCurrentDesktopWallpapers(false, false);
            }
        }

        private void OnSystemDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (_exiting || _messageForm.IsDisposed || !_messageForm.IsHandleCreated)
            {
                return;
            }

            try
            {
                _messageForm.BeginInvoke((Action)delegate
                {
                    ScheduleDisplayRescan();
                });
            }
            catch
            {
            }
        }

        private void ScheduleDisplayRescan()
        {
            if (_exiting) return;
            _displayTimer.Stop();
            _displayTimer.Start();
        }

        private void OnDisplayTimerTick(object sender, EventArgs e)
        {
            _displayTimer.Stop();
            if (_exiting) return;

            _logger.Info("检测到显示器布局或分辨率变化，重新扫描显示器...");
            RescanMonitors(false);
            UpdateTrayVisuals(false);

            if (_previewMode)
            {
                PushPreviewWallpapers();
            }
            else if (!_config.Paused)
            {
                ApplyCurrentDesktopWallpapers(true, true);
            }
        }

        private void OnTaskbarCreated()
        {
            if (_exiting) return;
            _logger.Warn("检测到 Explorer 重启 (TaskbarCreated)，正在恢复托盘与 COM 状态...");

            _comClient.ResetInstance();

            try
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Visible = true;
            }
            catch
            {
            }

            _comClient.EnsurePosition(_config.FitMode);
            RescanMonitors(false);
            UpdateTrayVisuals(true);

            if (_previewMode)
            {
                PushPreviewWallpapers();
            }
            else if (!_config.Paused)
            {
                ApplyCurrentDesktopWallpapers(true, false);
            }
        }

        private void RescanMonitors(bool saveIfChanged)
        {
            List<MonitorInfo> rawActive = _comClient.GetActiveMonitors();
            bool configChanged;
            _activeMonitors = MonitorManager.AssignPersistentNumbers(rawActive, _config, _logger, out configChanged);

            if (configChanged || (saveIfChanged && configChanged))
            {
                _config.Save(_logger);
            }

            _logger.Info(string.Format(CultureInfo.InvariantCulture, "当前活跃显示器数量: {0}", _activeMonitors.Count));
        }

        private void ApplyCurrentDesktopWallpapers(bool forceApply, bool cleanupCache)
        {
            if (_activeMonitors.Count == 0)
            {
                return;
            }

            string desktopFolder = ImageProcessor.GetDesktopFolderPath(_wallpapersDir, _currentState.Index);
            string defaultFolder = ImageProcessor.GetDefaultFolderPath(_wallpapersDir);
            bool desktopFolderExists = Directory.Exists(desktopFolder);

            if (!desktopFolderExists)
            {
                _logger.InfoOnce(
                    "missing_dir|" + _currentState.Index.ToString(CultureInfo.InvariantCulture),
                    string.Format(CultureInfo.InvariantCulture, "桌面 {0} 的壁纸目录不存在 ({1})，将按缺图策略 {2} 处理。", _currentState.Index, desktopFolder, _config.MissingImagePolicy));
            }

            for (int i = 0; i < _activeMonitors.Count; i++)
            {
                MonitorInfo mon = _activeMonitors[i];
                string sourcePath = desktopFolderExists
                    ? ImageProcessor.FindSourceImage(desktopFolder, mon.Number, _logger)
                    : null;

                bool usedFallback = false;
                string cachePath = null;

                if (sourcePath != null)
                {
                    bool decodeFailed;
                    cachePath = ImageProcessor.EnsureRenderedCache(_cacheDir, sourcePath, mon, _config, _logger, out decodeFailed);
                }

                if (cachePath == null && _config.MissingImagePolicy == "default")
                {
                    string defaultSource = ImageProcessor.FindSourceImage(defaultFolder, mon.Number, _logger);
                    if (defaultSource != null)
                    {
                        bool defaultFailed;
                        cachePath = ImageProcessor.EnsureRenderedCache(_cacheDir, defaultSource, mon, _config, _logger, out defaultFailed);
                        if (cachePath != null)
                        {
                            usedFallback = true;
                        }
                    }
                }

                if (cachePath == null)
                {
                    if (sourcePath == null && !usedFallback)
                    {
                        _logger.InfoOnce(
                            string.Format(CultureInfo.InvariantCulture, "missing_img|{0}|{1}|{2}", _currentState.Index, mon.Number, _config.MissingImagePolicy),
                            string.Format(CultureInfo.InvariantCulture, "桌面 {0} 缺少显示器 #{1} 的壁纸，保持当前壁纸不变。", _currentState.Index, mon.Number));
                    }
                    continue;
                }

                string prevPath;
                if (!forceApply &&
                    _lastAppliedPathByDevice.TryGetValue(mon.DevicePath, out prevPath) &&
                    string.Equals(prevPath, cachePath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (_comClient.SetWallpaper(mon.DevicePath, cachePath))
                {
                    _lastAppliedPathByDevice[mon.DevicePath] = cachePath;
                }
            }

            if (cleanupCache)
            {
                HashSet<string> appliedSet = new HashSet<string>(_lastAppliedPathByDevice.Values, StringComparer.OrdinalIgnoreCase);
                ImageProcessor.CleanupOldCache(_cacheDir, _wallpapersDir, _activeMonitors, _config, appliedSet, _logger);
            }
        }

        private void PushPreviewWallpapers()
        {
            if (_activeMonitors.Count == 0)
            {
                return;
            }

            string nonce = DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture);
            for (int i = 0; i < _activeMonitors.Count; i++)
            {
                MonitorInfo mon = _activeMonitors[i];
                try
                {
                    string previewPath = ImageProcessor.GeneratePreviewImage(_cacheDir, mon, nonce, _config.JpegQuality);
                    if (_comClient.SetWallpaper(mon.DevicePath, previewPath))
                    {
                        _lastAppliedPathByDevice[mon.DevicePath] = previewPath;
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(string.Format(CultureInfo.InvariantCulture, "生成显示器 #{0} 预览图失败: {1}", mon.Number, ex.Message));
                }
            }
        }

        private ContextMenuStrip BuildContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Opening += OnMenuOpening;

            _miStatus = new ToolStripMenuItem("状态初始化中...");
            _miStatus.Enabled = false;
            menu.Items.Add(_miStatus);
            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(CreateItem("打开壁纸源目录", OnOpenWallpapersFolder));
            menu.Items.Add(CreateItem("为当前桌面创建壁纸文件夹", OnCreateCurrentDesktopFolder));

            _miPreview = CreateItem("显示屏幕编号预览", OnShowPreview);
            _miRestore = CreateItem("恢复正常壁纸", OnRestoreNormalWallpaper);
            menu.Items.Add(_miPreview);
            menu.Items.Add(_miRestore);

            menu.Items.Add(CreateItem("立即重新生成缓存", OnRebuildCache));
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem fitMenu = new ToolStripMenuItem("适配与裁切模式");
            _miFitCover = CreateItem("铺满裁切 (cover)", delegate { SetFitMode("cover"); });
            _miFitContain = CreateItem("完整留边 (contain)", delegate { SetFitMode("contain"); });
            _miFocusCenter = CreateItem("裁切重心：居中 (0.50)", delegate { SetFocusPreset(0.50, 0.50); });
            _miFocusUpper = CreateItem("裁切重心：偏上 (0.25)", delegate { SetFocusPreset(0.50, 0.25); });
            _miFocusTop = CreateItem("裁切重心：靠顶 (0.10)", delegate { SetFocusPreset(0.50, 0.10); });
            _miMissingKeep = CreateItem("缺图策略：保持不变 (keep)", delegate { SetMissingPolicy("keep"); });
            _miMissingDefault = CreateItem("缺图策略：使用 default 目录 (default)", delegate { SetMissingPolicy("default"); });

            fitMenu.DropDownItems.Add(_miFitCover);
            fitMenu.DropDownItems.Add(_miFitContain);
            fitMenu.DropDownItems.Add(new ToolStripSeparator());
            fitMenu.DropDownItems.Add(_miFocusCenter);
            fitMenu.DropDownItems.Add(_miFocusUpper);
            fitMenu.DropDownItems.Add(_miFocusTop);
            fitMenu.DropDownItems.Add(new ToolStripSeparator());
            fitMenu.DropDownItems.Add(_miMissingKeep);
            fitMenu.DropDownItems.Add(_miMissingDefault);
            menu.Items.Add(fitMenu);

            ToolStripMenuItem osdMenu = new ToolStripMenuItem("切换提示弹窗");
            _miOsdEnabled = CreateItem("开启 OSD 弹窗", OnToggleOsdEnabled);
            _miOsdCurrent = CreateItem("位置：当前屏幕居中", delegate { SetOsdPosition("current"); });
            _miOsdPrimary = CreateItem("位置：主屏幕居中", delegate { SetOsdPosition("primary"); });
            _miOsdAll = CreateItem("位置：全部屏幕居中", delegate { SetOsdPosition("all"); });
            _miOsd500 = CreateItem("时长：500 ms", delegate { SetOsdDuration(500); });
            _miOsd800 = CreateItem("时长：800 ms", delegate { SetOsdDuration(800); });
            _miOsd1500 = CreateItem("时长：1500 ms", delegate { SetOsdDuration(1500); });

            osdMenu.DropDownItems.Add(_miOsdEnabled);
            osdMenu.DropDownItems.Add(new ToolStripSeparator());
            osdMenu.DropDownItems.Add(_miOsdCurrent);
            osdMenu.DropDownItems.Add(_miOsdPrimary);
            osdMenu.DropDownItems.Add(_miOsdAll);
            osdMenu.DropDownItems.Add(new ToolStripSeparator());
            osdMenu.DropDownItems.Add(_miOsd500);
            osdMenu.DropDownItems.Add(_miOsd800);
            osdMenu.DropDownItems.Add(_miOsd1500);
            menu.Items.Add(osdMenu);

            _miTrayNumber = CreateItem("托盘显示桌面编号", OnToggleTrayNumber);
            _miPause = CreateItem("暂停自动切换", OnTogglePaused);
            _miAutoStart = CreateItem("开机自启动", OnToggleAutoStart);
            menu.Items.Add(_miTrayNumber);
            menu.Items.Add(_miPause);
            menu.Items.Add(_miAutoStart);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(CreateItem("打开配置文件 (config.ini)", OnOpenConfig));
            menu.Items.Add(CreateItem("打开运行日志 (app.log)", OnOpenLog));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(CreateItem("退出", OnExitClick));

            return menu;
        }

        private static ToolStripMenuItem CreateItem(string text, EventHandler onClick)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Click += onClick;
            return item;
        }

        private void OnMenuOpening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            SyncMenuCheckStates();
        }

        private void SyncMenuCheckStates()
        {
            _miStatus.Text = BuildStatusSummary();
            _miPreview.Checked = _previewMode;
            _miRestore.Enabled = true;

            _miFitCover.Checked = (_config.FitMode == "cover");
            _miFitContain.Checked = (_config.FitMode == "contain");
            _miFocusCenter.Checked = (Math.Abs(_config.FocusY - 0.50) < 0.005 && Math.Abs(_config.FocusX - 0.50) < 0.005);
            _miFocusUpper.Checked = (Math.Abs(_config.FocusY - 0.25) < 0.005 && Math.Abs(_config.FocusX - 0.50) < 0.005);
            _miFocusTop.Checked = (Math.Abs(_config.FocusY - 0.10) < 0.005 && Math.Abs(_config.FocusX - 0.50) < 0.005);
            _miMissingKeep.Checked = (_config.MissingImagePolicy == "keep");
            _miMissingDefault.Checked = (_config.MissingImagePolicy == "default");

            _miOsdEnabled.Checked = _config.OsdEnabled;
            _miOsdCurrent.Checked = (_config.OsdPosition == "current");
            _miOsdPrimary.Checked = (_config.OsdPosition == "primary");
            _miOsdAll.Checked = (_config.OsdPosition == "all");
            _miOsd500.Checked = (_config.OsdDurationMs == 500);
            _miOsd800.Checked = (_config.OsdDurationMs == 800);
            _miOsd1500.Checked = (_config.OsdDurationMs == 1500);

            _miTrayNumber.Checked = _config.ShowTrayNumber;
            _miPause.Text = _config.Paused ? "恢复自动切换" : "暂停自动切换";
            _miPause.Checked = _config.Paused;
            _miAutoStart.Checked = IsAutoStartEnabled();
        }

        private string BuildStatusSummary()
        {
            string modeLabel = _config.FitMode == "contain" ? "完整留边" : "铺满裁切";
            string stateLabel = _previewMode ? "预览中" : (_config.Paused ? "已暂停" : "运行中");
            return string.Format(
                CultureInfo.InvariantCulture,
                "桌面 {0} / {1} | {2} 屏 | {3} [{4}]",
                _currentState.Index,
                _currentState.Total,
                _activeMonitors.Count,
                modeLabel,
                stateLabel);
        }

        private void UpdateTrayVisuals(bool forceIconRefresh)
        {
            string tooltip = string.Format(
                CultureInfo.InvariantCulture,
                "{0} - {1}",
                _config.GetDesktopDisplayName(_currentState.Index, _currentState.Total),
                _previewMode ? "预览中" : (_config.Paused ? "已暂停" : _activeMonitors.Count.ToString(CultureInfo.InvariantCulture) + " 屏"));

            if (tooltip.Length > 63)
            {
                tooltip = tooltip.Substring(0, 63);
            }
            _notifyIcon.Text = tooltip;

            if (!forceIconRefresh &&
                _hasInitializedTrayIcon &&
                _lastTrayIconIndex == _currentState.Index &&
                _lastTrayIconShowNum == _config.ShowTrayNumber &&
                _lastTrayIconPaused == _config.Paused)
            {
                return;
            }

            IntPtr newHicon = _config.ShowTrayNumber
                ? TrayIconFactory.CreateDesktopNumberIconHandle(_currentState.Index, _config.Paused)
                : TrayIconFactory.CreateStaticMultiScreenIconHandle(_config.Paused);

            Icon newIcon = Icon.FromHandle(newHicon);
            try
            {
                Icon oldIcon = _trayIconObj;
                IntPtr oldHicon = _trayHicon;

                _notifyIcon.Icon = newIcon;
                _trayIconObj = newIcon;
                _trayHicon = newHicon;
                _hasInitializedTrayIcon = true;
                _lastTrayIconIndex = _currentState.Index;
                _lastTrayIconShowNum = _config.ShowTrayNumber;
                _lastTrayIconPaused = _config.Paused;

                if (oldIcon != null) oldIcon.Dispose();
                if (oldHicon != IntPtr.Zero) NativeMethods.DestroyIcon(oldHicon);
            }
            catch
            {
                newIcon.Dispose();
                NativeMethods.DestroyIcon(newHicon);
                throw;
            }
        }

        private void OnTrayDoubleClick(object sender, EventArgs e)
        {
            OnOpenWallpapersFolder(sender, e);
        }

        private void OnOpenWallpapersFolder(object sender, EventArgs e)
        {
            try
            {
                if (!Directory.Exists(_wallpapersDir))
                {
                    Directory.CreateDirectory(_wallpapersDir);
                }
                Process.Start("explorer.exe", _wallpapersDir);
            }
            catch (Exception ex)
            {
                _logger.Error("打开壁纸目录失败: " + ex.Message);
            }
        }

        private void OnCreateCurrentDesktopFolder(object sender, EventArgs e)
        {
            try
            {
                string folder = ImageProcessor.GetDesktopFolderPath(_wallpapersDir, _currentState.Index);
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                    _logger.Info("已为当前桌面创建目录: " + folder);
                }
                Process.Start("explorer.exe", folder);
            }
            catch (Exception ex)
            {
                _logger.Error("创建当前桌面壁纸目录失败: " + ex.Message);
            }
        }

        private void OnShowPreview(object sender, EventArgs e)
        {
            _previewMode = true;
            RescanMonitors(false);
            PushPreviewWallpapers();
            UpdateTrayVisuals(false);
            _logger.Info("已推送全部活跃显示器的编号预览图。");
        }

        private void OnRestoreNormalWallpaper(object sender, EventArgs e)
        {
            _previewMode = false;
            _comClient.EnsurePosition(_config.FitMode);
            RescanMonitors(false);
            ApplyCurrentDesktopWallpapers(true, true);
            UpdateTrayVisuals(false);
            _logger.Info("已恢复正常壁纸。");
        }

        private void OnRebuildCache(object sender, EventArgs e)
        {
            _previewMode = false;
            _config.Load(_logger);
            _config.CacheEpoch++;
            _config.Save(_logger);
            _logger.ClearOnceCache();

            _comClient.EnsurePosition(_config.FitMode);
            RescanMonitors(true);
            ApplyCurrentDesktopWallpapers(true, true);
            UpdateTrayVisuals(true);
            _logger.Info(string.Format(CultureInfo.InvariantCulture, "已完成配置重载与缓存重建 (CacheEpoch={0})。", _config.CacheEpoch));
        }

        private void SetFitMode(string mode)
        {
            if (_config.FitMode == mode) return;
            _config.FitMode = mode;
            _config.Save(_logger);
            _comClient.EnsurePosition(_config.FitMode);

            if (!_previewMode && !_config.Paused)
            {
                ApplyCurrentDesktopWallpapers(true, true);
            }
            UpdateTrayVisuals(false);
        }

        private void SetFocusPreset(double fx, double fy)
        {
            _config.FocusX = fx;
            _config.FocusY = fy;
            _config.Save(_logger);

            if (!_previewMode && !_config.Paused && _config.FitMode == "cover")
            {
                ApplyCurrentDesktopWallpapers(true, true);
            }
        }

        private void SetMissingPolicy(string policy)
        {
            _config.MissingImagePolicy = policy;
            _config.Save(_logger);
            _logger.ClearOnceCache();

            if (!_previewMode && !_config.Paused)
            {
                ApplyCurrentDesktopWallpapers(true, false);
            }
        }

        private void OnToggleOsdEnabled(object sender, EventArgs e)
        {
            _config.OsdEnabled = !_config.OsdEnabled;
            _config.Save(_logger);
            if (!_config.OsdEnabled)
            {
                _osdManager.HideAll();
            }
            else
            {
                _osdManager.Show(_config.GetDesktopDisplayName(_currentState.Index, _currentState.Total), _activeMonitors, _config.OsdPosition, _config.OsdDurationMs);
            }
        }

        private void SetOsdPosition(string pos)
        {
            _config.OsdPosition = pos;
            _config.Save(_logger);
            if (_config.OsdEnabled)
            {
                _osdManager.Show(_config.GetDesktopDisplayName(_currentState.Index, _currentState.Total), _activeMonitors, _config.OsdPosition, _config.OsdDurationMs);
            }
        }

        private void SetOsdDuration(int ms)
        {
            _config.OsdDurationMs = ms;
            _config.Save(_logger);
        }

        private void OnToggleTrayNumber(object sender, EventArgs e)
        {
            _config.ShowTrayNumber = !_config.ShowTrayNumber;
            _config.Save(_logger);
            UpdateTrayVisuals(true);
        }

        private void OnTogglePaused(object sender, EventArgs e)
        {
            _config.Paused = !_config.Paused;
            _config.Save(_logger);
            UpdateTrayVisuals(true);
            if (!_config.Paused && !_previewMode)
            {
                ApplyCurrentDesktopWallpapers(false, false);
            }
        }

        private bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRunKey, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AutoStartValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        private void OnToggleAutoStart(object sender, EventArgs e)
        {
            try
            {
                bool enable = !IsAutoStartEnabled();
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRunKey, true))
                {
                    if (key == null)
                    {
                        _logger.Error("无法打开自启动注册表项 HKCU\\...\\Run。");
                        return;
                    }
                    if (enable)
                    {
                        key.SetValue(AutoStartValueName, "\"" + Application.ExecutablePath + "\"", RegistryValueKind.String);
                        _logger.Info("已启用开机自启动。");
                    }
                    else
                    {
                        key.DeleteValue(AutoStartValueName, false);
                        _logger.Info("已关闭开机自启动。");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error("修改开机自启动失败: " + ex.Message);
            }
        }

        private void OnOpenConfig(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists(_config.Path))
                {
                    _config.Save(_logger);
                }
                Process.Start("notepad.exe", _config.Path);
            }
            catch (Exception ex)
            {
                _logger.Error("打开配置文件失败: " + ex.Message);
            }
        }

        private void OnOpenLog(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists(_logger.LogPath))
                {
                    _logger.Info("日志文件已创建。");
                }
                Process.Start("notepad.exe", _logger.LogPath);
            }
            catch (Exception ex)
            {
                _logger.Error("打开日志文件失败: " + ex.Message);
            }
        }

        private void OnExitClick(object sender, EventArgs e)
        {
            _logger.Info("用户选择退出程序。");
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            Cleanup();
            base.ExitThreadCore();
        }

        private void Cleanup()
        {
            if (_exiting) return;
            _exiting = true;

            SystemEvents.DisplaySettingsChanged -= OnSystemDisplaySettingsChanged;

            _switchTimer.Stop();
            _displayTimer.Stop();

            if (_watcher != null)
            {
                _watcher.Dispose();
                _watcher = null;
            }

            _osdManager.Dispose();

            try
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Icon = null;
                _notifyIcon.Dispose();
            }
            catch
            {
            }

            if (_trayIconObj != null)
            {
                _trayIconObj.Dispose();
                _trayIconObj = null;
            }
            if (_trayHicon != IntPtr.Zero)
            {
                NativeMethods.DestroyIcon(_trayHicon);
                _trayHicon = IntPtr.Zero;
            }

            _menu.Dispose();
            _switchTimer.Dispose();
            _displayTimer.Dispose();
            _comClient.Dispose();
            _messageForm.Dispose();
        }
    }
}