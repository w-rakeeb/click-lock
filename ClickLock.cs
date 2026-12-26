using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class ClickLock : Form
{
    private const int CornerRadius = 16;
    private const int MaximumShading = 100;
    private const int MouseHookId = 14, KeyboardHookId = 13;
    private const long MouseMoveMessage = 0x0200, LeftButtonUpMessage = 0x0202;
    private IntPtr mouseHook, keyboardHook;
    private HookProc mouseCallback, keyboardCallback;
    private delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X; public int Y; }
    [StructLayout(LayoutKind.Sequential)] private struct MOUSE { public POINT point; public uint mouseData; public uint flags; public uint time; public UIntPtr extra; }
    [DllImport("user32.dll", SetLastError=true)] private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr handle);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr handle, int code, IntPtr message, IntPtr data);
    [StructLayout(LayoutKind.Sequential)] private struct SIZE { public int Width, Height; public SIZE(int w, int h) { Width = w; Height = h; } }
    [StructLayout(LayoutKind.Sequential, Pack=1)] private struct BLEND { public byte Operation, Flags, Alpha, Format; }
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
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
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x20 | 0x08000000; return cp; }
        }
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0084) { message.Result = new IntPtr(-1); return; }
            base.WndProc(ref message);
        }
    }
    private void LoadSettings()
    {
        StartPosition = FormStartPosition.Manual;
        Rectangle area = Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
        try
        {
            System.Xml.XmlDocument doc = new System.Xml.XmlDocument();
            doc.XmlResolver = null;
            using (System.Xml.XmlReader reader = System.Xml.XmlReader.Create(settingsPath, new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4096 }))
                doc.Load(reader);
            int x, y, savedShading;
            if (doc.DocumentElement == null || !int.TryParse(doc.DocumentElement.GetAttribute("x"), out x) || !int.TryParse(doc.DocumentElement.GetAttribute("y"), out y) || !int.TryParse(doc.DocumentElement.GetAttribute("shading"), out savedShading)) return;
            shading = Math.Max(0, Math.Min(MaximumShading, savedShading));
            Rectangle saved = new Rectangle(x, y, Width, Height);
            foreach (Screen screen in Screen.AllScreens)
                if (screen.WorkingArea.Contains(saved)) { Location = saved.Location; break; }
        }
        catch (Exception error) { Trace.WriteLine("Settings load: " + error.Message); }
    }
    private void SaveSettings()
    {
        if (preview) return;
        try
        {
            System.Xml.XmlDocument doc = new System.Xml.XmlDocument();
            System.Xml.XmlElement root = doc.CreateElement("ClickLock");
            root.SetAttribute("x", Left.ToString()); root.SetAttribute("y", Top.ToString());
            root.SetAttribute("shading", shading.ToString()); doc.AppendChild(root);
            string temporary = settingsPath + ".tmp";
            doc.Save(temporary);
            if (File.Exists(settingsPath)) File.Replace(temporary, settingsPath, null);
            else File.Move(temporary, settingsPath);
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
        shading = Math.Max(0, Math.Min(MaximumShading, (int)Math.Round((x - sliderBounds.Left) * (double)MaximumShading / sliderBounds.Width)));
        ApplyShading();
    }
    private readonly bool preview;
    private bool resourcesDisposed;
    private bool buttonHover, closeHover;
    private readonly Rectangle restoreBounds = new Rectangle(16, 150, 272, 34);
    private readonly Rectangle closeBounds = new Rectangle(267, 8, 26, 26);
    private readonly Rectangle sliderHitBounds = new Rectangle(81, 105, 169, 28);
    private readonly Font smallFont = new Font("Segoe UI", 8);
    private readonly Font bodyFont = new Font("Segoe UI", 9);
    private readonly Font titleFont = new Font("Segoe UI", 14, FontStyle.Bold);
    private readonly Font buttonFont = new Font("Segoe UI", 10, FontStyle.Bold);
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
    public ClickLock(bool previewOnly)
    {
        preview = previewOnly;
        Text = "Click Lock";
        Icon = Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
        ClientSize = new Size(304, 200);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(24, 24, 24);
        DoubleBuffered = true;
        if (!preview) LoadSettings();
        AccessibleName = "Click Lock. Mouse and keyboard locked. Click Restore access or the upper-right close button to unlock.";
    }
    private Bitmap RenderFrame()
    {
        Bitmap frame = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(frame))
        {
            g.Clear(Color.Transparent);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath card = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius))
            using (SolidBrush bg = new SolidBrush(BackColor))
            using (Pen edge = new Pen(Color.FromArgb(56, 56, 56)))
            { g.FillPath(bg, card); g.DrawPath(edge, card); }
            using (SolidBrush dot = new SolidBrush(Color.FromArgb(150, 150, 150))) g.FillEllipse(dot, 17, 18, 5, 5);
            DrawText(g, "CLICK LOCK", new Rectangle(29, 12, 145, 18), smallFont, Color.FromArgb(150, 150, 150));
            if (closeHover)
                using (GraphicsPath shape = Rounded(closeBounds, 7))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(45, 45, 45))) g.FillPath(brush, shape);
            using (Pen cross = new Pen(Color.FromArgb(160, 160, 160), 1.5f))
            { g.DrawLine(cross, 276, 17, 284, 25); g.DrawLine(cross, 284, 17, 276, 25); }
            if (Icon != null) g.DrawIcon(Icon, new Rectangle(17, 47, 32, 32));
            DrawText(g, "Input paused", new Rectangle(62, 43, 225, 26), titleFont, Color.FromArgb(242, 242, 242));
            DrawText(g, "Mouse and keyboard are locked", new Rectangle(62, 72, 225, 19), bodyFont, Color.FromArgb(155, 155, 155));
            DrawText(g, "Shading", new Rectangle(16, 110, 68, 20), bodyFont, Color.FromArgb(155, 155, 155));
            using (Pen track = new Pen(Color.FromArgb(80, 80, 80), 4)) { track.StartCap = track.EndCap = LineCap.Round; g.DrawLine(track, 88, 119, 243, 119); }
            int thumb = sliderBounds.Left + (int)Math.Round(shading * (double)sliderBounds.Width / MaximumShading);
            using (Pen active = new Pen(Color.FromArgb(180, 180, 180), 4)) { active.StartCap = active.EndCap = LineCap.Round; g.DrawLine(active, 88, 119, thumb, 119); }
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
        return frame;
    }
    protected override void OnPaint(PaintEventArgs e) { RefreshSurface(); }
    protected override void OnPaintBackground(PaintEventArgs e) { }

    private void RefreshSurface()
    {
        if (!IsHandleCreated || !Visible || IsDisposed || resourcesDisposed) return;
        using (Bitmap frame = RenderFrame())
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr memory = IntPtr.Zero, bitmap = IntPtr.Zero, previous = IntPtr.Zero;
            try
            {
                memory = CreateCompatibleDC(screen);
                if (screen == IntPtr.Zero || memory == IntPtr.Zero) throw new InvalidOperationException("Could not create the drawing surface.");
                bitmap = frame.GetHbitmap(Color.FromArgb(0));
                previous = SelectObject(memory, bitmap);
                POINT position = new POINT { X = Left, Y = Top };
                POINT origin = new POINT();
                SIZE size = new SIZE(Width, Height);
                BLEND blend = new BLEND { Alpha = 255, Format = 1 };
                if (!UpdateLayeredWindow(Handle, screen, ref position, ref size, memory, ref origin, 0, ref blend, 2))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            }
            finally
            {
                if (previous != IntPtr.Zero) SelectObject(memory, previous);
                if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
                if (memory != IntPtr.Zero) DeleteDC(memory);
                if (screen != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screen);
            }
        }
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
        if (dragging)
        {
            Location = new Point(System.Windows.Forms.Cursor.Position.X - dragOffset.X, System.Windows.Forms.Cursor.Position.Y - dragOffset.Y);
            return;
        }
        if (sliding) { SetShading(e.X); return; }
        bool button = restoreBounds.Contains(e.Location), close = closeBounds.Contains(e.Location);
        if (button != buttonHover || close != closeHover)
        {
            buttonHover = button; closeHover = close; RefreshSurface();
        }
        Cursor = button || close || sliderHitBounds.Contains(e.Location) ? Cursors.Hand : (e.Y < 38 ? Cursors.SizeAll : Cursors.Default);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (sliderHitBounds.Contains(e.Location)) { sliding = true; Capture = true; SetShading(e.X); }
        else if (restoreBounds.Contains(e.Location)) { restorePressed = true; Capture = true; RefreshSurface(); }
        else if (closeBounds.Contains(e.Location)) { closePressed = true; Capture = true; RefreshSurface(); }
        else if (e.Y < 38) { dragging = true; dragOffset = e.Location; Capture = true; }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        bool unlock = (restorePressed && restoreBounds.Contains(e.Location)) || (closePressed && closeBounds.Contains(e.Location));
        bool changed = dragging || sliding;
        dragging = sliding = restorePressed = closePressed = false;
        Capture = false;
        if (changed) SaveSettings();
        if (unlock) Close(); else RefreshSurface();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        bool changed = dragging || sliding;
        dragging = sliding = restorePressed = closePressed = false;
        if (changed) SaveSettings();
        RefreshSurface();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        buttonHover = closeHover = false;
        RefreshSurface();
    }
    private void InitializeShading()
    {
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
        RefreshSurface();
        if (preview) return;
        try
        {
            InitializeShading();
            mouseCallback = FilterMouse;
            keyboardCallback = FilterKeyboard;
            using (Process current = Process.GetCurrentProcess())
            using (ProcessModule module = current.MainModule)
            {
                IntPtr instance = GetModuleHandle(module.ModuleName);
                mouseHook = SetWindowsHookEx(MouseHookId, mouseCallback, instance, 0);
                if (mouseHook == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                keyboardHook = SetWindowsHookEx(KeyboardHookId, keyboardCallback, instance, 0);
                if (keyboardHook == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        catch (Exception error)
        {
            Release();
            MessageBox.Show("Could not lock input. Access has been restored.\n\n" + error.Message, "Click Lock");
            Close();
        }
    }

    private bool ContainsPopupPoint(int x, int y)
    {
        int localX = x - Left, localY = y - Top;
        if (localX < 0 || localY < 0 || localX >= Width || localY >= Height) return false;
        int cx = Math.Max(CornerRadius, Math.Min(Width - CornerRadius - 1, localX));
        int cy = Math.Max(CornerRadius, Math.Min(Height - CornerRadius - 1, localY));
        int dx = localX - cx, dy = localY - cy;
        return dx * dx + dy * dy <= CornerRadius * CornerRadius;
    }

    private IntPtr FilterMouse(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0 && Capture && message.ToInt64() == LeftButtonUpMessage) return CallNextHookEx(mouseHook, code, message, data);
        if (code >= 0 && message.ToInt64() != MouseMoveMessage)
        {
            MOUSE mouse = (MOUSE)Marshal.PtrToStructure(data, typeof(MOUSE));
            if (!ContainsPopupPoint(mouse.point.X, mouse.point.Y)) return new IntPtr(1);
        }
        return CallNextHookEx(mouseHook, code, message, data);
    }
    private IntPtr FilterKeyboard(int code, IntPtr message, IntPtr data)
    {
        return code >= 0 ? new IntPtr(1) : CallNextHookEx(keyboardHook, code, message, data);
    }
    private void Release()
    {
        if (keyboardHook != IntPtr.Zero) { UnhookWindowsHookEx(keyboardHook); keyboardHook = IntPtr.Zero; }
        if (mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(mouseHook); mouseHook = IntPtr.Zero; }
        foreach (Form shade in shades) { shade.Close(); shade.Dispose(); } shades.Clear();
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { SaveSettings(); Release(); base.OnFormClosing(e); }
    protected override void OnFormClosed(FormClosedEventArgs e) { Release(); base.OnFormClosed(e); }
    protected override void Dispose(bool disposing)
    {
        if (disposing && !resourcesDisposed)
        {
            resourcesDisposed = true;
            Release();
            smallFont.Dispose(); bodyFont.Dispose(); titleFont.Dispose(); buttonFont.Dispose();
            Icon ownedIcon = Icon;
            Icon = null;
            if (ownedIcon != null) ownedIcon.Dispose();
        }
        base.Dispose(disposing);
    }

    [STAThread] private static void Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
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
                popup.Show();
                Application.DoEvents();
                using (Bitmap bitmap = popup.RenderFrame())
                    bitmap.Save(args[1], ImageFormat.Png);
                popup.Close();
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
