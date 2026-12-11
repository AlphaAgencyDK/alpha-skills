// ScreenMark: full-screen overlay to box areas of the screen and attach a note.
// Compiled at runtime by mark.ps1 via Add-Type (Windows PowerShell 5.1 = C# 5: keep syntax old).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace ScreenMark
{
    public static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);

        // Per-monitor DPI awareness so screen capture and mouse coordinates are physical pixels.
        public static void MakeDpiAware()
        {
            try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch (Exception) { }
            try { SetProcessDPIAware(); } catch (Exception) { }
        }

        public static string ForegroundTitle()
        {
            StringBuilder sb = new StringBuilder(512);
            GetWindowText(GetForegroundWindow(), sb, sb.Capacity);
            return sb.ToString();
        }
    }

    public class OverlayForm : Form
    {
        readonly Bitmap shot;
        readonly Bitmap dim;
        public readonly List<Rectangle> Rects = new List<Rectangle>();
        Point start;
        bool dragging;
        Rectangle cur = Rectangle.Empty;
        readonly TextBox box;
        public bool Saved;

        public static readonly Color Red = Color.FromArgb(255, 40, 40);
        static readonly Font NumFont = new Font("Segoe UI", 11f, FontStyle.Bold);

        public OverlayForm(Bitmap shot, Rectangle vs)
        {
            this.shot = shot;
            dim = new Bitmap(shot);
            using (Graphics g = Graphics.FromImage(dim))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
                g.FillRectangle(b, 0, 0, dim.Width, dim.Height);

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = vs;
            TopMost = true;
            ShowInTaskbar = false;
            KeyPreview = true;
            DoubleBuffered = true;
            Cursor = Cursors.Cross;

            Rectangle mon = Screen.FromPoint(System.Windows.Forms.Cursor.Position).Bounds;
            Panel p = new Panel();
            p.BackColor = Color.FromArgb(32, 32, 32);
            p.Size = new Size(780, 80);
            p.Location = new Point(mon.X - vs.X + (mon.Width - p.Width) / 2, mon.Y - vs.Y + 24);
            p.Cursor = Cursors.Default;

            Label hint = new Label();
            hint.Text = "Drag to box the problem (several boxes allowed).  Right-click: undo box.  Enter: save.  Esc: cancel.";
            hint.ForeColor = Color.Gainsboro;
            hint.Font = new Font("Segoe UI", 9f);
            hint.Location = new Point(12, 8);
            hint.Size = new Size(756, 20);

            box = new TextBox();
            box.Font = new Font("Segoe UI", 12f);
            box.Location = new Point(12, 36);
            box.Width = 756;

            p.Controls.Add(hint);
            p.Controls.Add(box);
            Controls.Add(p);

            Shown += delegate
            {
                Native.SetForegroundWindow(Handle);
                Activate();
                box.Focus();
            };
        }

        public string Note { get { return box.Text.Trim(); } }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                Saved = false;
                Close();
                return;
            }
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                if (Rects.Count == 0 && Note.Length == 0)
                {
                    System.Media.SystemSounds.Beep.Play();
                    return;
                }
                Saved = true;
                Close();
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                if (Rects.Count > 0) { Rects.RemoveAt(Rects.Count - 1); Invalidate(); }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            start = e.Location;
            cur = new Rectangle(e.Location, Size.Empty);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging) return;
            Rectangle old = cur;
            cur = Norm(start, e.Location);
            Rectangle inv = Rectangle.Union(old, cur);
            inv.Inflate(30, 30);
            Invalidate(inv);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!dragging || e.Button != MouseButtons.Left) return;
            dragging = false;
            if (cur.Width > 6 && cur.Height > 6) Rects.Add(cur);
            Rectangle inv = cur;
            inv.Inflate(30, 30);
            cur = Rectangle.Empty;
            Invalidate(inv);
            box.Focus();
        }

        static Rectangle Norm(Point a, Point b)
        {
            return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle clip = e.ClipRectangle;
            g.DrawImage(dim, clip, clip, GraphicsUnit.Pixel);
            List<Rectangle> all = new List<Rectangle>(Rects);
            if (dragging && cur.Width > 0 && cur.Height > 0) all.Add(cur);
            using (Pen pen = new Pen(Red, 3))
            {
                for (int i = 0; i < all.Count; i++)
                {
                    Rectangle r = all[i];
                    g.DrawImage(shot, r, r, GraphicsUnit.Pixel);
                    g.DrawRectangle(pen, r);
                    if (i < Rects.Count) DrawNum(g, i + 1, r);
                }
            }
        }

        public static void DrawNum(Graphics g, int n, Rectangle r)
        {
            Rectangle tag = new Rectangle(r.X - 1, r.Y - 24, 24, 22);
            if (tag.Y < 0) tag.Y = r.Y + 1;
            using (SolidBrush b = new SolidBrush(Red)) g.FillRectangle(b, tag);
            TextRenderer.DrawText(g, n.ToString(), NumFont, tag, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            dim.Dispose();
            base.OnFormClosed(e);
        }
    }

    public static class Marker
    {
        // Shows the overlay; returns the saved JSON path, or null if cancelled.
        public static string Capture(string dir)
        {
            string window = Native.ForegroundTitle();
            Rectangle vs = SystemInformation.VirtualScreen;
            Point cursor = System.Windows.Forms.Cursor.Position;
            using (Bitmap shot = Grab(vs))
            {
                List<Rectangle> rects;
                string note;
                using (OverlayForm f = new OverlayForm(shot, vs))
                {
                    f.ShowDialog();
                    if (!f.Saved) return null;
                    rects = new List<Rectangle>(f.Rects);
                    note = f.Note;
                }
                return Save(dir, shot, vs, cursor, rects, note, window);
            }
        }

        // Non-interactive check: grabs the screen, boxes a fixed area, saves.
        public static string SelfTest(string dir)
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            Point cursor = System.Windows.Forms.Cursor.Position;
            using (Bitmap shot = Grab(vs))
            {
                List<Rectangle> rects = new List<Rectangle>();
                rects.Add(new Rectangle(100, 100, 300, 120));
                return Save(dir, shot, vs, cursor, rects, "selftest - ignore", Native.ForegroundTitle());
            }
        }

        static Bitmap Grab(Rectangle vs)
        {
            Bitmap shot = new Bitmap(vs.Width, vs.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(vs.Location, Point.Empty, vs.Size);
            return shot;
        }

        static string Save(string dir, Bitmap shot, Rectangle vs, Point cursor, List<Rectangle> rects, string note, string window)
        {
            Directory.CreateDirectory(dir);
            string id = NextId(dir).ToString("000");

            using (Graphics g = Graphics.FromImage(shot))
            using (Pen pen = new Pen(OverlayForm.Red, 4))
            {
                for (int i = 0; i < rects.Count; i++)
                {
                    g.DrawRectangle(pen, rects[i]);
                    OverlayForm.DrawNum(g, i + 1, rects[i]);
                }
            }

            Point anchor = cursor;
            if (rects.Count > 0)
                anchor = new Point(rects[0].X + rects[0].Width / 2 + vs.X, rects[0].Y + rects[0].Height / 2 + vs.Y);
            Rectangle mon = Screen.FromPoint(anchor).Bounds;
            mon.Offset(-vs.X, -vs.Y);
            Rectangle all = new Rectangle(0, 0, shot.Width, shot.Height);
            mon.Intersect(all);

            string full = Path.Combine(dir, id + "-screen.png");
            SavePng(shot, mon, full, 1600);

            string image = full;
            if (rects.Count > 0)
            {
                Rectangle crop = rects[0];
                foreach (Rectangle r in rects) crop = Rectangle.Union(crop, r);
                crop.Inflate(300, 300);
                crop.Intersect(all);
                image = Path.Combine(dir, id + ".png");
                SavePng(shot, crop, image, 2000);
            }

            StringBuilder j = new StringBuilder();
            j.Append("{\n");
            j.Append("  \"id\": \"").Append(id).Append("\",\n");
            j.Append("  \"created\": \"").Append(DateTime.Now.ToString("yyyy-MM-dd'T'HH:mm:ssK")).Append("\",\n");
            j.Append("  \"note\": \"").Append(Esc(note)).Append("\",\n");
            j.Append("  \"window\": \"").Append(Esc(window)).Append("\",\n");
            j.Append("  \"image\": \"").Append(Esc(image)).Append("\",\n");
            j.Append("  \"screen\": \"").Append(Esc(full)).Append("\",\n");
            j.Append("  \"boxes\": [");
            for (int i = 0; i < rects.Count; i++)
            {
                Rectangle r = rects[i];
                if (i > 0) j.Append(", ");
                j.Append("[").Append(r.X + vs.X).Append(", ").Append(r.Y + vs.Y).Append(", ")
                 .Append(r.Width).Append(", ").Append(r.Height).Append("]");
            }
            j.Append("]\n}\n");

            UTF8Encoding utf8 = new UTF8Encoding(false);
            string json = Path.Combine(dir, id + ".json");
            string tmp = json + ".tmp";
            File.WriteAllText(tmp, j.ToString(), utf8);
            File.Move(tmp, json);

            string todo = Path.Combine(dir, "todo.md");
            if (!File.Exists(todo)) File.WriteAllText(todo, "# Bug marks\n\n", utf8);
            string line = "- [ ] #" + id + " " + (note.Length > 0 ? note.Replace("\r", " ").Replace("\n", " ") : "(no note)")
                + "  _(" + window + ")_  [image](" + Path.GetFileName(image) + ")\n";
            File.AppendAllText(todo, line, utf8);
            return json;
        }

        static int NextId(string dir)
        {
            int max = 0;
            foreach (string f in Directory.GetFiles(dir, "*.json"))
            {
                int n;
                if (int.TryParse(Path.GetFileNameWithoutExtension(f), out n) && n > max) max = n;
            }
            return max + 1;
        }

        static void SavePng(Bitmap src, Rectangle area, string path, int maxW)
        {
            int w = area.Width, h = area.Height;
            if (w > maxW) { h = (int)Math.Round(h * (double)maxW / w); w = maxW; }
            using (Bitmap b = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(src, new Rectangle(0, 0, w, h), area, GraphicsUnit.Pixel);
                }
                b.Save(path, ImageFormat.Png);
            }
        }

        static string Esc(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default:
                        if (c < 0x20) b.Append("\\u").Append(((int)c).ToString("x4"));
                        else b.Append(c);
                        break;
                }
            }
            return b.ToString();
        }
    }

    public class HotkeyWindow : NativeWindow, IDisposable
    {
        public event EventHandler Pressed;
        public HotkeyWindow() { CreateHandle(new CreateParams()); }
        public bool Register(uint mods, uint vk) { return Native.RegisterHotKey(Handle, 1, mods | 0x4000, vk); }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && Pressed != null) Pressed(this, EventArgs.Empty);
            base.WndProc(ref m);
        }
        public void Dispose() { Native.UnregisterHotKey(Handle, 1); DestroyHandle(); }
    }

    public static class Listener
    {
        static bool busy;

        public static int Run(string dir, uint mods, uint vk, string hotkeyName, string log)
        {
            HotkeyWindow hk = new HotkeyWindow();
            if (!hk.Register(mods, vk))
            {
                Log(log, "ERROR hotkey " + hotkeyName + " is already taken by another program");
                return 2;
            }
            hk.Pressed += delegate
            {
                if (busy) return;
                busy = true;
                try
                {
                    string p = Capture(dir);
                    Log(log, p == null ? "cancelled" : "saved " + p);
                }
                catch (Exception ex) { Log(log, "ERROR " + ex); }
                finally { busy = false; }
            };
            Log(log, "listening hotkey=" + hotkeyName + " dir=" + dir);
            Application.Run();
            hk.Dispose();
            return 0;
        }

        static string Capture(string dir) { return Marker.Capture(dir); }

        static void Log(string log, string msg)
        {
            try { File.AppendAllText(log, DateTime.Now.ToString("s") + " " + msg + "\n"); } catch (Exception) { }
        }
    }
}
