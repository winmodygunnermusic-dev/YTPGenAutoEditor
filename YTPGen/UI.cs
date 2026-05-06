using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace YTPGen
{
    public sealed class YtpGenSettings
    {
        public List<string> MediaFolders = new List<string>();
        public bool IncludeSubfolders = true;
        public int ChaosLevel = 7;
        public double MaxClipLengthSeconds = 5.0;
        public double TimelineLengthSeconds = 120.0;
        public int EffectIntensity = 7;
        public bool EnableStutter = true;
        public bool EnableReverse = true;
        public bool EnableSpeed = true;
        public bool EnableAudioSplicing = true;
        public bool EnableEarRapeSafe = true;
        public bool EnableVideoFx = true;
        public bool EnablePanZoom = true;
        public bool EnableFrameGlitch = true;
        public bool EnableImages = true;
        public bool EnableMusic = true;
        public int RandomSeed = Environment.TickCount;
    }

    public sealed class YtpGenForm : Form
    {
        private readonly ListBox _folderList = new ListBox();
        private readonly NumericUpDown _chaos = new NumericUpDown();
        private readonly NumericUpDown _maxClip = new NumericUpDown();
        private readonly NumericUpDown _duration = new NumericUpDown();
        private readonly NumericUpDown _intensity = new NumericUpDown();
        private readonly CheckBox _subfolders = new CheckBox();
        private readonly CheckBox _stutter = new CheckBox();
        private readonly CheckBox _reverse = new CheckBox();
        private readonly CheckBox _speed = new CheckBox();
        private readonly CheckBox _audio = new CheckBox();
        private readonly CheckBox _ear = new CheckBox();
        private readonly CheckBox _fx = new CheckBox();
        private readonly CheckBox _pan = new CheckBox();
        private readonly CheckBox _glitch = new CheckBox();
        private readonly CheckBox _images = new CheckBox();
        private readonly CheckBox _music = new CheckBox();

        public YtpGenSettings Settings { get; private set; }

        public YtpGenForm()
        {
            Text = "YTPGen Auto Editor";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(560, 520);

            Label foldersLabel = new Label { Text = "Media folders", Left = 12, Top = 12, Width = 180 };
            _folderList.Left = 12;
            _folderList.Top = 34;
            _folderList.Width = 416;
            _folderList.Height = 112;

            Button add = new Button { Text = "Add", Left = 438, Top = 34, Width = 100 };
            Button remove = new Button { Text = "Remove", Left = 438, Top = 68, Width = 100 };
            add.Click += AddFolder;
            remove.Click += RemoveFolder;

            _subfolders.Text = "Include subfolders";
            _subfolders.Left = 12;
            _subfolders.Top = 154;
            _subfolders.Width = 180;
            _subfolders.Checked = true;

            AddNumber("Chaos level", _chaos, 12, 190, 1, 10, 7, 0);
            AddNumber("Effect intensity", _intensity, 200, 190, 1, 10, 7, 0);
            AddNumber("Max clip seconds", _maxClip, 388, 190, 1, 30, 5, 1);
            AddNumber("Timeline seconds", _duration, 12, 246, 10, 3600, 120, 0);

            GroupBox effects = new GroupBox { Text = "Effect toggles", Left = 12, Top = 304, Width = 526, Height = 152 };
            ConfigureCheck(_stutter, "Stutter loop", 14, 24, true);
            ConfigureCheck(_reverse, "Reverse / SOS / JOJ", 180, 24, true);
            ConfigureCheck(_speed, "Speed manipulation", 346, 24, true);
            ConfigureCheck(_audio, "Sentence mixing", 14, 56, true);
            ConfigureCheck(_ear, "Safe volume spikes", 180, 56, true);
            ConfigureCheck(_fx, "Video FX", 346, 56, true);
            ConfigureCheck(_pan, "Pan / zoom", 14, 88, true);
            ConfigureCheck(_glitch, "Frame glitch", 180, 88, true);
            ConfigureCheck(_images, "Images", 346, 88, true);
            ConfigureCheck(_music, "Background music", 14, 120, true);
            effects.Controls.AddRange(new Control[] { _stutter, _reverse, _speed, _audio, _ear, _fx, _pan, _glitch, _images, _music });

            Button generate = new Button { Text = "Generate", Left = 338, Top = 474, Width = 96, DialogResult = DialogResult.OK };
            Button cancel = new Button { Text = "Cancel", Left = 442, Top = 474, Width = 96, DialogResult = DialogResult.Cancel };
            generate.Click += BuildSettings;

            Controls.AddRange(new Control[] {
                foldersLabel, _folderList, add, remove, _subfolders, effects, generate, cancel
            });
            AcceptButton = generate;
            CancelButton = cancel;
        }

        private void AddNumber(string text, NumericUpDown control, int left, int top, decimal min, decimal max, decimal value, int decimals)
        {
            Label label = new Label { Text = text, Left = left, Top = top, Width = 150 };
            control.Left = left;
            control.Top = top + 22;
            control.Width = 150;
            control.Minimum = min;
            control.Maximum = max;
            control.Value = value;
            control.DecimalPlaces = decimals;
            Controls.Add(label);
            Controls.Add(control);
        }

        private static void ConfigureCheck(CheckBox check, string text, int left, int top, bool isChecked)
        {
            check.Text = text;
            check.Left = left;
            check.Top = top;
            check.Width = 160;
            check.Checked = isChecked;
        }

        private void AddFolder(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Choose a folder containing videos, audio, or images";
                if (dialog.ShowDialog(this) == DialogResult.OK && !_folderList.Items.Contains(dialog.SelectedPath))
                    _folderList.Items.Add(dialog.SelectedPath);
            }
        }

        private void RemoveFolder(object sender, EventArgs e)
        {
            int index = _folderList.SelectedIndex;
            if (index >= 0)
                _folderList.Items.RemoveAt(index);
        }

        private void BuildSettings(object sender, EventArgs e)
        {
            Settings = new YtpGenSettings();
            for (int i = 0; i < _folderList.Items.Count; i++)
                Settings.MediaFolders.Add(Convert.ToString(_folderList.Items[i]));

            Settings.IncludeSubfolders = _subfolders.Checked;
            Settings.ChaosLevel = Convert.ToInt32(_chaos.Value);
            Settings.EffectIntensity = Convert.ToInt32(_intensity.Value);
            Settings.MaxClipLengthSeconds = Convert.ToDouble(_maxClip.Value);
            Settings.TimelineLengthSeconds = Convert.ToDouble(_duration.Value);
            Settings.EnableStutter = _stutter.Checked;
            Settings.EnableReverse = _reverse.Checked;
            Settings.EnableSpeed = _speed.Checked;
            Settings.EnableAudioSplicing = _audio.Checked;
            Settings.EnableEarRapeSafe = _ear.Checked;
            Settings.EnableVideoFx = _fx.Checked;
            Settings.EnablePanZoom = _pan.Checked;
            Settings.EnableFrameGlitch = _glitch.Checked;
            Settings.EnableImages = _images.Checked;
            Settings.EnableMusic = _music.Checked;
            DialogResult = DialogResult.OK;
        }
    }
}
