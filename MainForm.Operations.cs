using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PLFileBrowser
{
    public partial class MainForm
    {
        private void OpenSelectedItem(PanelSide panel)
        {
            var item = panel.GetSelectedEntry();
            if (item == null) return;

            if (item.IsParent)
            {
                panel.GoUp();
            }
            else if (item.IsDirectory)
            {
                panel.LoadDirectory(item.FullPath);
            }
            else
            {
                try
                {
                    FileService.OpenWithDefaultApp(item.FullPath);
                    _statusLabel.Text = _isEnglish ? $" Opened: {item.Name}" : $" Öppnade: {item.Name}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        _isEnglish ? $"Could not open file:\n{ex.Message}" : $"Kunde inte öppna filen:\n{ex.Message}",
                        _isEnglish ? "Error" : "Fel",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void CopyPathToClipboard(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            try
            {
                Clipboard.SetText(path);
                _statusLabel.Text = _isEnglish
                    ? $" Copied path: {path}"
                    : $" Kopierade sökväg: {path}";
            }
            catch (Exception ex)
            {
                _statusLabel.Text = _isEnglish
                    ? $" Could not copy path: {ex.Message}"
                    : $" Kunde inte kopiera sökväg: {ex.Message}";
            }
        }

        private void RenameSelected()
        {
            var entry = _activePanel.GetSelectedEntry();
            if (entry == null || entry.IsParent) return;

            using var dlg = new Form
            {
                Text = _isEnglish ? "F2 - Rename" : "F2 - Byt namn",
                Size = new Size(400, 140),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var txt = new TextBox { Left = 15, Top = 18, Width = 350, Text = entry.Name };
            if (!entry.IsDirectory)
            {
                int dotIdx = entry.Name.LastIndexOf('.');
                if (dotIdx > 0)
                {
                    txt.SelectionStart = 0;
                    txt.SelectionLength = dotIdx;
                }
            }

            var ok = new Button
            {
                Text = _isEnglish ? "Rename" : "Byt namn",
                Left = 275,
                Top = 55,
                Width = 90,
                DialogResult = DialogResult.OK
            };

            dlg.Controls.Add(txt);
            dlg.Controls.Add(ok);
            dlg.AcceptButton = ok;

            if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(txt.Text))
            {
                try
                {
                    FileService.Rename(entry.FullPath, txt.Text.Trim());
                    _activePanel.RefreshList();
                    _statusLabel.Text = _isEnglish
                        ? $" Renamed to: {txt.Text.Trim()}"
                        : $" Bytte namn till: {txt.Text.Trim()}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        _isEnglish ? $"Rename failed:\n{ex.Message}" : $"Kunde inte byta namn:\n{ex.Message}",
                        _isEnglish ? "Error" : "Fel",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private async void CopySelected()
        {
            var targets = _activePanel.GetTargetPaths();
            if (targets.Count == 0) return;

            var destDir = InactivePanel.CurrentPath;
            if (string.IsNullOrEmpty(destDir) || destDir == "ES_SEARCH")
            {
                MessageBox.Show(
                    _isEnglish ? "Target panel must show a regular folder (not search results)." : "Målpanelen måste visa en vanlig mapp (inte sökresultat).",
                    _isEnglish ? "Copy" : "Kopiera",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string prompt = targets.Count == 1
                ? (_isEnglish ? $"Copy:\n{targets[0]}\n\nTo:\n{destDir}" : $"Kopiera:\n{targets[0]}\n\nTill:\n{destDir}")
                : (_isEnglish ? $"Copy {targets.Count} selected items to:\n{destDir}?" : $"Kopiera {targets.Count} markerade objekt till:\n{destDir}?");

            if (MessageBox.Show(prompt, _isEnglish ? "F5 - Copy" : "F5 - Kopiera", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            await RunFileOperationAsync(
                _isEnglish ? "Copying..." : "Kopierar...",
                _isEnglish ? $" Copied {targets.Count} items -> {destDir}" : $" Kopierade {targets.Count} objekt -> {destDir}",
                (progress, ct) => FileService.CopyMany(targets, destDir, true, progress, ct));

            InactivePanel.RefreshList();
        }
        private async void MoveSelected()
        {
            var targets = _activePanel.GetTargetPaths();
            if (targets.Count == 0) return;

            var destDir = InactivePanel.CurrentPath;
            if (string.IsNullOrEmpty(destDir) || destDir == "ES_SEARCH")
            {
                MessageBox.Show(
                    _isEnglish ? "Target panel must show a regular folder (not search results)." : "Målpanelen måste visa en vanlig mapp (inte sökresultat).",
                    _isEnglish ? "Move" : "Flytta",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string prompt = targets.Count == 1
                ? (_isEnglish ? $"Move:\n{targets[0]}\n\nTo:\n{destDir}" : $"Flytta:\n{targets[0]}\n\nTill:\n{destDir}")
                : (_isEnglish ? $"Move {targets.Count} selected items to:\n{destDir}?" : $"Flytta {targets.Count} markerade objekt till:\n{destDir}?");

            if (MessageBox.Show(prompt, _isEnglish ? "F6 - Move" : "F6 - Flytta", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            await RunFileOperationAsync(
                _isEnglish ? "Moving..." : "Flyttar...",
                _isEnglish ? $" Moved {targets.Count} items -> {destDir}" : $" Flyttade {targets.Count} objekt -> {destDir}",
                (progress, ct) => FileService.MoveMany(targets, destDir, true, progress, ct));

            _activePanel.RefreshList();
            InactivePanel.RefreshList();
        }

        private static string FormatSpeed(double bytesPerSec)
        {
            if (bytesPerSec >= 1024 * 1024)
                return $"{bytesPerSec / (1024 * 1024):F1} MB/s";
            if (bytesPerSec >= 1024)
                return $"{bytesPerSec / 1024:F0} KB/s";
            return $"{bytesPerSec:F0} B/s";
        }

        private async Task RunFileOperationAsync(string title, string doneStatus, Action<IProgress<TransferProgress>, CancellationToken> work)
        {
            using var cts = new CancellationTokenSource();
            using var progressDlg = new Form
            {
                Text = title,
                Size = new Size(460, 175),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                ControlBox = false,
                BackColor = NcBlueBg,
                ForeColor = Color.White,
                KeyPreview = true
            };

            var lblFile = new Label
            {
                Text = _isEnglish ? "Calculating size..." : "Beräknar storlek...",
                Dock = DockStyle.Top,
                Height = 32,
                Padding = new Padding(12, 10, 12, 0),
                AutoEllipsis = true
            };

            var lblStats = new Label
            {
                Text = "0%  |  0.0 MB/s",
                Dock = DockStyle.Top,
                Height = 28,
                ForeColor = Color.Yellow,
                Padding = new Padding(12, 2, 12, 0)
            };

            var bar = new ProgressBar
            {
                Style = ProgressBarStyle.Continuous,
                Minimum = 0,
                Maximum = 100,
                Dock = DockStyle.Top,
                Height = 22
            };

            var cancelPanel = new Panel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(0, 6, 12, 6) };
            var btnCancel = new Button
            {
                Text = _isEnglish ? "Cancel (Esc)" : "Avbryt (Esc)",
                Width = 110,
                Dock = DockStyle.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(160, 40, 40),
                ForeColor = Color.White
            };

            void TriggerCancel()
            {
                if (!cts.IsCancellationRequested)
                {
                    btnCancel.Enabled = false;
                    btnCancel.Text = _isEnglish ? "Canceling..." : "Avbryter...";
                    lblFile.Text = _isEnglish ? "Canceling and cleaning up..." : "Avbryter och städar upp...";
                    cts.Cancel();
                }
            }

            btnCancel.Click += (s, e) => TriggerCancel();
            progressDlg.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    TriggerCancel();
                }
            };

            cancelPanel.Controls.Add(btnCancel);
            progressDlg.Controls.Add(cancelPanel);
            progressDlg.Controls.Add(bar);
            progressDlg.Controls.Add(lblStats);
            progressDlg.Controls.Add(lblFile);

            var progress = new Progress<TransferProgress>(info =>
            {
                if (cts.IsCancellationRequested) return;
                string speedText = FormatSpeed(info.SpeedBytesPerSec);
                double copiedMb = info.BytesCopied / (1024.0 * 1024.0);
                double totalMb = info.TotalBytes / (1024.0 * 1024.0);

                bar.Value = info.Percent;
                lblFile.Text = _isEnglish ? $"File: {info.CurrentFile}" : $"Fil: {info.CurrentFile}";
                lblStats.Text = $"{info.Percent}%  ({copiedMb:F1} / {totalMb:F1} MB)  |  {speedText}";
                _statusLabel.Text = $" {title} {info.CurrentFile} ({speedText})";
            });

            progressDlg.Show(this);
            try
            {
                await Task.Run(() => work(progress, cts.Token), cts.Token);
                _statusLabel.Text = doneStatus;
            }
            catch (OperationCanceledException)
            {
                _statusLabel.Text = _isEnglish ? " Operation canceled by user." : " Åtgärden avbröts av användaren.";
            }
            catch (Exception ex)
            {
                _statusLabel.Text = _isEnglish ? " Operation failed." : " Åtgärden misslyckades.";
                MessageBox.Show(
                    _isEnglish ? $"File operation error:\n{ex.Message}" : $"Fel vid filhantering:\n{ex.Message}",
                    _isEnglish ? "Error" : "Fel",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                progressDlg.Close();
            }
        }
        private void DeleteSelected()
        {
            var targets = _activePanel.GetTargetPaths();
            if (targets.Count == 0) return;

            string prompt = targets.Count == 1
                ? (_isEnglish ? $"Are you sure you want to delete:\n{targets[0]}?" : $"Vill du verkligen ta bort:\n{targets[0]}?")
                : (_isEnglish ? $"Are you sure you want to delete {targets.Count} selected items?" : $"Vill du verkligen ta bort {targets.Count} markerade objekt?");

            if (MessageBox.Show(prompt, _isEnglish ? "F8 - Delete" : "F8 - Ta bort", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                FileService.DeleteMany(targets);
                _activePanel.RefreshList();
                _statusLabel.Text = _isEnglish ? $" Deleted {targets.Count} items." : $" Tog bort {targets.Count} objekt.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    _isEnglish ? $"Delete failed:\n{ex.Message}" : $"Borttagning misslyckades:\n{ex.Message}",
                    _isEnglish ? "Error" : "Fel",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void CreateFolderInActive()
        {
            if (_activePanel.CurrentPath == "ES_SEARCH") return;

            using var dlg = new Form
            {
                Text = _isEnglish ? "F7 - Create new folder" : "F7 - Skapa ny mapp",
                Size = new Size(400, 140),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };
            var txt = new TextBox { Left = 15, Top = 18, Width = 350 };
            var ok = new Button { Text = _isEnglish ? "Create" : "Skapa", Left = 285, Top = 55, Width = 80, DialogResult = DialogResult.OK };
            dlg.Controls.Add(txt);
            dlg.Controls.Add(ok);
            dlg.AcceptButton = ok;

            if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(txt.Text))
            {
                try
                {
                    FileService.CreateFolder(_activePanel.CurrentPath, txt.Text.Trim());
                    _activePanel.RefreshList();
                    _statusLabel.Text = _isEnglish ? $" Created folder: {txt.Text.Trim()}" : $" Skapade mapp: {txt.Text.Trim()}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        _isEnglish ? $"Could not create folder:\n{ex.Message}" : $"Kunde inte skapa mapp:\n{ex.Message}",
                        _isEnglish ? "Error" : "Fel",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private async Task RunEsSearchAsync()
        {
            var query = _searchBox.Text.Trim();
            if (string.IsNullOrEmpty(query)) return;

            _searchBtn.Enabled = false;
            _statusLabel.Text = _isEnglish ? $" Searching with es.exe for '{query}'..." : $" Söker med es.exe efter '{query}'...";

            try
            {
                var scope = _searchGlobalCheck.Checked || _activePanel.CurrentPath == "ES_SEARCH"
                    ? null
                    : _activePanel.CurrentPath;

                var hits = await FileService.SearchWithEsAsync(query, scope);
                _activePanel.ShowSearchResults(query, hits);
                _statusLabel.Text = _isEnglish ? $" ES search done: {hits.Count} hits for '{query}'." : $" ES-sökning klar: {hits.Count} träffar för '{query}'.";
                _activePanel.List.Focus();
            }
            catch (Exception ex)
            {
                _statusLabel.Text = _isEnglish ? " ES search failed." : " ES-sökning misslyckades.";
                MessageBox.Show(
                    _isEnglish ? $"Error running es.exe:\n{ex.Message}" : $"Fel vid körning av es.exe:\n{ex.Message}",
                    "Everything CLI (es.exe)",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _searchBtn.Enabled = true;
            }
        }
        private sealed class FileEntry
        {
            public string Name { get; init; } = "";
            public string FullPath { get; init; } = "";
            public bool IsDirectory { get; init; }
            public bool IsParent { get; init; }
            public bool IsTagged { get; set; }
        }

        private sealed class PanelSide
        {
            public Panel Container { get; }
            public ListView List { get; }
            private readonly ComboBox _driveCombo;
            private readonly TextBox _pathHeader;
            public string CurrentPath { get; private set; } = "";
            public bool IsPathEditing => _pathHeader.Focused;

            public PanelSide(string initialPath, Action<PanelSide> onActivate, Action<PanelSide> onOpen, Action<string> onCopyPath)
            {
                Container = new Panel { Dock = DockStyle.Fill, BackColor = NcBlueBg, Padding = new Padding(2) };

                var headerBar = new Panel { Dock = DockStyle.Top, Height = 28, BackColor = NcInactiveHeader };
                _driveCombo = new ComboBox { Dock = DockStyle.Left, Width = 65, DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (var d in DriveInfo.GetDrives().Where(d => d.IsReady))
                    _driveCombo.Items.Add(d.Name);

                _driveCombo.SelectedIndexChanged += (s, e) =>
                {
                    if (_driveCombo.SelectedItem is string drv && !CurrentPath.StartsWith(drv, StringComparison.OrdinalIgnoreCase))
                        LoadDirectory(drv);
                };

                var pathHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 5, 6, 0), BackColor = NcInactiveHeader };
                _pathHeader = new TextBox
                {
                    Dock = DockStyle.Fill,
                    BorderStyle = BorderStyle.None,
                    BackColor = NcInactiveHeader,
                    ForeColor = Color.White,
                    Font = new Font("Consolas", 10f, FontStyle.Bold)
                };

                _pathHeader.GotFocus += (s, e) =>
                {
                    onActivate(this);
                    if (CurrentPath != "ES_SEARCH")
                        _pathHeader.SelectAll();
                };

                _pathHeader.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        string target = _pathHeader.Text.Trim().Trim('"');
                        if (Directory.Exists(target))
                        {
                            LoadDirectory(target);
                            List.Focus();
                        }
                        else
                        {
                            _pathHeader.Text = CurrentPath;
                            List.Focus();
                        }
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        e.SuppressKeyPress = true;
                        _pathHeader.Text = CurrentPath;
                        List.Focus();
                    }
                };

                pathHost.Controls.Add(_pathHeader);
                headerBar.Controls.Add(pathHost);
                headerBar.Controls.Add(_driveCombo);

                List = new ListView
                {
                    Dock = DockStyle.Fill,
                    View = View.Details,
                    FullRowSelect = true,
                    MultiSelect = true,
                    HideSelection = false,
                    BackColor = NcBlueBg,
                    ForeColor = NcTextCyan,
                    BorderStyle = BorderStyle.None
                };
                List.Columns.Add("Namn", 340);
                List.Columns.Add("Storlek", 110, HorizontalAlignment.Right);
                List.Columns.Add("Ändrad", 150);

                List.GotFocus += (s, e) => onActivate(this);
                List.Click += (s, e) => onActivate(this);
                List.DoubleClick += (s, e) => onOpen(this);
                List.MouseDown += (s, e) =>
                {
                    if (e.Button == MouseButtons.Right)
                    {
                        onActivate(this);
                        var hit = List.GetItemAt(e.X, e.Y);
                        if (hit?.Tag is FileEntry entry)
                        {
                            List.SelectedItems.Clear();
                            hit.Selected = true;
                            hit.Focused = true;
                            onCopyPath(entry.FullPath);
                        }
                        else if (CurrentPath != "ES_SEARCH")
                        {
                            onCopyPath(CurrentPath);
                        }
                    }
                };
                List.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        onOpen(this);
                    }
                    else if (e.KeyCode == Keys.Insert || e.KeyCode == Keys.Space)
                    {
                        e.SuppressKeyPress = true;
                        ToggleCurrentTagAndAdvance();
                    }
                    else if (e.Control && e.KeyCode == Keys.A)
                    {
                        e.SuppressKeyPress = true;
                        ToggleAllTags();
                    }
                };

                Container.Controls.Add(List);
                Container.Controls.Add(headerBar);

                LoadDirectory(Directory.Exists(initialPath) ? initialPath : "C:\\");
            }
            public void SetLanguage(bool isEnglish)
            {
                List.Columns[0].Text = isEnglish ? "Name" : "Namn";
                List.Columns[1].Text = isEnglish ? "Size" : "Storlek";
                List.Columns[2].Text = isEnglish ? "Modified" : "Ändrad";
            }

            private void ToggleCurrentTagAndAdvance()
            {
                if (List.FocusedItem == null) return;
                int idx = List.FocusedItem.Index;
                var item = List.Items[idx];

                if (item.Tag is FileEntry entry && !entry.IsParent)
                {
                    entry.IsTagged = !entry.IsTagged;
                    item.ForeColor = entry.IsTagged
                        ? Color.Yellow
                        : (entry.IsDirectory ? NcDirWhite : NcTextCyan);
                }

                if (idx + 1 < List.Items.Count)
                {
                    List.SelectedItems.Clear();
                    List.Items[idx + 1].Selected = true;
                    List.Items[idx + 1].Focused = true;
                    List.EnsureVisible(idx + 1);
                }
            }

            private void ToggleAllTags()
            {
                bool anyUntagged = List.Items.Cast<ListViewItem>()
                    .Any(i => i.Tag is FileEntry e && !e.IsParent && !e.IsTagged);

                foreach (ListViewItem item in List.Items)
                {
                    if (item.Tag is FileEntry entry && !entry.IsParent)
                    {
                        entry.IsTagged = anyUntagged;
                        item.ForeColor = entry.IsTagged
                            ? Color.Yellow
                            : (entry.IsDirectory ? NcDirWhite : NcTextCyan);
                    }
                }
            }

            public List<string> GetTargetPaths()
            {
                var tagged = List.Items.Cast<ListViewItem>()
                    .Select(i => i.Tag as FileEntry)
                    .Where(e => e != null && !e.IsParent && e.IsTagged)
                    .Select(e => e!.FullPath)
                    .ToList();

                if (tagged.Count > 0)
                    return tagged;

                return List.SelectedItems.Cast<ListViewItem>()
                    .Select(i => i.Tag as FileEntry)
                    .Where(e => e != null && !e.IsParent)
                    .Select(e => e!.FullPath)
                    .ToList();
            }

            public void SetActiveState(bool active)
            {
                var bg = active ? NcActiveHeader : NcInactiveHeader;
                var fg = active ? Color.Black : Color.White;
                _pathHeader.BackColor = bg;
                _pathHeader.ForeColor = fg;
                if (_pathHeader.Parent != null)
                {
                    _pathHeader.Parent.BackColor = bg;
                    if (_pathHeader.Parent.Parent != null)
                        _pathHeader.Parent.Parent.BackColor = bg;
                }
            }

            public void RefreshList()
            {
                if (CurrentPath != "ES_SEARCH" && Directory.Exists(CurrentPath))
                    LoadDirectory(CurrentPath);
            }

            public void GoUp()
            {
                if (CurrentPath == "ES_SEARCH")
                {
                    var fallback = _driveCombo.SelectedItem?.ToString() ?? "C:\\";
                    LoadDirectory(fallback);
                    return;
                }
                var parent = Directory.GetParent(CurrentPath);
                if (parent != null)
                    LoadDirectory(parent.FullName);
            }

            public void LoadDirectory(string path)
            {
                try
                {
                    var dirs = FileService.GetDirectories(path);
                    var files = FileService.GetFiles(path);

                    CurrentPath = Path.GetFullPath(path);
                    _pathHeader.Text = CurrentPath;

                    var root = Path.GetPathRoot(CurrentPath);
                    if (root != null && _driveCombo.Items.Contains(root))
                        _driveCombo.SelectedItem = root;

                    List.BeginUpdate();
                    List.Items.Clear();
                    List.BackColor = NcBlueBg;

                    if (Directory.GetParent(CurrentPath) != null)
                    {
                        var upItem = new ListViewItem(new[] { "[..]", "<UPP>", "" })
                        {
                            Tag = new FileEntry { Name = "..", FullPath = CurrentPath, IsDirectory = true, IsParent = true },
                            ForeColor = NcDirWhite,
                            BackColor = NcBlueBg
                        };
                        List.Items.Add(upItem);
                    }

                    foreach (var d in dirs.OrderBy(x => x))
                    {
                        try
                        {
                            var di = new DirectoryInfo(d);
                            var item = new ListViewItem(new[] { $"[{di.Name}]", "<MAPP>", di.LastWriteTime.ToString("yyyy-MM-dd HH:mm") })
                            {
                                Tag = new FileEntry { Name = di.Name, FullPath = di.FullName, IsDirectory = true },
                                ForeColor = NcDirWhite,
                                BackColor = NcBlueBg
                            };
                            List.Items.Add(item);
                        }
                        catch { }
                    }

                    foreach (var f in files.OrderBy(x => x))
                    {
                        try
                        {
                            var fi = new FileInfo(f);
                            var item = new ListViewItem(new[] { fi.Name, $"{fi.Length:N0}", fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm") })
                            {
                                Tag = new FileEntry { Name = fi.Name, FullPath = fi.FullName, IsDirectory = false },
                                ForeColor = NcTextCyan,
                                BackColor = NcBlueBg
                            };
                            List.Items.Add(item);
                        }
                        catch { }
                    }

                    if (List.Items.Count > 0)
                    {
                        List.Items[0].Selected = true;
                        List.Items[0].Focused = true;
                    }

                    List.EndUpdate();
                    List.Invalidate();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Åtkomst nekad eller fel vid läsning av mapp:\n{ex.Message}", "Fel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            public void ShowSearchResults(string query, List<EsSearchHit> hits)
            {
                CurrentPath = "ES_SEARCH";
                _pathHeader.Text = $"[ES Sökresultat: {query}] (Backspace för att gå tillbaka)";

                List.BeginUpdate();
                List.Items.Clear();
                List.BackColor = NcBlueBg;

                foreach (var hit in hits)
                {
                    string sizeText = hit.IsDirectory ? "<MAPP>" : $"{hit.Size:N0}";
                    var item = new ListViewItem(new[] { hit.FullPath, sizeText, hit.Modified })
                    {
                        Tag = new FileEntry
                        {
                            Name = Path.GetFileName(hit.FullPath),
                            FullPath = hit.FullPath,
                            IsDirectory = hit.IsDirectory
                        },
                        ForeColor = hit.IsDirectory ? NcDirWhite : NcTextCyan,
                        BackColor = NcBlueBg
                    };
                    List.Items.Add(item);
                }

                if (List.Items.Count > 0)
                {
                    List.Items[0].Selected = true;
                    List.Items[0].Focused = true;
                }

                List.EndUpdate();
                List.Invalidate();
            }

            public FileEntry? GetSelectedEntry()
            {
                if (List.FocusedItem?.Tag is FileEntry focused)
                    return focused;
                if (List.SelectedItems.Count == 0) return null;
                return List.SelectedItems[0].Tag as FileEntry;
            }
        }
    }
}
