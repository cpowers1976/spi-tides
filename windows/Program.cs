// SPI Tides Windows screen saver.
// A .scr file is an ordinary .exe that Windows starts with one of these arguments:
//   /s            run full screen
//   /c[:hwnd]     show the settings dialog (also when started with no arguments)
//   /p <hwnd>     draw a small preview inside the Screen Saver Settings window
// We add /w which opens the app in a normal window (used by the settings dialog
// so the app's own gear Settings can be changed; they are shared with the saver).
using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SPITidesSaver
{
    static class Program
    {
        public static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SPITidesSaver");

        static string libDir;

        [STAThread]
        static void Main(string[] args)
        {
            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string mode = "c";
            IntPtr hwnd = IntPtr.Zero;
            if (args.Length > 0)
            {
                string a = args[0].Trim().ToLowerInvariant().TrimStart('/', '-');
                if (a.Length > 0) mode = a.Substring(0, 1);
                string rest = null;
                if (a.Length > 2 && a[1] == ':') rest = a.Substring(2);
                else if (args.Length > 1) rest = args[1];
                if (rest != null && long.TryParse(rest.Trim(), out long h)) hwnd = new IntPtr(h);
            }

            try
            {
                switch (mode)
                {
                    case "s": RunSaver(); break;
                    case "p": if (hwnd != IntPtr.Zero) Application.Run(new PreviewForm(hwnd)); break;
                    case "w": RunWindow(); break;
                    default: Application.Run(new ConfigForm()); break;
                }
            }
            catch (Exception ex)
            {
                if (mode != "p")
                    MessageBox.Show("SPI Tides screen saver hit a problem:\n\n" + ex.Message, "SPI Tides",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Kept out of Main so the WebView2 assemblies load only after AssemblyResolve is hooked.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void RunSaver()
        {
            PrepareWebView2();
            var cfg = Config.Load();
            var ctx = new ApplicationContext();
            Screen[] screens = Screen.AllScreens;
            int open = 0;
            foreach (Screen s in screens)
            {
                bool show = s.Primary || cfg.AllScreens;
                var f = new SaverForm(s.Bounds, show ? cfg.Url : null, interactive: false);
                open++;
                f.FormClosed += (o, e) => { if (--open == 0) ctx.ExitThread(); };
                f.Show();
            }
            Application.Run(ctx);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void RunWindow()
        {
            PrepareWebView2();
            Application.Run(new SaverForm(Screen.PrimaryScreen.WorkingArea, Config.Load().Url, interactive: true));
        }

        // Unpacks the embedded WebView2 DLLs (once per version) so the .scr can be a single file.
        public static void PrepareWebView2()
        {
            if (libDir != null) return;
            string ver = typeof(Program).Assembly.GetName().Version.ToString();
            string dir = Path.Combine(DataDir, "lib", ver);
            Directory.CreateDirectory(dir);
            string arch;
            switch (RuntimeInformation.ProcessArchitecture)
            {
                case Architecture.Arm64: arch = "arm64"; break;
                case Architecture.X86: arch = "x86"; break;
                default: arch = "x64"; break;
            }
            Extract("lib.Microsoft.Web.WebView2.Core.dll", Path.Combine(dir, "Microsoft.Web.WebView2.Core.dll"));
            Extract("lib.Microsoft.Web.WebView2.WinForms.dll", Path.Combine(dir, "Microsoft.Web.WebView2.WinForms.dll"));
            string nat = Path.Combine(dir, arch);
            Directory.CreateDirectory(nat);
            Extract("native." + arch + ".WebView2Loader.dll", Path.Combine(nat, "WebView2Loader.dll"));
            libDir = dir;
            SetLoaderFolder(nat);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void SetLoaderFolder(string folder)
        {
            Microsoft.Web.WebView2.Core.CoreWebView2Environment.SetLoaderDllFolderPath(folder);
        }

        static void Extract(string resource, string path)
        {
            using (Stream s = typeof(Program).Assembly.GetManifestResourceStream(resource))
            {
                if (s == null) throw new FileNotFoundException("Missing embedded " + resource);
                if (File.Exists(path) && new FileInfo(path).Length == s.Length) return;
                string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                using (var f = File.Create(tmp)) s.CopyTo(f);
                try { if (File.Exists(path)) File.Delete(path); File.Move(tmp, path); }
                catch (IOException) { try { File.Delete(tmp); } catch { } } // another saver process got there first
            }
        }

        static Assembly Resolve(object sender, ResolveEventArgs e)
        {
            string name = new AssemblyName(e.Name).Name;
            if (!name.StartsWith("Microsoft.Web.WebView2", StringComparison.OrdinalIgnoreCase)) return null;
            PrepareWebView2();
            string p = Path.Combine(libDir, name + ".dll");
            return File.Exists(p) ? Assembly.LoadFrom(p) : null;
        }
    }
}
