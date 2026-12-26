using System;
using System.Collections;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class ClickLockLiveTests
{
    [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr window);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, IntPtr process);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint source, uint destination, bool attach);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll", SetLastError=true)] private static extern uint SendInput(uint count, INPUT[] inputs, int size);
    [StructLayout(LayoutKind.Sequential)] private struct MOUSEINPUT { public int X, Y; public uint Data, Flags, Time; public UIntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] private struct KEYINPUT { public ushort Key, Scan; public uint Flags, Time; public UIntPtr Extra; }
    [StructLayout(LayoutKind.Explicit)] private struct UNION { [FieldOffset(0)] public MOUSEINPUT Mouse; [FieldOffset(0)] public KEYINPUT Key; }
    [StructLayout(LayoutKind.Sequential)] private struct INPUT { public uint Type; public UNION Data; }
    private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private static Type popupType;
    private static int checks;
    private static object Field(Form popup, string name) { return popupType.GetField(name, Private).GetValue(popup); }
    private static object Call(Form popup, string name, params object[] args) { return popupType.GetMethod(name, Private).Invoke(popup, args); }
    private static void Check(bool pass, string name) { if (!pass) throw new Exception(name); checks++; Console.WriteLine("PASS: " + name); }
    private static void Pump(int milliseconds)
    {
        Stopwatch clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < milliseconds) { Application.DoEvents(); Thread.Sleep(5); }
    }
    private static void Mouse(uint flags, uint data)
    {
        INPUT[] input = { new INPUT { Type = 0, Data = new UNION { Mouse = new MOUSEINPUT { Flags = flags, Data = data } } } };
        Inject(input);
    }
    private static void Worker(Action action)
    {
        Exception failure = null;
        Thread thread = new Thread(delegate() { try { action(); } catch (Exception error) { failure = error; } });
        thread.IsBackground = true; thread.Start();
        while (thread.IsAlive) Pump(5);
        thread.Join();
        if (failure != null) throw failure;
    }
    private static void Inject(INPUT[] inputs)
    {
        Worker(delegate { if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT))) != inputs.Length) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()); });
    }
    private static void Move(Point point) { Worker(delegate { if (!SetCursorPos(point.X, point.Y)) throw new Exception("Cursor move failed"); }); Pump(55); }
    private static void Click(Point point) { Move(point); Mouse(2, 0); Pump(55); Mouse(4, 0); Pump(100); }
    private static void Keyboard()
    {
        INPUT[] inputs = {
            new INPUT { Type = 1, Data = new UNION { Key = new KEYINPUT { Key = 0x87 } } },
            new INPUT { Type = 1, Data = new UNION { Key = new KEYINPUT { Key = 0x87, Flags = 2 } } }
        };
        Inject(inputs);
        Pump(100);
    }
    private static void Focus(Form form)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            uint current = GetCurrentThreadId();
            uint foreground = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
            bool attached = foreground != 0 && current != foreground && AttachThreadInput(current, foreground, true);
            try { ShowWindow(form.Handle, 9); ShowWindow(form.Handle, 5); BringWindowToTop(form.Handle); form.Activate(); SetForegroundWindow(form.Handle); }
            finally { if (attached) AttachThreadInput(current, foreground, false); }
            Pump(100);
            if (GetForegroundWindow() == form.Handle) break;
        }
        Check(GetForegroundWindow() == form.Handle, "test input targets only the temporary test window");
    }
    private sealed class Probe : Form
    {
        public int KeysReceived, ClicksReceived, WheelsReceived;
        public Probe()
        {
            Text = "Click Lock verification"; ClientSize = new Size(320, 100); StartPosition = FormStartPosition.Manual;
            Location = new Point(Screen.PrimaryScreen.WorkingArea.Left + 40, Screen.PrimaryScreen.WorkingArea.Top + 40);
            KeyPreview = true; TopMost = true; BackColor = Color.FromArgb(40, 40, 40); ForeColor = Color.White;
        }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.F24) KeysReceived++; e.SuppressKeyPress = true; base.OnKeyDown(e); }
        protected override void OnMouseDown(MouseEventArgs e) { ClicksReceived++; base.OnMouseDown(e); }
        protected override void OnMouseWheel(MouseEventArgs e) { WheelsReceived++; base.OnMouseWheel(e); }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.DrawString("Temporary input test. Closes automatically.", Font, Brushes.White, 12, 12); }
    }

    [STAThread] private static int Main()
    {
        SetProcessDPIAware(); Application.EnableVisualStyles();
        Point originalCursor; GetCursorPos(out originalCursor);
        IntPtr originalForeground = GetForegroundWindow();
        using (System.Threading.Timer watchdog = new System.Threading.Timer(delegate { SetCursorPos(originalCursor.X, originalCursor.Y); Environment.Exit(124); }, null, 15000, Timeout.Infinite))
        using (Probe probe = new Probe())
        {
            Form popup = null;
            try
            {
                popupType = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ClickLock.exe")).GetType("ClickLock");
                Rectangle area = Screen.PrimaryScreen.WorkingArea;
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.xml"), string.Format("<ClickLock x=\"{0}\" y=\"{1}\" shading=\"0\" />", area.Left + area.Width / 2 - 152, area.Top + area.Height / 2 - 100));
                probe.Show(); Focus(probe);
                Click(probe.PointToScreen(new Point(100, 65))); Keyboard(); Mouse(0x800, 120); Pump(100);
                Check(probe.ClicksReceived == 1 && probe.KeysReceived == 1 && probe.WheelsReceived == 1, "OS input delivery works before locking");
                int clicks = probe.ClicksReceived, keys = probe.KeysReceived, wheels = probe.WheelsReceived;

                popup = (Form)Activator.CreateInstance(popupType, new object[] { false });
                int extraDown = 0;
                popup.MouseDown += delegate(object sender, MouseEventArgs e) { if (e.Button != MouseButtons.Left) extraDown++; };
                int popupKeys = 0;
                popup.KeyDown += delegate(object sender, KeyEventArgs key) { popupKeys++; key.SuppressKeyPress = true; };
                popup.Show(); Pump(150);
                Check((IntPtr)Field(popup, "mouseHook") != IntPtr.Zero && (IntPtr)Field(popup, "keyboardHook") != IntPtr.Zero, "actual Windows mouse and keyboard hooks installed");
                Check(GetForegroundWindow() == popup.Handle, "lock popup has keyboard focus");
                Click(probe.PointToScreen(new Point(100, 65))); Keyboard(); Mouse(0x800, 120); Pump(100);
                Check(probe.ClicksReceived == clicks, "actual outside mouse click blocked");
                Check(probe.KeysReceived == keys && popupKeys == 0, "actual keyboard input blocked");
                Check(probe.WheelsReceived == wheels, "actual outside mouse wheel blocked");

                Mouse(8, 0); Mouse(16, 0); Mouse(32, 0); Mouse(64, 0);
                Mouse(128, 1); Mouse(256, 1); Mouse(128, 2); Mouse(256, 2); Pump(80);
                Check(probe.ClicksReceived == clicks, "right, middle and both side clicks blocked at zero shading");
                Move(popup.PointToScreen(new Point(150, 160)));
                Mouse(8, 0); Mouse(16, 0); Mouse(32, 0); Mouse(64, 0); Pump(90);
                Check(extraDown == 0 && popup.Visible, "secondary clicks cannot trigger popup controls");
                Check(GetForegroundWindow() == popup.Handle, "blocked outside input preserves popup focus");
                Point from = popup.PointToScreen(new Point(100, 20));
                Screen destination = Screen.AllScreens.Length > 1 ? Screen.AllScreens[1] : Screen.PrimaryScreen;
                Rectangle targetArea = destination.WorkingArea;
                Point targetTopLeft = new Point(targetArea.Left + (targetArea.Width - popup.Width) / 2, targetArea.Top + (targetArea.Height - popup.Height) / 2);
                Point to = new Point(targetTopLeft.X + 100, targetTopLeft.Y + 20);
                Move(from); Mouse(2, 0); Pump(90);
                for (int step = 1; step <= 5; step++) Move(new Point(from.X + (to.X - from.X) * step / 5, from.Y + (to.Y - from.Y) * step / 5));
                Mouse(4, 0); Pump(120);
                Check(Math.Abs(popup.Left - targetTopLeft.X) <= 2 && Math.Abs(popup.Top - targetTopLeft.Y) <= 2, "real mouse drag moves popup between monitors");
                Check(!popup.Capture && !(bool)Field(popup, "dragging"), "real mouse drag releases cleanly");

                Click(popup.PointToScreen(new Point(130, 119)));
                Check((int)Field(popup, "shading") > 0 && (int)Field(popup, "shading") < 100, "real slider click sets intermediate opacity");
                Move(popup.PointToScreen(new Point(130, 119))); Mouse(2, 0); Pump(55);
                Move(popup.PointToScreen(new Point(243, 119))); Mouse(4, 0); Pump(120);
                Check((int)Field(popup, "shading") == 100, "real slider drag reaches full darkness");
                foreach (Form shade in (IList)Field(popup, "shades")) Check(shade.Visible && shade.Opacity == 1.0, "monitor shading is fully opaque");
                Point persistedLocation = popup.Location;
                Click(popup.PointToScreen(new Point(150, 167)));
                Check(popup.IsDisposed && (IntPtr)Field(popup, "mouseHook") == IntPtr.Zero && (IntPtr)Field(popup, "keyboardHook") == IntPtr.Zero, "real Restore click removes both input hooks");
                Check(((IList)Field(popup, "shades")).Count == 0, "real Restore removes every shade window");
                popup.Dispose(); popup = null;

                Focus(probe); Click(probe.PointToScreen(new Point(100, 65))); Keyboard();
                Check(probe.ClicksReceived == clicks + 1 && probe.KeysReceived == keys + 1, "mouse and keyboard work normally after Restore");
                popup = (Form)Activator.CreateInstance(popupType, new object[] { false });
                Check(popup.Location == persistedLocation && (int)Field(popup, "shading") == 100, "next run remembers the real dragged position and opacity");
                popup.Show(); Pump(120); Click(popup.PointToScreen(new Point(280, 20)));
                Check(popup.IsDisposed && (IntPtr)Field(popup, "mouseHook") == IntPtr.Zero && (IntPtr)Field(popup, "keyboardHook") == IntPtr.Zero, "real X click removes both input hooks");
                Check(((IList)Field(popup, "shades")).Count == 0, "real X click removes shading");
                popup.Dispose(); popup = null;
                Focus(probe); Keyboard();
                Check(probe.KeysReceived == keys + 2, "keyboard works normally after X");
                Console.WriteLine(checks + " live checks passed. Test input was isolated to temporary windows.");
                return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
            finally
            {
                if (popup != null) { Call(popup, "Release"); popup.Close(); popup.Dispose(); }
                probe.Close();
                SetCursorPos(originalCursor.X, originalCursor.Y);
                if (IsWindow(originalForeground)) SetForegroundWindow(originalForeground);
            }
        }
    }
}
