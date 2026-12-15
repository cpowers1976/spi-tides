using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace SPITidesSaver
{
    // The "Settings..." dialog from Windows' Screen Saver Settings.
    class ConfigForm : Form
    {
        readonly Config cfg = Config.Load();
        readonly RadioButton spi, spirit;
        readonly CheckBox all;

        public ConfigForm()
        {
            Text = "SPI Tides screen saver";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            Font = new Font("Segoe UI", 9.75f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(16);

            var stack = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false, Dock = DockStyle.Fill
            };
            Controls.Add(stack);

            stack.Controls.Add(new Label { Text = "Show the forecast for", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(0, 0, 0, 4) });
            spi = new RadioButton { Text = "South Padre Island, TX", AutoSize = true, Checked = cfg.Location == "spi" };
            spirit = new RadioButton { Text = "Big Spirit Lake, IA", AutoSize = true, Checked = cfg.Location == "spirit" };
            var locs = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Margin = new Padding(8, 0, 0, 10) };
            locs.Controls.Add(spi);
            locs.Controls.Add(spirit);
            stack.Controls.Add(locs);

            all = new CheckBox { Text = "Show it on every monitor (otherwise extra monitors go dark)", AutoSize = true, Checked = cfg.AllScreens, Margin = new Padding(0, 0, 0, 14) };
            stack.Controls.Add(all);

            stack.Controls.Add(new Label
            {
                AutoSize = true, MaximumSize = new Size(420, 0), Margin = new Padding(0, 0, 0, 6),
                Text = "Animations, light mode, text size and the rest come from the app's own gear Settings. " +
                       "Open the app here to change them; the screen saver uses the same settings."
            });
            var open = new Button { Text = "Open the app...", AutoSize = true, Margin = new Padding(0, 0, 0, 18) };
            open.Click += (s, e) =>
            {
                Save();
                // UseShellExecute = false matters: the shell's "open" for a .scr file is "%1" /S,
                // which would ignore /w and start the full screen saver instead.
                try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "/w") { UseShellExecute = false }); } catch (Exception ex) { MessageBox.Show(ex.Message); }
            };
            stack.Controls.Add(open);

            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(0) };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
            ok.Click += (s, e) => Save();
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            stack.Controls.Add(buttons);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        void Save()
        {
            cfg.Location = spirit.Checked ? "spirit" : "spi";
            cfg.AllScreens = all.Checked;
            try { cfg.Save(); } catch (Exception ex) { MessageBox.Show("Could not save settings: " + ex.Message); }
        }
    }
}
