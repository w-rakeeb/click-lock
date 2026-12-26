using System;
using System.Collections;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class ClickLockTests
{
    [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern int GetGuiResources(IntPtr process, int flag);
    [StructLayout(LayoutKind.Sequential)] private struct Mouse { public int X, Y; public uint Data, Flags, Time; public UIntPtr Extra; }
    private static Type popupType;
    private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private static int checks;
    private static object Call(Form form, string method, params object[] args) { return popupType.GetMethod(method, Private).Invoke(form, args); }
    private static object Field(Form form, string field) { return popupType.GetField(field, Private).GetValue(form); }
    private static Form Popup(bool preview) { return (Form)Activator.CreateInstance(popupType, new object[] { preview }); }
    private static MouseEventArgs MouseAt(int x, int y) { return new MouseEventArgs(MouseButtons.Left, 1, x, y, 0); }
    private static void Check(bool pass, string label) { if (!pass) throw new Exception(label); checks++; Console.WriteLine("PASS: " + label); }
    private static void Click(Form popup, int x, int y) { Call(popup, "OnMouseDown", MouseAt(x, y)); Call(popup, "OnMouseUp", MouseAt(x, y)); }
    private static Bitmap Frame(Form popup) { return (Bitmap)Call(popup, "RenderFrame"); }

    [STAThread] private static int Main()
    {
        try
        {
            SetProcessDPIAware(); Application.EnableVisualStyles();
            popupType = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ClickLock.exe")).GetType("ClickLock");
            using (Form popup = Popup(true))
            {
                popup.Show(); Call(popup, "InitializeShading"); Application.DoEvents();
                IList shades = (IList)Field(popup, "shades");
                Check(shades.Count == Screen.AllScreens.Length, "shading spans every monitor");
                using (Bitmap frame = Frame(popup))
                {
                    Point[] corners = { Point.Empty, new Point(frame.Width - 1, 0), new Point(0, frame.Height - 1), new Point(frame.Width - 1, frame.Height - 1) };
                    foreach (Point point in corners) Check(frame.GetPixel(point.X, point.Y).A == 0, "corner has true transparency");
                    int blended = 0;
                    for (int y = 0; y < 18; y++) for (int x = 0; x < 18; x++) { int alpha = frame.GetPixel(x, y).A; if (alpha > 0 && alpha < 255) blended++; }
                    Check(blended > 10, "rounded edge blends instead of jagged clipping");
                    Check(frame.GetPixel(150, 100).A == 255, "popup interior is opaque");
                    frame.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "popup-preview.png"), ImageFormat.Png);
                    using (Bitmap composed = new Bitmap(frame.Width + 32, frame.Height + 32))
                    using (Graphics g = Graphics.FromImage(composed))
                    {
                        g.Clear(Color.FromArgb(45, 45, 45)); g.DrawImageUnscaled(frame, 16, 16);
                        composed.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "corner-preview.png"), ImageFormat.Png);
                    }
                }
                foreach (Form shade in shades) Check(shade.Region == null && shade.Owner == null, "shading is continuous behind transparent corners");
                Point button = popup.PointToScreen(new Point(150, 167));
                Check(WindowFromPoint(button) == popup.Handle, "Windows directs Restore clicks to the real popup");
                Check(WindowFromPoint(popup.PointToScreen(Point.Empty)) != popup.Handle, "transparent corner has no invisible mouse target");
                IntPtr data = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Mouse)));
                try
                {
                    Marshal.StructureToPtr(new Mouse { X = button.X, Y = button.Y }, data, false);
                    Check((IntPtr)Call(popup, "FilterMouse", 0, new IntPtr(0x201), data) == IntPtr.Zero, "popup clicks pass mouse filter");
                    foreach (int msg in new int[] {0x204,0x205,0x207,0x208,0x20A,0x20B,0x20C,0x20E})
                        Check((IntPtr)Call(popup, "FilterMouse", 0, new IntPtr(msg), data) == new IntPtr(1), "block non-primary input over popup " + msg);
                    Marshal.StructureToPtr(new Mouse { X = popup.Left + 100, Y = popup.Top + 70 }, data, false);
                    Check((IntPtr)Call(popup, "FilterMouse", 0, new IntPtr(0x201), data) == new IntPtr(1), "non-interactive popup text does not accept clicks");
                    Marshal.StructureToPtr(new Mouse { X = popup.Left, Y = popup.Top }, data, false);
                    Check((IntPtr)Call(popup, "FilterMouse", 0, new IntPtr(0x201), data) == new IntPtr(1), "clicks through transparent corners stay blocked");
                    Call(popup, "OnMouseDown", MouseAt(100, 20)); Check((bool)Field(popup, "dragging"), "header starts dragging");
                    Check((IntPtr)Call(popup, "FilterMouse", 0, new IntPtr(0x202), data) == IntPtr.Zero, "captured mouse release passes filter");
                    Call(popup, "OnMouseUp", MouseAt(100, 20));
                    Check(!(bool)Field(popup, "dragging") && !popup.Capture, "drag release clears capture");
                }
                finally { Marshal.FreeHGlobal(data); }
                popup.Location = new Point(popup.Left + 16, popup.Top + 12); Application.DoEvents();
                Check(WindowFromPoint(popup.PointToScreen(new Point(150, 167))) == popup.Handle, "popup remains above shading after movement");
                Click(popup, 243, 119); Check((int)Field(popup, "shading") == 100, "slider reaches 100 percent");
                foreach (Form shade in shades) Check(shade.Opacity == 1.0 && shade.BackColor == Color.Black, "maximum shading is fully opaque black");
                Check(WindowFromPoint(popup.PointToScreen(new Point(150, 167))) == popup.Handle, "Restore remains accessible at full darkness");
                Click(popup, 88, 119); Check((int)Field(popup, "shading") == 0, "slider reaches zero");
                foreach (Form shade in shades) Check(!shade.Visible, "zero shading hides monitor cover");
                Click(popup, 160, 119);
                Check(WindowFromPoint(popup.PointToScreen(new Point(150, 167))) == popup.Handle, "re-enabled shading stays behind controls");
                Call(popup, "OnMouseDown", MouseAt(160, 119)); popup.Capture = false;
                Check(!(bool)Field(popup, "sliding"), "lost capture cancels slider interaction");
                Call(popup, "OnMouseDown", MouseAt(150, 167)); Call(popup, "OnMouseUp", MouseAt(4, 100));
                Check(popup.Visible, "releasing outside Restore does not unlock");
                foreach (int dpi in new int[] { 120, 144, 192, 96 })
                {
                    Call(popup, "SetScale", dpi);
                    Check(popup.Width == 304 * dpi / 96 && popup.Height == 200 * dpi / 96, "scaled popup size at " + dpi);
                    Click(popup, 243*dpi/96, 119*dpi/96);
                    Check((int)Field(popup, "shading") == 100, "scaled full shading at " + dpi);
                    Click(popup, 88*dpi/96, 119*dpi/96);
                    Check((int)Field(popup, "shading") == 0, "scaled zero shading at " + dpi);
                }
                Click(popup, 160, 119);
                object cached = Field(popup, "surface");
                Call(popup, "SetShading", 160);
                Check(object.ReferenceEquals(cached, Field(popup, "surface")), "unchanged slider reuses surface");
                popup.Location = new Point(Screen.PrimaryScreen.Bounds.Right - 8, Screen.PrimaryScreen.Bounds.Top);
                Call(popup, "FitToDisplay", Screen.PrimaryScreen);
                Check(Screen.PrimaryScreen.WorkingArea.Contains(popup.Bounds), "offscreen controls are brought back into view");
                int initial = GetGuiResources(Process.GetCurrentProcess().Handle, 0);
                for (int i = 0; i < 80; i++) Call(popup, "SetShading", 100 + i);
                Check(GetGuiResources(Process.GetCurrentProcess().Handle, 0) - initial <= 2, "repeated rendering does not leak GDI handles");
                Check(popup.Icon != null, "embedded app icon loads");
                Check((IntPtr)Field(popup, "mouseHook") == IntPtr.Zero && (IntPtr)Field(popup, "keyboardHook") == IntPtr.Zero, "verification installs no global input hooks");
                Click(popup, 150, 167); Check(!popup.Visible && shades.Count == 0, "Restore closes popup and removes all shading");
            }
            using (Form popup = Popup(true))
            {
                popup.Show(); Call(popup, "InitializeShading"); Application.DoEvents(); Click(popup, 280, 20);
                Check(!popup.Visible, "close button restores access");
            }
            using (Form popup = Popup(false))
            {
                Rectangle area = Screen.PrimaryScreen.WorkingArea; popup.Location = new Point(area.Left + 40, area.Top + 40);
                Call(popup, "SetShading", 200); Call(popup, "SaveSettings");
                using (Form restored = Popup(false)) Check(restored.Location == popup.Location && (int)Field(restored, "shading") == (int)Field(popup, "shading"), "position and shading survive atomic settings save");
            }
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.xml"), "broken xml");
            using (Form popup = Popup(false)) Check(Screen.FromControl(popup).WorkingArea.Contains(popup.Bounds), "invalid settings recover to a visible position");
            Console.WriteLine(checks + " checks passed. No live global input blocking was activated."); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
