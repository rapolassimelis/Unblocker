using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Diagnostics;
using System.ServiceProcess;
using System.Windows.Forms;

[assembly: System.Runtime.InteropServices.ComVisible(false)]

namespace Unblocker
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    class MainForm : Form
    {
        // ── embedded bat scripts ─────────────────────────────────────────────
        const string BAT_KILL =
            "@echo off\r\n" +
            "net session >nul 2>&1\r\n" +
            "if %errorLevel% neq 0 (\r\n" +
            "    powershell -Command \"Start-Process '%~f0' -Verb RunAs\"\r\n" +
            "    exit /b\r\n" +
            ")\r\n" +
            "sc config WpcMonSvc start= disabled\r\n" +
            "net stop WpcMonSvc\r\n" +
            "taskkill /f /im WpcMon.exe\r\n" +
            "exit\r\n";

        const string BAT_RESTORE =
            "@echo off\r\n" +
            "net session >nul 2>&1\r\n" +
            "if %errorLevel% neq 0 (\r\n" +
            "    powershell -Command \"Start-Process '%~f0' -Verb RunAs\"\r\n" +
            "    exit /b\r\n" +
            ")\r\n" +
            "sc config WpcMonSvc start= auto\r\n" +
            "net start WpcMonSvc\r\n" +
            "exit\r\n";

        // ── skull dot grid ───────────────────────────────────────────────────
        static readonly string[] SKULL = {
            "  XXXXXXXXXXXXXXXXXXXXX  ",
            " X                     X ",
            "X   XX           XX     X",
            "X  XXX           XXX    X",
            "X   XX           XX     X",
            "X                       X",
            "X   XXXXXXXXXXXXXXX     X",
            "X  X               X    X",
            "X X                 X   X",
            "X  X               X    X",
            "X   XXXXXXXXXXXXXXX     X",
            "X                       X",
            " X   XXX       XXX     X ",
            "  X   XX       XX     X  ",
            "   XXXXXXXXXXXXXXXXXX    ",
            "    X               X    ",
            "     XXXXXXXXXXXXXXX     ",
        };

        // colours
        static readonly Color BG_KILL    = Color.FromArgb(10,  26, 10);   // dark green  (killed)
        static readonly Color BG_RESTORE = Color.FromArgb(26,  10, 10);   // dark red    (active)
        static readonly Color DOT_KILL   = Color.FromArgb(0,  255, 65);   // matrix green
        static readonly Color DOT_RESTORE= Color.FromArgb(255, 60, 60);   // red
        static readonly Color BTN_NORM_K = Color.FromArgb(0,   51,  0);
        static readonly Color BTN_HOV_K  = Color.FromArgb(0,   85,  0);
        static readonly Color BTN_NORM_R = Color.FromArgb(51,   0,  0);
        static readonly Color BTN_HOV_R  = Color.FromArgb(85,   0,  0);

        // state: true = service is killed, false = service is running
        bool _killed = false;

        Button      _btn;
        Label       _lbl;
        Label       _status;
        SkullPanel  _skull;

        public MainForm()
        {
            Text            = "Kill Switch";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            StartPosition   = FormStartPosition.CenterScreen;
            ClientSize      = new Size(420, 440);

            this.Icon = BuildSkullIcon(DOT_KILL);

            // detect current state on startup
            _killed = IsServiceDisabled();

            // skull canvas
            _skull = new SkullPanel(SKULL, DOT_KILL, BG_KILL)
            {
                Location = new Point(20, 20),
                Size     = new Size(380, 260),
            };
            Controls.Add(_skull);

            // title label
            _lbl = new Label
            {
                Text      = "K I L L   S W I T C H",
                Font      = new Font("Courier New", 13, FontStyle.Bold),
                AutoSize  = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Location  = new Point(0, 288),
                Size      = new Size(420, 28),
            };
            Controls.Add(_lbl);

            // status label
            _status = new Label
            {
                Font      = new Font("Courier New", 9, FontStyle.Regular),
                AutoSize  = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Location  = new Point(0, 318),
                Size      = new Size(420, 20),
            };
            Controls.Add(_status);

            // toggle button
            _btn = new Button
            {
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Courier New", 16, FontStyle.Bold),
                Size      = new Size(200, 56),
                Cursor    = Cursors.Hand,
            };
            _btn.FlatAppearance.BorderSize = 1;
            _btn.Location = new Point((ClientSize.Width - _btn.Width) / 2, 356);
            _btn.Click      += OnToggle;
            Controls.Add(_btn);

            ApplyState(false);
        }

        // ── check if service is currently disabled ───────────────────────────
        static bool IsServiceDisabled()
        {
            try
            {
                using (var sc = new ServiceController("WpcMonSvc"))
                {
                    // StartType isn't exposed on .NET 4 ServiceController directly,
                    // so query via sc.exe
                    var psi = new ProcessStartInfo("sc.exe", "qc WpcMonSvc")
                    {
                        UseShellExecute        = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow         = true,
                    };
                    using (var p = Process.Start(psi))
                    {
                        string output = p.StandardOutput.ReadToEnd();
                        p.WaitForExit();
                        return output.IndexOf("DISABLED", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }
            catch { return false; }
        }

        // ── apply visual state ───────────────────────────────────────────────
        void ApplyState(bool animate)
        {
            Color bg      = _killed ? BG_KILL    : BG_RESTORE;
            Color dot     = _killed ? DOT_KILL   : DOT_RESTORE;
            Color btnNorm = _killed ? BTN_NORM_K : BTN_NORM_R;
            Color btnHov  = _killed ? BTN_HOV_K  : BTN_HOV_R;
            Color fg      = dot;

            BackColor         = bg;
            _skull.SetColors(dot, bg);
            _lbl.BackColor    = bg;
            _lbl.ForeColor    = fg;
            _status.BackColor = bg;
            _status.ForeColor = Color.FromArgb(fg.R / 2, fg.G / 2, fg.B / 2);
            _status.Text      = _killed ? "[ parental controls: OFF ]"
                                        : "[ parental controls: ON  ]";

            _btn.Text      = _killed ? "Restore" : "Kill";
            _btn.ForeColor = fg;
            _btn.BackColor = btnNorm;
            _btn.FlatAppearance.BorderColor = fg;
            _btn.Tag = btnNorm;   // store for leave handler

            _btn.MouseEnter -= BtnEnter; _btn.MouseEnter += BtnEnter;
            _btn.MouseLeave -= BtnLeave; _btn.MouseLeave += BtnLeave;

            // store hover colour in a field so handlers can read it
            _hoverColor  = btnHov;
            _normalColor = btnNorm;
        }

        Color _hoverColor;
        Color _normalColor;

        void BtnEnter(object s, EventArgs e) { _btn.BackColor = _hoverColor;  }
        void BtnLeave(object s, EventArgs e) { _btn.BackColor = _normalColor; }

        // ── toggle ───────────────────────────────────────────────────────────
        void OnToggle(object sender, EventArgs e)
        {
            string bat  = _killed ? BAT_RESTORE : BAT_KILL;
            string path = Path.Combine(Path.GetTempPath(), "killswitch_run.bat");
            File.WriteAllText(path, bat);
            try
            {
                var p = Process.Start(new ProcessStartInfo
                {
                    FileName        = "powershell.exe",
                    Arguments       = "-WindowStyle Hidden -Command \"Start-Process '" + path + "' -Verb RunAs -Wait\"",
                    UseShellExecute = false,
                    CreateNoWindow  = true,
                });
                p.WaitForExit();
                _killed = !_killed;
                ApplyState(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Kill Switch",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── build icon ───────────────────────────────────────────────────────
        static Icon BuildSkullIcon(Color dot)
        {
            int[] sizes = { 16, 32, 48, 256 };
            byte[][] pngs = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
            {
                int sz = sizes[i];
                using (var bmp = new Bitmap(sz, sz, PixelFormat.Format32bppArgb))
                using (var g   = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    int rows = SKULL.Length, cols = 0;
                    foreach (var row in SKULL) if (row.Length > cols) cols = row.Length;
                    float cw = (float)sz / cols, ch = (float)sz / rows;
                    float r  = Math.Min(cw, ch) * 0.38f;
                    using (var brush = new SolidBrush(dot))
                        for (int row = 0; row < rows; row++)
                        {
                            string line = SKULL[row];
                            for (int col = 0; col < line.Length; col++)
                                if (line[col] == 'X')
                                {
                                    float cx = col * cw + cw / 2f;
                                    float cy = row * ch + ch / 2f;
                                    g.FillEllipse(brush, cx-r, cy-r, r*2, r*2);
                                }
                        }
                    using (var ms = new MemoryStream())
                    {
                        bmp.Save(ms, ImageFormat.Png);
                        pngs[i] = ms.ToArray();
                    }
                }
            }

            using (var ms = new MemoryStream())
            using (var bw = new System.IO.BinaryWriter(ms))
            {
                bw.Write((short)0); bw.Write((short)1); bw.Write((short)sizes.Length);
                int offset = 6 + sizes.Length * 16;
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte dim = sizes[i] == 256 ? (byte)0 : (byte)sizes[i];
                    bw.Write(dim); bw.Write(dim);
                    bw.Write((byte)0); bw.Write((byte)0);
                    bw.Write((short)1); bw.Write((short)32);
                    bw.Write(pngs[i].Length); bw.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (var png in pngs) bw.Write(png);
                ms.Position = 0;
                return new Icon(ms);
            }
        }
    }

    // ── skull panel ──────────────────────────────────────────────────────────
    class SkullPanel : Panel
    {
        readonly string[] _grid;
        Color _dot, _bg;

        public SkullPanel(string[] grid, Color dot, Color bg)
        {
            _grid = grid; _dot = dot; _bg = bg;
            BackColor      = bg;
            DoubleBuffered = true;
        }

        public void SetColors(Color dot, Color bg)
        {
            _dot = dot; _bg = bg;
            BackColor = bg;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int rows = _grid.Length, cols = 0;
            foreach (var row in _grid) if (row.Length > cols) cols = row.Length;
            float cw = (float)Width / cols, ch = (float)Height / rows;
            float r  = Math.Min(cw, ch) * 0.35f;
            using (var brush = new SolidBrush(_dot))
                for (int row = 0; row < rows; row++)
                {
                    string line = _grid[row];
                    for (int col = 0; col < line.Length; col++)
                        if (line[col] == 'X')
                        {
                            float cx = col * cw + cw / 2f;
                            float cy = row * ch + ch / 2f;
                            g.FillEllipse(brush, cx-r, cy-r, r*2, r*2);
                        }
                }
        }
    }
}
