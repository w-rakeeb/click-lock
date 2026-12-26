using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyProduct("Click Lock")]
[assembly: System.Reflection.AssemblyTitle("Click Lock")]
[assembly: System.Reflection.AssemblyDescription("Pause input while cleaning your keyboard and mouse.")]

internal sealed class ClickLock : Form
{
    private const int CornerRadius = 16;
    private const int MaximumShading = 100;
    private const int MouseHookId = 14, KeyboardHookId = 13;
    private const long MouseMoveMessage = 0x0200, LeftButtonDownMessage = 0x0201, LeftButtonUpMessage = 0x0202;
    private IntPtr mouseHook, keyboardHook;
    private HookProc mouseCallback, keyboardCallback;
    private delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X; public int Y; }
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr window);
    private float scale = 1f;
    private bool rebuilding, active;
    private Bitmap surface;
    private IntPtr memoryDC, dib, previousBitmap;
    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public int Size, Width, Height;
        public ushort Planes, Bits;
        public int Compression, ImageSize, XPixels, YPixels, Colors, Important;
    }
    [DllImport("gdi32.dll", SetLastError=true)]
    private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint mode, out IntPtr bits, IntPtr file, uint offset);
    private int paintedState = -1;
    private Rectangle savedBounds;
    private int lastShading = -1;
    [DllImport("user32.dll", SetLastError=true)] private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr handle);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr handle, int code, IntPtr message, IntPtr data);
    [StructLayout(LayoutKind.Sequential)] private struct SIZE { public int Width, Height; public SIZE(int w, int h) { Width = w; Height = h; } }
    [StructLayout(LayoutKind.Sequential, Pack=1)] private struct BLEND { public byte Operation, Flags, Alpha, Format; }
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr value);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr value);
    [DllImport("user32.dll", SetLastError=true)] private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dc, ref POINT position, ref SIZE size, IntPtr source, ref POINT origin, uint colorKey, ref BLEND blend, uint flags);
    [DllImport("kernel32.dll", CharSet=CharSet.Auto)] private static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
    private readonly System.Collections.Generic.List<Form> shades = new System.Collections.Generic.List<Form>();
    private readonly Rectangle sliderBounds = new Rectangle(88, 109, 155, 20);
    private int shading = 45;
    private bool dragging, sliding, restorePressed, closePressed;
    private Point dragOffset;
    private static readonly string settingsPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.xml");
    private sealed class Shade : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x80; return cp; }
        }
        protected override void WndProc(ref Message message)
        {
            // Keep the popup active while the shade absorbs pointer input.
            if (message.Msg == 0x0021) { message.Result = new IntPtr(4); return; }
            base.WndProc(ref message);
        }
    }
    private void FitToDisplay(Screen screen)
    {
        Rectangle area = screen.WorkingArea;
        int x = Math.Max(area.Left, Math.Min(Left, area.Right - Width));
        int y = Math.Max(area.Top, Math.Min(Top, area.Bottom - Height));
        if (x != Left || y != Top) Location = new Point(x, y);
    }
    private void SetScale(int dpi)
    {
        float next = Math.Max(1f, Math.Min(5f, dpi / 96f));
        if (next == scale) return;
        scale = next;
        ClientSize = new Size((int)Math.Round(304 * scale), (int)Math.Round(200 * scale));
        paintedState = -1;
        if (!dragging) FitToDisplay(Screen.FromControl(this));
        RefreshSurface();
    }
    private Point Logical(Point p)
    {
        return new Point((int)Math.Floor((p.X + .5) / scale), (int)Math.Floor((p.Y + .5) / scale));
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x02E0 && IsHandleCreated && !resourcesDisposed && !preview) // WM_DPICHANGED
        {
            Point suggested = new Point(Marshal.ReadInt32(m.LParam), Marshal.ReadInt32(m.LParam, 4));
            Point cursor = System.Windows.Forms.Cursor.Position;
            Point anchor = dragging ? Logical(dragOffset) : Point.Empty;
            SetScale((int)(m.WParam.ToInt64() & 65535));
            if (!dragging) { Location = suggested; FitToDisplay(Screen.FromControl(this)); }
            else
            {
                dragOffset = new Point((int)(anchor.X * scale), (int)(anchor.Y * scale));
                Location = new Point(cursor.X - dragOffset.X, cursor.Y - dragOffset.Y);
            }
            return;
        }
        base.WndProc(ref m);
        if ((m.Msg == 0x007E || m.Msg == 0x001A) && active && !rebuilding && !IsDisposed)
        {
            rebuilding = true;
            BeginInvoke((MethodInvoker)delegate {
                try
                {
                    if (!active) return;
                    Capture = false;
                    FitToDisplay(Screen.FromControl(this));
                    if (DisplaysChanged()) { ClearShades(); InitializeShading(); }
                    BringToFront();
                }
                finally { rebuilding = false; }
            });
        }
    }
    private bool DisplaysChanged()
    {
        Screen[] screens = Screen.AllScreens;
        if (shades.Count != screens.Length) return true;
        for (int i = 0; i < screens.Length; ++i)
            if (screens[i].Bounds != shades[i].Bounds) return true;
        return false;
    }
    private void LoadSettings()
    {
        StartPosition = FormStartPosition.Manual;
        Rectangle area = Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
        try
        {
            if (!File.Exists(settingsPath)) return;
            var options = new System.Xml.XmlReaderSettings {
                DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4096
            };
            int x, y, level;
            using (var reader = System.Xml.XmlReader.Create(settingsPath, options))
            {
                reader.MoveToContent();
                if (reader.Name != "ClickLock" || !int.TryParse(reader.GetAttribute("x"), out x)
                    || !int.TryParse(reader.GetAttribute("y"), out y)
                    || !int.TryParse(reader.GetAttribute("shading"), out level)) return;
                while (reader.Read()) { }
            }
            shading = Math.Max(0, Math.Min(MaximumShading, level));
            foreach (Screen screen in Screen.AllScreens)
                if (screen.WorkingArea.Contains(x, y))
                {
                    Location = new Point(x, y);
                    FitToDisplay(screen);
                    savedBounds = Bounds;
                    lastShading = level;
                    break;
                }
        }
        catch (Exception error) { Trace.WriteLine("Settings load: " + error.Message); }
    }
    private void SaveSettings()
    {
        if (preview || (savedBounds.Location == Location && lastShading == shading)) return;
        try
        {
            string temporary = settingsPath + ".tmp";
            File.WriteAllText(temporary, string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "<ClickLock x=\"{0}\" y=\"{1}\" shading=\"{2}\" />", Left, Top, shading));
            if (File.Exists(settingsPath)) File.Replace(temporary, settingsPath, null);
            else File.Move(temporary, settingsPath);
            savedBounds = Bounds; lastShading = shading;
        }
        catch (Exception error) { Trace.WriteLine("Settings save: " + error.Message); }
    }
    private void ApplyShading()
    {
        bool shown = false;
        foreach (Form shade in shades)
        {
            if (shading == 0) shade.Hide();
            else
            {
                shade.Opacity = shading / 100.0;
                if (!shade.Visible) { shade.Show(); shown = true; }
            }
        }
        if (shown) BringToFront();
        RefreshSurface();
    }
    private void SetShading(int x)
    {
        int next = Math.Max(0, Math.Min(MaximumShading, (int)Math.Round((x - sliderBounds.Left) * (double)MaximumShading / sliderBounds.Width)));
        if (x >= sliderBounds.Right - 1) next = MaximumShading;
        if (x <= sliderBounds.Left + 1) next = 0;
        if (next == shading) return;
        shading = next;
        if (active && shades.Count == 0 && shading != 0) InitializeShading();
        else ApplyShading();
    }
    private readonly bool preview;
    private bool resourcesDisposed;
    private bool buttonHover, closeHover;
    private readonly Rectangle restoreBounds = new Rectangle(16, 150, 272, 34);
    private readonly Rectangle closeBounds = new Rectangle(267, 8, 26, 26);
    private readonly Rectangle sliderHitBounds = new Rectangle(81, 105, 169, 28);
    private readonly Font smallFont = new Font("Segoe UI", 11f, GraphicsUnit.Pixel);
    private readonly Font bodyFont = new Font("Segoe UI", 12f, GraphicsUnit.Pixel);
    private readonly Font titleFont = new Font("Segoe UI", 19f, FontStyle.Bold, GraphicsUnit.Pixel);
    private readonly Font buttonFont = new Font("Segoe UI", 13.5f, FontStyle.Bold, GraphicsUnit.Pixel);
    protected override CreateParams CreateParams
    {
        get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80000; return cp; }
    }

    private static GraphicsPath Rounded(Rectangle rect, int radius)
    {
        GraphicsPath path = new GraphicsPath();
        int d = radius * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
    [DllImport("user32.dll", CharSet=CharSet.Auto)]
    private static extern IntPtr LoadImage(IntPtr module, IntPtr name, uint type, int w, int h, uint flags);
    public ClickLock(bool previewOnly)
    {
        preview = previewOnly;
        Text = "Click Lock";
        // Read the embedded icon directly, avoiding a Shell file lookup on launch.
        if (typeof(ClickLock).Assembly == System.Reflection.Assembly.GetEntryAssembly())
        {
            // The .NET Framework compiler stores /win32icon at resource 32512.
            IntPtr handle = LoadImage(GetModuleHandle(null), new IntPtr(32512), 1, 32, 32, 0x8000);
            if (handle != IntPtr.Zero) Icon = (Icon)Icon.FromHandle(handle).Clone();
        }
        else Icon = Icon.ExtractAssociatedIcon(typeof(ClickLock).Assembly.Location);
        ClientSize = new Size(304, 200);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(24, 24, 24);
        ShowInTaskbar = true;
        if (!preview) LoadSettings();
        AccessibleName = "Click Lock. Mouse and keyboard locked. Click Restore access or the upper-right close button to unlock.";
    }
    private Bitmap RenderFrame()
    {
        Bitmap frame = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        PaintFrame(frame);
        return frame;
    }
    private void PaintFrame(Bitmap frame)
    {
        using (Graphics g = Graphics.FromImage(frame))
        {
            g.Clear(Color.Transparent);
            g.ScaleTransform(scale, scale);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath card = Rounded(new Rectangle(0, 0, 303, 199), CornerRadius))
            using (SolidBrush bg = new SolidBrush(BackColor))
            using (Pen edge = new Pen(Color.FromArgb(65, 65, 65)))
            { g.FillPath(bg, card); g.DrawPath(edge, card); }
            using (SolidBrush dot = new SolidBrush(Color.FromArgb(174, 174, 174))) g.FillEllipse(dot, 17, 18, 5, 5);
            DrawText(g, "CLICK LOCK", new Rectangle(29, 12, 145, 18), smallFont, Color.FromArgb(174, 174, 174));
            if (closeHover || closePressed)
                using (GraphicsPath shape = Rounded(closeBounds, 7))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(53, 53, 53))) g.FillPath(brush, shape);
            using (Pen cross = new Pen(Color.FromArgb(205, 205, 205), 1.5f))
            { g.DrawLine(cross, 276, 17, 284, 25); g.DrawLine(cross, 284, 17, 276, 25); }
            using (var tile = Rounded(new Rectangle(17, 47, 32, 32), 7))
            using (var dark = new SolidBrush(Color.FromArgb(36,36,36)))
            using (var line = new Pen(Color.FromArgb(237,237,237), 1.75f))
            {
                g.FillPath(dark, tile);
                line.StartCap = line.EndCap = LineCap.Round;
                g.DrawArc(line, 28.5f, 53.75f, 9, 9, 180, 180);
                g.DrawLine(line, 28.5f, 58, 28.5f, 61); g.DrawLine(line, 37.5f, 58, 37.5f, 61);
                using (var body = Rounded(new Rectangle(26, 61, 14, 11), 2)) g.DrawPath(line, body);
                g.DrawLine(line, 33, 65.75f, 33, 68);
            }
            DrawText(g, "Input paused", new Rectangle(62, 43, 225, 26), titleFont, Color.FromArgb(242, 242, 242));
            DrawText(g, "Keyboard and clicks are paused", new Rectangle(62, 72, 225, 19), bodyFont, Color.FromArgb(185, 185, 185));
            DrawText(g, "Shading", new Rectangle(16, 110, 68, 20), bodyFont, Color.FromArgb(185, 185, 185));
            using (Pen track = new Pen(Color.FromArgb(94, 94, 94), 4)) { track.StartCap = track.EndCap = LineCap.Round; g.DrawLine(track, 88, 119, 243, 119); }
            int thumb = sliderBounds.Left + (int)Math.Round(shading * (double)sliderBounds.Width / MaximumShading);
            using (Pen active = new Pen(Color.FromArgb(202, 202, 202), 4)) { active.StartCap = active.EndCap = LineCap.Round; g.DrawLine(active, 88, 119, thumb, 119); }
            using (SolidBrush knob = new SolidBrush(Color.FromArgb(240, 240, 240))) g.FillEllipse(knob, thumb - 6, 113, 12, 12);
            DrawText(g, shading + "%", new Rectangle(255, 110, 42, 20), smallFont, Color.FromArgb(170, 170, 170));
            Color buttonColor = restorePressed ? Color.FromArgb(196, 196, 196) : (buttonHover ? Color.FromArgb(222, 222, 222) : Color.FromArgb(240, 240, 240));
            using (GraphicsPath button = Rounded(restoreBounds, 10))
            using (SolidBrush fill = new SolidBrush(buttonColor))
                g.FillPath(fill, button);
            using (SolidBrush text = new SolidBrush(Color.FromArgb(20, 20, 20)))
            using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString("Restore access", buttonFont, text, restoreBounds, format);
        }
    }
    protected override void OnPaint(PaintEventArgs e) { RefreshSurface(); }
    protected override void OnPaintBackground(PaintEventArgs e) { }

    private void FreeSurface()
    {
        if (surface != null) { surface.Dispose(); surface = null; }
        if (previousBitmap != IntPtr.Zero) SelectObject(memoryDC, previousBitmap);
        if (dib != IntPtr.Zero) DeleteObject(dib);
        if (memoryDC != IntPtr.Zero) DeleteDC(memoryDC);
        previousBitmap = dib = memoryDC = IntPtr.Zero;
        paintedState = -1;
    }
    private void EnsureSurface()
    {
        if (surface != null && surface.Size == ClientSize) return;
        FreeSurface();
        // Keep one top-down BGRA buffer shared by GDI+ and the layered window.
        // Only a size change needs a new surface.
        try
        {
            memoryDC = CreateCompatibleDC(IntPtr.Zero);
            if (memoryDC == IntPtr.Zero) throw new InvalidOperationException("No drawing context.");
            var info = new BitmapInfo { Size = Marshal.SizeOf(typeof(BitmapInfo)), Width = Width,
                Height = -Height, Planes = 1, Bits = 32 };
            IntPtr bits;
            dib = CreateDIBSection(memoryDC, ref info, 0, out bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || bits == IntPtr.Zero)
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            previousBitmap = SelectObject(memoryDC, dib);
            if (previousBitmap == IntPtr.Zero) throw new InvalidOperationException("No drawing surface.");
            surface = new Bitmap(Width, Height, Width * 4, PixelFormat.Format32bppPArgb, bits);
        }
        catch { FreeSurface(); throw; }
    }
    private void RefreshSurface()
    {
        if (!IsHandleCreated || !Visible || IsDisposed || resourcesDisposed) return;
        EnsureSurface();
        int state = shading | (restorePressed ? 128 : 0) | (buttonHover ? 256 : 0)
            | (closeHover || closePressed ? 512 : 0);
        if (state == paintedState) return;
        PaintFrame(surface);
        POINT position = new POINT { X = Left, Y = Top };
        POINT origin = new POINT();
        SIZE size = new SIZE(Width, Height);
        BLEND blend = new BLEND { Alpha = 255, Format = 1 };
        if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref position, ref size, memoryDC, ref origin, 0, ref blend, 2))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        paintedState = state;
    }

    private void DrawText(Graphics g, string text, Rectangle bounds, Font font, Color color)
    {
        using (SolidBrush brush = new SolidBrush(color))
        using (StringFormat format = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap })
            g.DrawString(text, font, brush, bounds, format);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point local = Logical(e.Location);
        if (dragging)
        {
            Location = new Point(System.Windows.Forms.Cursor.Position.X - dragOffset.X, System.Windows.Forms.Cursor.Position.Y - dragOffset.Y);
            return;
        }
        if (sliding) { SetShading(local.X); return; }
        bool button = restoreBounds.Contains(local), close = closeBounds.Contains(local);
        if (button != buttonHover || close != closeHover)
        {
            buttonHover = button; closeHover = close; RefreshSurface();
        }
        Cursor = button || close || sliderHitBounds.Contains(local) ? Cursors.Hand : (local.Y < 38 ? Cursors.SizeAll : Cursors.Default);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Point local = Logical(e.Location);
        if (sliderHitBounds.Contains(local)) { sliding = true; Capture = true; SetShading(local.X); }
        else if (restoreBounds.Contains(local)) { restorePressed = true; Capture = true; RefreshSurface(); }
        else if (closeBounds.Contains(local)) { closePressed = true; Capture = true; RefreshSurface(); }
        else if (local.Y < 38) { dragging = true; dragOffset = e.Location; Capture = true; }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        Point local = Logical(e.Location);
        bool unlock = (restorePressed && restoreBounds.Contains(local)) || (closePressed && closeBounds.Contains(local));
        if (dragging) FitToDisplay(Screen.FromPoint(System.Windows.Forms.Cursor.Position));
        if (sliding) SetShading(local.X);
        dragging = sliding = restorePressed = closePressed = false;
        Capture = false;
        if (unlock) Close(); else RefreshSurface();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        bool changed = dragging || sliding;
        dragging = sliding = restorePressed = closePressed = false;
        if (changed && !IsDisposed) FitToDisplay(Screen.FromControl(this));
        RefreshSurface();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (!buttonHover && !closeHover) return;
        buttonHover = closeHover = false;
        RefreshSurface();
    }
    private void InitializeShading()
    {
        if (shading == 0 && !preview) { BringToFront(); Activate(); return; }
        foreach (Screen screen in Screen.AllScreens)
        {
            Shade shade = new Shade { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Bounds = screen.Bounds, BackColor = Color.Black, ShowInTaskbar = false, TopMost = true, Opacity = shading / 100.0 };
            shades.Add(shade);
        }
        ApplyShading(); BringToFront(); Activate();
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (preview) { RefreshSurface(); return; }
        try
        {
            try { SetScale((int)GetDpiForWindow(Handle)); }
            catch (EntryPointNotFoundException) { }
            FitToDisplay(Screen.FromControl(this));
            RefreshSurface();
            mouseCallback = FilterMouse;
            keyboardCallback = FilterKeyboard;
            IntPtr instance = GetModuleHandle(null);
            mouseHook = SetWindowsHookEx(MouseHookId, mouseCallback, instance, 0);
            if (mouseHook == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            keyboardHook = SetWindowsHookEx(KeyboardHookId, keyboardCallback, instance, 0);
            if (keyboardHook == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            InitializeShading();
            active = true;
        }
        catch (Exception error)
        {
            Release();
            MessageBox.Show("Could not lock input. Access has been restored.\n\n" + error.Message, "Click Lock");
            Close();
        }
    }

    private bool IsControl(Point point)
    {
        Point local = Logical(new Point(point.X - Left, point.Y - Top));
        if (local.X < 0 || local.X >= 304 || local.Y < 0 || local.Y >= 200) return false;
        return local.Y < 38 || sliderHitBounds.Contains(local) || restoreBounds.Contains(local);
    }
    private IntPtr FilterMouse(int code, IntPtr message, IntPtr data)
    {
        long kind = message.ToInt64();
        if (code < 0 || kind == MouseMoveMessage)
            return CallNextHookEx(mouseHook, code, message, data);

        // Only a primary-button gesture on our own controls can pass. A captured
        // release must reach the popup even when the pointer leaves the window.
        if (kind == LeftButtonUpMessage && Capture)
            return CallNextHookEx(mouseHook, code, message, data);
        if (kind == LeftButtonDownMessage || kind == LeftButtonUpMessage)
        {
            Point point = new Point(Marshal.ReadInt32(data), Marshal.ReadInt32(data, 4));
            if (IsControl(point) && WindowFromPoint(point) == Handle)
                return CallNextHookEx(mouseHook, code, message, data);
        }
        return new IntPtr(1);
    }
    private IntPtr FilterKeyboard(int code, IntPtr message, IntPtr data)
    {
        return code >= 0 ? new IntPtr(1) : CallNextHookEx(keyboardHook, code, message, data);
    }
    private void Release()
    {
        active = false;
        if (keyboardHook != IntPtr.Zero) { UnhookWindowsHookEx(keyboardHook); keyboardHook = IntPtr.Zero; }
        if (mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(mouseHook); mouseHook = IntPtr.Zero; }
        ClearShades();
    }
    private void ClearShades()
    {
        foreach (Form shade in shades) shade.Dispose();
        shades.Clear();
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { Release(); SaveSettings(); base.OnFormClosing(e); }
    protected override void OnFormClosed(FormClosedEventArgs e) { Release(); base.OnFormClosed(e); }
    protected override void Dispose(bool disposing)
    {
        if (disposing && !resourcesDisposed)
        {
            resourcesDisposed = true;
            Release();
            FreeSurface();
            smallFont.Dispose(); bodyFont.Dispose(); titleFont.Dispose(); buttonFont.Dispose();
            Icon ownedIcon = Icon;
            Icon = null;
            if (ownedIcon != null) ownedIcon.Dispose();
        }
        base.Dispose(disposing);
    }

    [STAThread] private static void Main(string[] args)
    {
        try { if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware(); }
        catch (EntryPointNotFoundException) { SetProcessDPIAware(); }
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        if (args.Length > 0 && !(args.Length == 2 && args[0] == "--preview"))
        {
            MessageBox.Show("Run ClickLock.exe without arguments to lock input.\n\nFor a safe image preview:\nClickLock.exe --preview <output.png>", "Click Lock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (args.Length == 2 && args[0] == "--preview")
        {
            using (ClickLock popup = new ClickLock(true))
            {
                using (Bitmap bitmap = popup.RenderFrame())
                    bitmap.Save(args[1], ImageFormat.Png);
            }
            return;
        }
        bool first;
        using (System.Threading.Mutex mutex = new System.Threading.Mutex(true, "Local\\CodexClickLock", out first))
        {
            if (!first) return;
            using (ClickLock popup = new ClickLock(false))
            {
                Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs error)
                {
                    popup.Release();
                    popup.Close();
                    MessageBox.Show("Click Lock stopped and restored access.\n\n" + error.Exception.Message, "Click Lock", MessageBoxButtons.OK, MessageBoxIcon.Error);
                };
                Application.Run(popup);
            }
        }
    }
}
