#pragma warning disable CS8602
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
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
            private static readonly HashSet<string> ImgExt = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".ico", ".tiff" };
            private static readonly HashSet<string> MediaExt = new(StringComparer.OrdinalIgnoreCase) { ".mp4", ".webm", ".mkv", ".mov", ".avi", ".wmv", ".m4v", ".mp3", ".wav", ".ogg", ".flac", ".m4a", ".aac" };

            public static bool IsSupportedFile(string path)
            {
                string ext = Path.GetExtension(path);
                return ImgExt.Contains(ext) || MediaExt.Contains(ext);
            }

            public Panel Container { get; }
            private readonly Panel _contentHost;
            private readonly Label _header;
            private PictureBox? _pic;
            private AxHost? _wmpHost;
            private dynamic? _wmp;

            private sealed class WmpAx : AxHost
            {
                public WmpAx() : base("6bf52a52-394a-11d3-b153-00c04f79faa6") { }
                public dynamic Ocx => GetOcx()!;
            }

            private sealed class FullscreenForm : Form
            {
                private readonly Func<Keys, bool> _handleCommandKey;
                public FullscreenForm(Func<Keys, bool> handleCommandKey) => _handleCommandKey = handleCommandKey;
                protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
                {
                    if (_handleCommandKey(keyData))
                        return true;
                    return base.ProcessCmdKey(ref msg, keyData);
                }
            }

            public PreviewBox()
            {
                Container = new Panel { Dock = DockStyle.Fill, BackColor = NcBlueBg, Padding = new Padding(2), Visible = false };
                _header = new Label
                {
                    Dock = DockStyle.Top, Height = 24, BackColor = NcInactiveHeader, ForeColor = Color.White,
                    Font = new Font("Consolas", 9.5f, FontStyle.Bold), Text = " Preview", TextAlign = ContentAlignment.MiddleLeft
                };
                _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = NcBlueBg };
                _contentHost.Resize += (s, e) => SyncWmpBounds();

                Container.Controls.Add(_contentHost);
                Container.Controls.Add(_header);
            }
            private void SyncWmpBounds()
            {
                if (_wmpHost != null && _wmpHost.Parent != null && _wmpHost.Parent.Width > 10 && _wmpHost.Parent.Height > 10)
                {
                    _wmpHost.Bounds = new Rectangle(0, 0, _wmpHost.Parent.Width, _wmpHost.Parent.Height);
                }
            }

            public void EnsureControls()
            {
                if (_pic == null)
                {
                    _pic = new PictureBox { Dock = DockStyle.Fill, BackColor = NcBlueBg, SizeMode = PictureBoxSizeMode.Zoom, Visible = false };
                    _contentHost.Controls.Add(_pic);
                }
                if (_wmpHost == null)
                {
                    try
                    {
                        int w = Math.Max(400, _contentHost.Width);
                        int h = Math.Max(250, _contentHost.Height);
                        var host = new WmpAx { Location = Point.Empty, Size = new Size(w, h) };
                        ((ISupportInitialize)host).BeginInit();
                        _contentHost.Controls.Add(host);
                        ((ISupportInitialize)host).EndInit();
                        host.CreateControl();

                        _wmp = host.Ocx;
                        _wmp.uiMode = "full";
                        _wmp.stretchToFit = true;
                        _wmp.settings.autoStart = true;
                        _wmp.settings.mute = true;
                        host.Visible = false;
                        _wmpHost = host;
                        SyncWmpBounds();
                    }
                    catch (Exception ex)
                    {
                        _header.Text = $" WMP Error: {ex.Message}";
                    }
                }
            }

            public void Clear()
            {
                if (_pic != null) { var old = _pic.Image; _pic.Image = null; old?.Dispose(); _pic.Visible = false; }
                if (_wmpHost != null && _wmp != null) { try { _wmp.controls.stop(); _wmp.URL = ""; } catch { } _wmpHost.Visible = false; }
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
                if (ImgExt.Contains(ext) && _pic != null)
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
                else if (MediaExt.Contains(ext) && _wmpHost != null && _wmp != null)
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
                (_pic != null && _pic.Visible && _pic.Image != null);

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
                FullscreenForm? fs = null;

                void SyncFullscreenDisplay()
                {
                    if (fs == null || bigPic == null) return;
                    bool isVid = _wmpHost != null && _wmpHost.Visible && _wmp != null;
                    if (isVid)
                    {
                        bigPic.Visible = false;
                        bigPic.Image = null;
                        _wmp!.uiMode = "none";
                        if (_wmpHost!.Parent != fs) fs.Controls.Add(_wmpHost!);
                        _wmpHost!.Visible = true;
                        SyncWmpBounds();
                    }
                    else if (_pic != null && _pic.Visible && _pic.Image != null)
                    {
                        if (_wmpHost != null && _wmpHost.Parent == fs) _contentHost.Controls.Add(_wmpHost);
                        bigPic.Image = _pic.Image;
                        bigPic.Visible = true;
                        bigPic.BringToFront();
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
                    if (key == Keys.Space && isVid)
                    {
                        try { if ((int)_wmp!.playState == 3) _wmp.controls.pause(); else _wmp.controls.play(); } catch { }
                        return true;
                    }
                    return false;
                })
                {
                    FormBorderStyle = FormBorderStyle.None,
                    WindowState = FormWindowState.Maximized,
                    BackColor = Color.Black
                };

                bigPic = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black, Visible = false };
                bigPic.Click += (s, e) => fs.Close();
                fs.Controls.Add(bigPic);

                fs.Resize += (s, e) => SyncWmpBounds();
                fs.Shown += (s, e) => { SyncFullscreenDisplay(); fs.Activate(); };
                fs.FormClosing += (s, e) =>
                {
                    if (_wmp != null) try { _wmp.uiMode = "full"; } catch { }
                    if (_wmpHost != null && _wmpHost.Parent == fs) _contentHost.Controls.Add(_wmpHost);
                    SyncWmpBounds();
                };

                using (fs)
                {
                    fs.ShowDialog();
                }
            }
        }
    }
}
