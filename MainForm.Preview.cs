#pragma warning disable CS8602
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace PLFileBrowser
{
    public partial class MainForm
    {
        private void TogglePreviewPane(bool enabled)
        {
            _split.SuspendLayout();
            if (enabled)
            {
                _split.RowStyles[0].Height = 50f;
                _split.RowStyles[1].Height = 50f;
                _leftPreview.Container.Visible = true;
                _rightPreview.Container.Visible = true;
            }
            else
            {
                ClearPreviewContent();
                _leftPreview.Container.Visible = false;
                _rightPreview.Container.Visible = false;
                _split.RowStyles[0].Height = 100f;
                _split.RowStyles[1].Height = 0f;
            }
            _split.ResumeLayout(true);

            if (enabled)
            {
                _leftPreview.EnsureControls();
                _rightPreview.EnsureControls();
                UpdateAllPreviews();
            }
        }

        private void ClearPreviewContent()
        {
            _leftPreview.Clear();
            _rightPreview.Clear();
        }

        private void UpdateAllPreviews()
        {
            if (!_previewCheck.Checked) return;
            Action? restore = () => _activePanel?.List.Focus();
            _leftPreview.Update(_leftPanel.GetSelectedEntry(), _isEnglish, restore);
            _rightPreview.Update(_rightPanel.GetSelectedEntry(), _isEnglish, restore);
        }

        private bool SeekActivePreview(double seconds)
        {
            if (!_previewCheck.Checked) return false;
            var targetPreview = _activePanel == _rightPanel ? _rightPreview : _leftPreview;
            return targetPreview.SeekIfVideo(seconds);
        }

        private void ToggleActivePreviewFullscreen()
        {
            if (!_previewCheck.Checked) return;

            var targetPanel = _activePanel == _rightPanel
                ? (_rightPreview.HasMedia ? _rightPanel : _leftPanel)
                : (_leftPreview.HasMedia ? _leftPanel : _rightPanel);
            var targetPreview = targetPanel == _rightPanel ? _rightPreview : _leftPreview;

            if (!targetPreview.HasMedia) return;

            targetPreview.ToggleFullscreen(step =>
            {
                var list = targetPanel.List;
                if (list.Items.Count == 0) return null;

                int currentIdx = list.FocusedItem?.Index ?? (list.SelectedIndices.Count > 0 ? list.SelectedIndices[0] : 0);
                int nextIdx = currentIdx + step;

                while (nextIdx >= 0 && nextIdx < list.Items.Count)
                {
                    if (list.Items[nextIdx].Tag is FileEntry entry && !entry.IsParent && !entry.IsDirectory && PreviewBox.IsSupportedFile(entry.FullPath))
                    {
                        list.SelectedItems.Clear();
                        list.Items[nextIdx].Selected = true;
                        list.Items[nextIdx].Focused = true;
                        list.EnsureVisible(nextIdx);
                        targetPreview.Update(entry, _isEnglish, null);
                        return entry;
                    }
                    nextIdx += step;
                }
                return null;
            });
        }
        private sealed class PreviewBox
        {
            private enum PreviewKind { None, Image, Media, Text }

            private static readonly HashSet<string> ImgExt = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".ico", ".tiff" };
            private static readonly HashSet<string> MediaExt = new(StringComparer.OrdinalIgnoreCase) { ".mp4", ".webm", ".mkv", ".mov", ".avi", ".wmv", ".m4v", ".mp3", ".wav", ".ogg", ".flac", ".m4a", ".aac" };
            private static readonly HashSet<string> TextExt = new(StringComparer.OrdinalIgnoreCase)
            {
                ".nfo", ".diz", ".txt", ".log", ".md", ".markdown", ".json", ".xml", ".ini", ".cfg", ".conf",
                ".csv", ".tsv", ".yml", ".yaml", ".toml", ".cs", ".py", ".js", ".ts", ".html", ".htm", ".css",
                ".bat", ".cmd", ".ps1", ".sh", ".sql", ".srt", ".sub", ".reg", ".gitignore", ".env"
            };

            private static PreviewKind DetectKind(string path)
            {
                string ext = Path.GetExtension(path);
                if (ImgExt.Contains(ext)) return PreviewKind.Image;
                if (MediaExt.Contains(ext)) return PreviewKind.Media;
                if (TextExt.Contains(ext)) return PreviewKind.Text;
                if (!string.IsNullOrEmpty(ext)) return PreviewKind.None;

                try
                {
                    using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    if (fs.Length == 0) return PreviewKind.Text;
                    byte[] h = new byte[(int)Math.Min(512, fs.Length)];
                    int n = fs.Read(h, 0, h.Length);

                    if (n >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return PreviewKind.Image;
                    if (n >= 4 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47) return PreviewKind.Image;
                    if (n >= 4 && h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38) return PreviewKind.Image;
                    if (n >= 2 && h[0] == 0x42 && h[1] == 0x4D) return PreviewKind.Image;
                    if (n >= 8 && h[4] == 0x66 && h[5] == 0x74 && h[6] == 0x79 && h[7] == 0x70) return PreviewKind.Media;
                    if (n >= 4 && h[0] == 0x1A && h[1] == 0x45 && h[2] == 0xDF && h[3] == 0xA3) return PreviewKind.Media;
                    if (n >= 12 && h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 && h[8] == 0x41 && h[9] == 0x56 && h[10] == 0x49) return PreviewKind.Media;

                    int ctrl = 0;
                    for (int i = 0; i < n; i++)
                    {
                        byte b = h[i];
                        if (b == 0) return PreviewKind.None;
                        if (b < 32 && b != 9 && b != 10 && b != 13) ctrl++;
                    }
                    return ctrl <= n / 20 ? PreviewKind.Text : PreviewKind.None;
                }
                catch { return PreviewKind.None; }
            }

            public static bool IsSupportedFile(string path) => File.Exists(path) && DetectKind(path) != PreviewKind.None;

            public Panel Container { get; }
            private readonly Panel _contentHost;
            private readonly Label _header;
            private PictureBox? _pic;
            private TextBox? _textBox;
            private AxHost? _wmpHost;
            private dynamic? _wmp;

            private sealed class WmpAx : AxHost { public WmpAx() : base("6bf52a52-394a-11d3-b153-00c04f79faa6") { } public dynamic Ocx => GetOcx()!; }
            private sealed class FullscreenForm : Form
            {
                private readonly Func<Keys, bool> _handleCommandKey;
                public FullscreenForm(Func<Keys, bool> handleCommandKey) => _handleCommandKey = handleCommandKey;
                protected override bool ProcessCmdKey(ref Message msg, Keys keyData) => _handleCommandKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
            }

            public PreviewBox()
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                Container = new Panel { Dock = DockStyle.Fill, BackColor = NcBlueBg, Padding = new Padding(2), Visible = false };
                _header = new Label { Dock = DockStyle.Top, Height = 24, BackColor = NcInactiveHeader, ForeColor = Color.White, Font = new Font("Consolas", 9.5f, FontStyle.Bold), Text = " Preview", TextAlign = ContentAlignment.MiddleLeft };
                _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = NcBlueBg };
                _contentHost.Resize += (s, e) => SyncWmpBounds();
                Container.Controls.Add(_contentHost);
                Container.Controls.Add(_header);
            }

            private void SyncWmpBounds() { if (_wmpHost?.Parent != null && _wmpHost.Parent.Width > 10 && _wmpHost.Parent.Height > 10) _wmpHost.Bounds = new Rectangle(0, 0, _wmpHost.Parent.Width, _wmpHost.Parent.Height); }

            public void EnsureControls()
            {
                if (_pic == null) { _pic = new PictureBox { Dock = DockStyle.Fill, BackColor = NcBlueBg, SizeMode = PictureBoxSizeMode.Zoom, Visible = false }; _contentHost.Controls.Add(_pic); }
                if (_textBox == null) { _textBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both, BackColor = NcBlueBg, ForeColor = NcTextCyan, BorderStyle = BorderStyle.None, Font = new Font("Consolas", 9.5f, FontStyle.Regular), Visible = false }; _contentHost.Controls.Add(_textBox); }
                if (_wmpHost == null)
                {
                    try
                    {
                        var host = new WmpAx { Location = Point.Empty, Size = new Size(Math.Max(400, _contentHost.Width), Math.Max(250, _contentHost.Height)) };
                        ((ISupportInitialize)host).BeginInit(); _contentHost.Controls.Add(host); ((ISupportInitialize)host).EndInit(); host.CreateControl();
                        _wmp = host.Ocx; _wmp.uiMode = "full"; _wmp.stretchToFit = true; _wmp.settings.autoStart = true; _wmp.settings.mute = true; host.Visible = false; _wmpHost = host; SyncWmpBounds();
                    }
                    catch (Exception ex) { _header.Text = $" WMP Error: {ex.Message}"; }
                }
            }

            public void Clear()
            {
                if (_pic != null) { var old = _pic.Image; _pic.Image = null; old?.Dispose(); _pic.Visible = false; }
                if (_textBox != null) { _textBox.Text = ""; _textBox.Visible = false; }
                if (_wmpHost != null && _wmp != null) { try { _wmp.controls.stop(); _wmp.URL = ""; } catch { } _wmpHost.Visible = false; }
            }
            private static string ReadTextPreview(string fullPath, string ext)
            {
                const int maxBytes = 256 * 1024;
                using var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                int len = (int)Math.Min(fs.Length, maxBytes);
                byte[] buf = new byte[len];
                int read = fs.Read(buf, 0, len);

                Encoding enc = (ext.Equals(".nfo", StringComparison.OrdinalIgnoreCase) || ext.Equals(".diz", StringComparison.OrdinalIgnoreCase))
                    ? Encoding.GetEncoding(437)
                    : Encoding.UTF8;

                string text = enc.GetString(buf, 0, read);
                text = text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", Environment.NewLine);

                if (fs.Length > maxBytes) text += "\r\n\r\n--- [Trunkerat vid 256 KB] ---";
                return text;
            }

            public void Update(FileEntry? entry, bool isEnglish, Action? restoreFocus = null)
            {
                if (entry == null || entry.IsParent || entry.IsDirectory || !File.Exists(entry.FullPath))
                {
                    _header.Text = isEnglish ? " Preview: (None)" : " Förhandsvisning: (Ingen)";
                    Clear();
                    return;
                }

                string ext = Path.GetExtension(entry.FullPath);
                var kind = DetectKind(entry.FullPath);

                if (kind == PreviewKind.Image && _pic != null)
                {
                    Clear();
                    try
                    {
                        using var ms = new MemoryStream(File.ReadAllBytes(entry.FullPath));
                        using var img = Image.FromStream(ms);
                        _pic.Image = new Bitmap(img);
                        _pic.Visible = true;
                        _header.Text = $" {entry.Name}";
                    }
                    catch { _header.Text = $" Error: {entry.Name}"; }
                }
                else if (kind == PreviewKind.Text && _textBox != null)
                {
                    Clear();
                    try
                    {
                        _textBox.WordWrap = !ext.Equals(".nfo", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".diz", StringComparison.OrdinalIgnoreCase);
                        _textBox.Text = ReadTextPreview(entry.FullPath, ext);
                        _textBox.SelectionStart = 0;
                        _textBox.SelectionLength = 0;
                        _textBox.Visible = true;
                        _header.Text = $" {entry.Name}";
                    }
                    catch { _header.Text = $" Error: {entry.Name}"; }
                }
                else if (kind == PreviewKind.Media && _wmpHost != null && _wmp != null)
                {
                    Clear();
                    _header.Text = $" {entry.Name}";
                    SyncWmpBounds();
                    _wmpHost.Visible = true;
                    _wmp.URL = entry.FullPath;
                    _wmpHost.Width = Math.Max(10, _contentHost.Width - 1);
                    _wmpHost.Width = _contentHost.Width;

                    if (restoreFocus != null)
                    {
                        restoreFocus();
                        var t = new System.Windows.Forms.Timer { Interval = 120 };
                        t.Tick += (s, e) => { t.Stop(); t.Dispose(); restoreFocus(); };
                        t.Start();
                    }
                }
                else
                {
                    Clear();
                    _header.Text = $" {entry.Name}";
                }
            }

            public bool HasMedia =>
                (_wmpHost != null && _wmpHost.Visible && _wmp != null) ||
                (_pic != null && _pic.Visible && _pic.Image != null) ||
                (_textBox != null && _textBox.Visible);

            public bool SeekIfVideo(double seconds)
            {
                if (_wmpHost == null || !_wmpHost.Visible || _wmp == null) return false;
                SeekMedia(seconds);
                return true;
            }

            private void SeekMedia(double seconds)
            {
                if (_wmpHost == null || !_wmpHost.Visible || _wmp == null) return;
                try
                {
                    double pos = (double)_wmp.controls.currentPosition + seconds;
                    double dur = _wmp.currentMedia != null ? (double)_wmp.currentMedia.duration : 0;
                    if (pos < 0) pos = 0;
                    if (dur > 0 && pos > dur) pos = dur;
                    _wmp.controls.currentPosition = pos;
                }
                catch { }
            }

            public void ToggleFullscreen(Func<int, FileEntry?> navigateStep)
            {
                if (!HasMedia) return;

                PictureBox? bigPic = null;
                TextBox? bigText = null;
                FullscreenForm? fs = null;

                void SyncFullscreenDisplay()
                {
                    if (fs == null || bigPic == null || bigText == null) return;
                    bool isVid = _wmpHost != null && _wmpHost.Visible && _wmp != null;
                    bool isTxt = _textBox != null && _textBox.Visible;

                    if (isVid)
                    {
                        bigPic.Visible = false; bigPic.Image = null; bigText.Visible = false;
                        _wmp!.uiMode = "none";
                        if (_wmpHost!.Parent != fs) fs.Controls.Add(_wmpHost!);
                        _wmpHost!.Visible = true;
                        SyncWmpBounds();
                    }
                    else if (isTxt)
                    {
                        if (_wmpHost != null && _wmpHost.Parent == fs) _contentHost.Controls.Add(_wmpHost);
                        bigPic.Visible = false; bigPic.Image = null;
                        bigText.WordWrap = _textBox!.WordWrap;
                        bigText.Text = _textBox.Text;
                        bigText.SelectionStart = 0; bigText.SelectionLength = 0;
                        bigText.Visible = true; bigText.BringToFront();
                    }
                    else if (_pic != null && _pic.Visible && _pic.Image != null)
                    {
                        if (_wmpHost != null && _wmpHost.Parent == fs) _contentHost.Controls.Add(_wmpHost);
                        bigText.Visible = false;
                        bigPic.Image = _pic.Image;
                        bigPic.Visible = true; bigPic.BringToFront();
                    }
                }

                fs = new FullscreenForm(keyData =>
                {
                    bool isVid = _wmpHost != null && _wmpHost.Visible && _wmp != null;
                    Keys key = keyData & Keys.KeyCode;
                    bool ctrl = (keyData & Keys.Control) == Keys.Control;
                    double jump = ctrl ? 30.0 : 5.0;

                    if (key == Keys.F || key == Keys.Escape) { fs!.Close(); return true; }
                    if (key == Keys.Down || key == Keys.PageDown) { if (navigateStep(1) != null) SyncFullscreenDisplay(); return true; }
                    if (key == Keys.Up || key == Keys.PageUp) { if (navigateStep(-1) != null) SyncFullscreenDisplay(); return true; }
                    if (key == Keys.Right) { if (isVid) SeekMedia(jump); else if (navigateStep(1) != null) SyncFullscreenDisplay(); return true; }
                    if (key == Keys.Left) { if (isVid) SeekMedia(-jump); else if (navigateStep(-1) != null) SyncFullscreenDisplay(); return true; }
                    if (key == Keys.Space && isVid) { try { if ((int)_wmp!.playState == 3) _wmp.controls.pause(); else _wmp.controls.play(); } catch { } return true; }
                    return false;
                }) { FormBorderStyle = FormBorderStyle.None, WindowState = FormWindowState.Maximized, BackColor = NcBlueBg };

                bigPic = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black, Visible = false };
                bigPic.Click += (s, e) => fs.Close();
                bigText = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, BackColor = NcBlueBg, ForeColor = NcTextCyan, BorderStyle = BorderStyle.None, Font = new Font("Consolas", 11f, FontStyle.Regular), Padding = new Padding(12), Visible = false };
                fs.Controls.Add(bigPic); fs.Controls.Add(bigText);

                fs.Resize += (s, e) => SyncWmpBounds();
                fs.Shown += (s, e) => { SyncFullscreenDisplay(); fs.Activate(); };
                fs.FormClosing += (s, e) => { if (_wmp != null) try { _wmp.uiMode = "full"; } catch { } if (_wmpHost != null && _wmpHost.Parent == fs) _contentHost.Controls.Add(_wmpHost); SyncWmpBounds(); };
                using (fs) { fs.ShowDialog(); }
            }
        }
    }
}
