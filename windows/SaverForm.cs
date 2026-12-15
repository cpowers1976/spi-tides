using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SPITidesSaver
{
    // One borderless window per monitor showing the live app. In saver mode any key,
    // click or real mouse movement closes it. In window mode (interactive) it is a
    // normal resizable window for changing the app's gear Settings.
    class SaverForm : Form
    {
        static readonly Color Navy = Color.FromArgb(15, 20, 31);
        static Task<CoreWebView2Environment> env;

        readonly bool interactive;
        readonly string url;
        WebView2 web;
        Label msg;
        Point startCursor, prevCursor;
        uint startInput;
        DateTime armAt;
        Timer watch, retry, refresh;

        public SaverForm(Rectangle bounds, string url, bool interactive)
        {
            this.url = url;
            this.interactive = interactive;
            Text = "SPI Tides";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor = Navy;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            KeyPreview = true;
            if (interactive)
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                TopMost = true;
            }

            msg = new Label
            {
                Dock = DockStyle.Fill, ForeColor = Color.FromArgb(150, 170, 200), BackColor = Navy,
                TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 20f), Visible = false
            };
            Controls.Add(msg);

            if (url != null)
            {
                web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Navy };
                Controls.Add(web);
                web.BringToFront();
            }

            if (!interactive)
            {
                // Exit on input. Polling the cursor and Windows' last-input time catches keys and
                // clicks even while the web page has focus, and ignores tiny mouse jiggles.
                watch = new Timer { Interval = 150 };
                watch.Tick += (s, e) => CheckInput();
                MouseDown += (s, e) => Close();
                KeyDown += (s, e) => Close();
                msg.MouseDown += (s, e) => Close();
            }
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!interactive)
            {
                Cursor.Hide();
                startCursor = prevCursor = Cursor.Position;
                startInput = LastInput();
                armAt = DateTime.Now.AddSeconds(1.5);
                watch.Start();
            }
            if (web == null) return;
            try
            {
                if (env == null)
                    env = CoreWebView2Environment.CreateAsync(null, Path.Combine(Program.DataDir, "WebView2"));
                await web.EnsureCoreWebView2Async(await env);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                ShowMessage("SPI Tides needs the Microsoft Edge WebView2 Runtime.\nIt comes with Windows 11; on Windows 10 get it from\ngo.microsoft.com/fwlink/p/?LinkId=2124703");
                return;
            }
            catch (Exception ex)
            {
                ShowMessage("SPI Tides could not start the web view.\n" + ex.Message);
                return;
            }

            CoreWebView2 cw = web.CoreWebView2;
            cw.Settings.AreDevToolsEnabled = false;
            cw.Settings.IsStatusBarEnabled = false;
            cw.Settings.IsZoomControlEnabled = interactive;
            cw.Settings.AreDefaultContextMenusEnabled = interactive;
            cw.Settings.IsPasswordAutosaveEnabled = false;
            cw.Settings.IsGeneralAutofillEnabled = false;
            cw.NewWindowRequested += (s, a) =>
            {
                a.Handled = true;
                if (interactive) try { Process.Start(a.Uri); } catch { }
            };
            cw.NavigationCompleted += (s, a) =>
            {
                if (a.IsSuccess || a.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
                // Offline: say so and try again in a minute.
                cw.NavigateToString("<html><body style='margin:0;background:#0f141f;color:#96aac8;font:28px Segoe UI;" +
                    "display:flex;align-items:center;justify-content:center;height:100vh;cursor:none'>" +
                    "SPI Tides &middot; waiting for the internet&hellip;</body></html>");
                if (retry == null)
                {
                    retry = new Timer { Interval = 60000 };
                    retry.Tick += (o, x) => { retry.Stop(); retry = null; cw.Navigate(url); };
                    retry.Start();
                }
            };
            if (!interactive)
            {
                // Hide the cursor, and skip the app's first-run "Tap here to switch location" tip.
                await cw.AddScriptToExecuteOnDocumentCreatedAsync(
                    "try{const k='spi-tides',s=JSON.parse(localStorage.getItem(k)||'{}');" +
                    "if(!s.hintSeen){s.hintSeen=true;localStorage.setItem(k,JSON.stringify(s))}}catch(e){}" +
                    "addEventListener('DOMContentLoaded',()=>{const s=document.createElement('style');" +
                    "s.textContent='*{cursor:none!important}';document.head.appendChild(s)});");
                // Pick up new versions of the app now and then.
                refresh = new Timer { Interval = 6 * 60 * 60 * 1000 };
                refresh.Tick += (s, a) => cw.Navigate(url);
                refresh.Start();
            }
            cw.Navigate(url);
            if (!interactive) web.Focus();
        }

        void ShowMessage(string text)
        {
            if (web != null) web.Visible = false;
            msg.Text = text;
            msg.Visible = true;
        }

        void CheckInput()
        {
            if (DateTime.Now < armAt)
            {
                startCursor = prevCursor = Cursor.Position;
                startInput = LastInput();
                return;
            }
            Point p = Cursor.Position;
            if (Math.Abs(p.X - startCursor.X) + Math.Abs(p.Y - startCursor.Y) > 12) { Close(); return; }
            uint li = LastInput();
            if (li != startInput)
            {
                // Input happened while the mouse stayed put: a key, click or wheel.
                if (p == prevCursor) { Close(); return; }
                startInput = li;   // just a small mouse jiggle; ignore it
            }
            prevCursor = p;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            watch?.Stop(); retry?.Stop(); refresh?.Stop();
            if (!interactive) Application.Exit();   // any screen closing ends the saver everywhere
            base.OnFormClosed(e);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        static uint LastInput()
        {
            var li = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
            return GetLastInputInfo(ref li) ? li.dwTime : 0;
        }
    }
}
