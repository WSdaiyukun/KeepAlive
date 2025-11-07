using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using NAudio.Wave;

namespace KeepAliveApp
{
    // Low-amplitude white noise provider
    class LowNoiseProvider : WaveProvider32
    {
        private readonly Random _rand = new Random();
        private readonly float _amplitude;

        public LowNoiseProvider(int sampleRate = 44100, int channels = 2, float amplitude = 1e-4f)
        {
            SetWaveFormat(sampleRate, channels);
            _amplitude = amplitude;
        }

        public override int Read(float[] buffer, int offset, int sampleCount)
        {
            for (int n = 0; n < sampleCount; n++)
            {
                buffer[offset + n] = (float)((_rand.NextDouble() * 2.0 - 1.0) * _amplitude);
            }
            return sampleCount;
        }
    }

    // Native interop helpers for console show/hide
    static class NativeMethods
    {
        // GetConsoleWindow is in kernel32.dll
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GetConsoleWindow();

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool AllocConsole();

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool FreeConsole();

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private const int SW_HIDE = 0;
        private const int SW_SHOW = 5;

        public static void ShowConsoleWindow()
        {
            var h = GetConsoleWindow();
            if (h != IntPtr.Zero) ShowWindow(h, SW_SHOW);
        }

        public static void HideConsoleWindow()
        {
            var h = GetConsoleWindow();
            if (h != IntPtr.Zero) ShowWindow(h, SW_HIDE);
        }
    }

    // ApplicationContext managing tray icon and playback
    class TrayApplicationContext : ApplicationContext
    {
        private NotifyIcon? _trayIcon;
        private WaveOutEvent? _output;
        private LowNoiseProvider? _provider;
        private Thread? _playbackThread;
        private readonly ManualResetEvent _stopEvent = new ManualResetEvent(false);

        public TrayApplicationContext(string? deviceName, float amplitude)
        {
            var contextMenu = new ContextMenuStrip();
            var itemShow = new ToolStripMenuItem("Show Console", null, OnShowConsole);
            var itemExit = new ToolStripMenuItem("Exit", null, OnExit);
            contextMenu.Items.Add(itemShow);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add(itemExit);

            Icon iconToUse = LoadTrayIcon();

            _trayIcon = new NotifyIcon()
            {
                Text = "KeepAlive (Bluetooth keep-alive)",
                Icon = iconToUse,
                ContextMenuStrip = contextMenu,
                Visible = true
            };

            // Double-click opens console
            _trayIcon.DoubleClick += (s, e) => NativeMethods.ShowConsoleWindow();

            StartPlayback(deviceName, amplitude);
        }

        private Icon LoadTrayIcon()
        {
            // Attempt 1: load from embedded resources
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                var resourceNames = asm.GetManifestResourceNames();
                string? resourceName = resourceNames.FirstOrDefault(n => n.EndsWith("KeepAlive.ico", StringComparison.OrdinalIgnoreCase));
                if (resourceName != null)
                {
                    using (var s = asm.GetManifestResourceStream(resourceName)!)
                    {
                        if (s != null)
                        {
                            return new Icon(s);
                        }
                    }
                }
            }
            catch
            {
                // ignore and fallback
            }

            // Attempt 2: load from file next to the executable (works in non-single-file publish or when we copy ico)
            try
            {
                var exeFolder = AppContext.BaseDirectory;
                var icoPath = Path.Combine(exeFolder, "KeepAlive.ico");
                if (File.Exists(icoPath))
                {
                    return new Icon(icoPath);
                }
            }
            catch
            {
                // ignore and fallback to system icon
            }

            // Final fallback
            return SystemIcons.Application;
        }

        private void StartPlayback(string? deviceName, float amplitude)
        {
            _playbackThread = new Thread(() =>
            {
                try
                {
                    WaveOutEvent output = null!;
                    if (!string.IsNullOrEmpty(deviceName))
                    {
                        for (int i = 0; i < WaveOut.DeviceCount; i++)
                        {
                            var caps = WaveOut.GetCapabilities(i);
                            if (caps.ProductName.IndexOf(deviceName, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                output = new WaveOutEvent { DeviceNumber = i, DesiredLatency = 200 };
                                break;
                            }
                        }
                    }

                    if (output == null)
                    {
                        output = new WaveOutEvent { DesiredLatency = 200 };
                    }

                    _provider = new LowNoiseProvider(44100, 2, amplitude: amplitude);
                    _output = output;
                    _output.Init(_provider);
                    _output.Play();

                    _stopEvent.WaitOne();
                }
                catch (Exception ex)
                {
                    // If any exception occurs in the playback thread, show a messagebox (UI thread) if possible
                    try
                    {
                        MessageBox.Show("KeepAlive playback error:\n" + ex.ToString(), "KeepAlive", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch { }
                }
            })
            {
                IsBackground = true,
                Name = "PlaybackThread"
            };
            _playbackThread.Start();
        }

        private void OnShowConsole(object? sender, EventArgs e)
        {
            NativeMethods.ShowConsoleWindow();
        }

        private void OnExit(object? sender, EventArgs e)
        {
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            try
            {
                _stopEvent.Set();
                _output?.Stop();
                _output?.Dispose();
                _provider = null;
            }
            catch { }

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }

            base.ExitThreadCore();
        }
    }

    static class Program
    {
        public static void PrintUsage()
        {
            Console.WriteLine("Usage: KeepAlive.exe [deviceNameSubstring] [amplitude]");
            Console.WriteLine("  deviceNameSubstring - optional substring to match output device name (e.g. AirPods)");
            Console.WriteLine("  amplitude - optional float (e.g. 0.0001). Default 0.0001");
        }

        [STAThread]
        public static void Main(string[] args)
        {
            // Top-level try to avoid silent crashes; keep minimal to not interfere with Application.Run
            try
            {
                bool isConsoleAttached = NativeMethods.GetConsoleWindow() != IntPtr.Zero;
                if (!isConsoleAttached)
                {
                    NativeMethods.AllocConsole();
                    NativeMethods.HideConsoleWindow();
                }

                string? targetDeviceName = null;
                float amplitude = 0.0001f;

                if (args.Length > 0)
                {
                    if (args[0] == "-h" || args[0] == "--help")
                    {
                        PrintUsage();
                        return;
                    }
                    targetDeviceName = args[0];
                }

                if (args.Length > 1)
                {
                    if (!float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out amplitude))
                    {
                        Console.WriteLine("Invalid amplitude. Use a small float like 0.0001");
                        return;
                    }
                    if (amplitude <= 0)
                    {
                        Console.WriteLine("Amplitude must be > 0");
                        return;
                    }
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                Application.Run(new TrayApplicationContext(targetDeviceName, amplitude));

                if (!isConsoleAttached)
                {
                    NativeMethods.FreeConsole();
                }
            }
            catch (Exception ex)
            {
                // If an unexpected exception propagates here, show it so user can report it.
                try
                {
                    MessageBox.Show("KeepAlive fatal error:\n" + ex.ToString(), "KeepAlive", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
                throw;
            }
        }
    }
}