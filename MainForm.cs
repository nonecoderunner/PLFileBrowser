using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PLFileBrowser
{
    public partial class MainForm : Form
    {
        private readonly PanelSide _leftPanel;
        private readonly PanelSide _rightPanel;
        private PanelSide _activePanel = null!;
        private readonly Stack<Action> _undoStack = new();
        private bool _isUndoing = false;

        private readonly TableLayoutPanel _split;
        private readonly PreviewBox _leftPreview;
        private readonly PreviewBox _rightPreview;

        private bool _isEnglish = false;
        private readonly Label _lblSearch;
        private readonly TextBox _searchBox;
        private readonly CheckBox _searchGlobalCheck;
        private readonly CheckBox _previewCheck;
        private readonly Button _searchBtn;
        private readonly Button _cmdBtn;
        private readonly Button _langBtn;
        private readonly Label _statusLabel;
        private readonly Button[] _fnButtons = new Button[7];

        internal static readonly Color NcBlueBg = Color.FromArgb(0, 0, 128);
        internal static readonly Color NcActiveHeader = Color.FromArgb(0, 170, 170);
        internal static readonly Color NcInactiveHeader = Color.FromArgb(0, 85, 136);
        internal static readonly Color NcTextCyan = Color.FromArgb(130, 240, 255);
        internal static readonly Color NcDirWhite = Color.White;

        public MainForm()
        {
            Text = "PLFileBrowser - Oldschool File Commander Style";
            Size = new Size(1280, 760);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            Font = new Font("Consolas", 10f, FontStyle.Regular);

            var topBar = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Color.FromArgb(25, 25, 35), Padding = new Padding(6, 5, 6, 5) };
            _lblSearch = new Label { Text = "ES Sök (Ctrl+F):", ForeColor = Color.White, AutoSize = true, Dock = DockStyle.Left, Padding = new Padding(0, 4, 6, 0) };
            _searchBox = new TextBox { Dock = DockStyle.Fill, BackColor = Color.FromArgb(40, 40, 55), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _previewCheck = new CheckBox { Text = "Preview", ForeColor = NcTextCyan, AutoSize = true, Dock = DockStyle.Right, Padding = new Padding(8, 3, 8, 0) };
            _searchGlobalCheck = new CheckBox { Text = "Hela datorn", ForeColor = Color.LightGray, AutoSize = true, Dock = DockStyle.Right, Padding = new Padding(8, 3, 8, 0) };
            _searchBtn = new Button { Text = "Sök", Width = 75, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(0, 110, 160), ForeColor = Color.White };
            _cmdBtn = new Button { Text = "CMD", Width = 50, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(45, 45, 65), ForeColor = NcTextCyan };
            _langBtn = new Button { Text = "EN", Width = 45, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(60, 60, 80), ForeColor = Color.Yellow };

            _cmdBtn.Click += (s, e) => OpenCmdInActiveFolder();
            _langBtn.Click += (s, e) => ToggleLanguage();
            _previewCheck.CheckedChanged += (s, e) => TogglePreviewPane(_previewCheck.Checked);
            _searchBtn.Click += async (s, e) => await RunEsSearchAsync();
            _searchBox.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await RunEsSearchAsync(); }
                else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; _activePanel?.List.Focus(); }
            };

            topBar.Controls.Add(_searchBox);
            topBar.Controls.Add(_previewCheck);
            topBar.Controls.Add(_searchGlobalCheck);
            topBar.Controls.Add(_searchBtn);
            topBar.Controls.Add(_cmdBtn);
            topBar.Controls.Add(_langBtn);
            topBar.Controls.Add(_lblSearch);

            _split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2,
                BackColor = Color.Black, Margin = new Padding(0), Padding = new Padding(2)
            };
            _split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _split.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _split.RowStyles.Add(new RowStyle(SizeType.Percent, 0f));

            var startDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            _leftPanel = new PanelSide(startDir, SetActivePanel, OpenSelectedItem, CopyPathToClipboard, OnSelectionChanged, RecordPanelNavigation);
            _rightPanel = new PanelSide("C:\\", SetActivePanel, OpenSelectedItem, CopyPathToClipboard, OnSelectionChanged, RecordPanelNavigation);

            _leftPreview = new PreviewBox();
            _rightPreview = new PreviewBox();

            _split.Controls.Add(_leftPanel.Container, 0, 0);
            _split.Controls.Add(_rightPanel.Container, 1, 0);
            _split.Controls.Add(_leftPreview.Container, 0, 1);
            _split.Controls.Add(_rightPreview.Container, 1, 1);
            var bottomBar = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.Black };
            _statusLabel = new Label
            {
                Dock = DockStyle.Top, Height = 22, BackColor = Color.FromArgb(20, 20, 30),
                ForeColor = Color.Yellow, Text = " Redo.", TextAlign = ContentAlignment.MiddleLeft
            };

            var fnBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 1, Margin = new Padding(0) };
            for (int i = 0; i < 7; i++) fnBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28f));

            _fnButtons[0] = AddFnButton(fnBar, 0, "Enter Öppna", () => { if (_activePanel != null) OpenSelectedItem(_activePanel); });
            _fnButtons[1] = AddFnButton(fnBar, 1, "F2 Byt namn", RenameSelected);
            _fnButtons[2] = AddFnButton(fnBar, 2, "F5 Kopiera", CopySelected);
            _fnButtons[3] = AddFnButton(fnBar, 3, "F6 Flytta", MoveSelected);
            _fnButtons[4] = AddFnButton(fnBar, 4, "F7 Ny mapp", CreateFolderInActive);
            _fnButtons[5] = AddFnButton(fnBar, 5, "F8 Ta bort", DeleteSelected);
            _fnButtons[6] = AddFnButton(fnBar, 6, "Ctrl+F ES-Sök", () => { _searchBox.Focus(); _searchBox.SelectAll(); });

            bottomBar.Controls.Add(fnBar);
            bottomBar.Controls.Add(_statusLabel);

            Controls.Add(_split);
            Controls.Add(topBar);
            Controls.Add(bottomBar);

            _activePanel = _leftPanel;
            SetActivePanel(_leftPanel);
        }

        private void RecordPanelNavigation(PanelSide panel, string oldPath, string? oldSelected)
        {
            if (_isUndoing || string.IsNullOrEmpty(oldPath) || oldPath == "ES_SEARCH") return;
            _undoStack.Push(() =>
            {
                if (Directory.Exists(oldPath))
                {
                    SetActivePanel(panel);
                    panel.List.Focus();
                    panel.LoadDirectory(oldPath, oldSelected);
                }
            });
        }

        private void UndoLastNavigation()
        {
            if (_undoStack.Count == 0)
            {
                _statusLabel.Text = _isEnglish ? " Nothing to undo." : " Inget att ångra.";
                return;
            }

            _isUndoing = true;
            try
            {
                var undoAction = _undoStack.Pop();
                undoAction();
                UpdateAllPreviews();
                _statusLabel.Text = _isEnglish ? $" Undid navigation ({_undoStack.Count} left)." : $" Ångrade mappbyte ({_undoStack.Count} kvar).";
            }
            finally { _isUndoing = false; }
        }

        private void OpenCmdInActiveFolder()
        {
            string dir = _activePanel?.CurrentPath ?? "";
            if (string.IsNullOrEmpty(dir) || dir == "ES_SEARCH" || !Directory.Exists(dir))
            {
                dir = InactivePanel?.CurrentPath ?? "C:\\";
                if (!Directory.Exists(dir)) dir = "C:\\";
            }

            try
            {
                Process.Start(new ProcessStartInfo { FileName = "cmd.exe", WorkingDirectory = dir, UseShellExecute = true });
                _statusLabel.Text = _isEnglish ? $" Opened CMD in: {dir}" : $" Öppnade CMD i: {dir}";
            }
            catch (Exception ex) { _statusLabel.Text = _isEnglish ? $" Could not open CMD: {ex.Message}" : $" Kunde inte öppna CMD: {ex.Message}"; }
        }

        private void EqualizePanels()
        {
            string srcDir = _activePanel.CurrentPath;
            if (string.IsNullOrEmpty(srcDir) || srcDir == "ES_SEARCH" || !Directory.Exists(srcDir)) return;

            var targetPanel = InactivePanel;
            var selected = _activePanel.GetSelectedEntry();
            string? itemName = (selected != null && !selected.IsParent) ? selected.Name : null;

            targetPanel.LoadDirectory(srcDir, itemName);
            UpdateAllPreviews();
            _statusLabel.Text = _isEnglish ? $" Synced other panel to: {srcDir}" : $" Öppnade samma mapp i andra panelen: {srcDir}";
        }

        private void SwapPanels()
        {
            string leftDir = _leftPanel.CurrentPath;
            string rightDir = _rightPanel.CurrentPath;
            if (leftDir == "ES_SEARCH" || rightDir == "ES_SEARCH" || !Directory.Exists(leftDir) || !Directory.Exists(rightDir)) return;

            string? leftSel = _leftPanel.GetSelectedEntry() is { IsParent: false } le ? le.Name : null;
            string? rightSel = _rightPanel.GetSelectedEntry() is { IsParent: false } re ? re.Name : null;

            _isUndoing = true;
            try
            {
                _leftPanel.LoadDirectory(rightDir, rightSel);
                _rightPanel.LoadDirectory(leftDir, leftSel);
            }
            finally { _isUndoing = false; }

            _undoStack.Push(() =>
            {
                _leftPanel.LoadDirectory(leftDir, leftSel);
                _rightPanel.LoadDirectory(rightDir, rightSel);
            });

            UpdateAllPreviews();
            _statusLabel.Text = _isEnglish ? " Swapped panels." : " Bytte plats på panelerna.";
        }

        private void RefreshAllPanels()
        {
            _isUndoing = true;
            try { _leftPanel.RefreshList(); _rightPanel.RefreshList(); }
            finally { _isUndoing = false; }
            UpdateAllPreviews();
            _statusLabel.Text = _isEnglish ? " Refreshed." : " Uppdaterade listor.";
        }

        private Button AddFnButton(TableLayoutPanel bar, int col, string text, Action onClick)
        {
            var btn = new Button
            {
                Text = text, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = NcActiveHeader,
                ForeColor = Color.Black, Font = new Font("Consolas", 9.5f, FontStyle.Bold), Margin = new Padding(1)
            };
            btn.Click += (s, e) => onClick();
            bar.Controls.Add(btn, col, 0);
            return btn;
        }

        private void ToggleLanguage()
        {
            _isEnglish = !_isEnglish;
            _langBtn.Text = _isEnglish ? "SV" : "EN";

            _lblSearch.Text = _isEnglish ? "ES Search (Ctrl+F):" : "ES Sök (Ctrl+F):";
            _searchGlobalCheck.Text = _isEnglish ? "Entire PC" : "Hela datorn";
            _searchBtn.Text = _isEnglish ? "Search" : "Sök";
            _statusLabel.Text = _isEnglish ? " Ready." : " Redo.";

            _fnButtons[0].Text = _isEnglish ? "Enter Open" : "Enter Öppna";
            _fnButtons[1].Text = _isEnglish ? "F2 Rename" : "F2 Byt namn";
            _fnButtons[2].Text = _isEnglish ? "F5 Copy" : "F5 Kopiera";
            _fnButtons[3].Text = _isEnglish ? "F6 Move" : "F6 Flytta";
            _fnButtons[4].Text = _isEnglish ? "F7 New folder" : "F7 Ny mapp";
            _fnButtons[5].Text = _isEnglish ? "F8 Delete" : "F8 Ta bort";
            _fnButtons[6].Text = _isEnglish ? "Ctrl+F ES-Search" : "Ctrl+F ES-Sök";

            _leftPanel.SetLanguage(_isEnglish);
            _rightPanel.SetLanguage(_isEnglish);
            UpdateAllPreviews();
        }

        private void SetActivePanel(PanelSide panel)
        {
            _activePanel = panel;
            _leftPanel.SetActiveState(_leftPanel == panel);
            _rightPanel.SetActiveState(_rightPanel == panel);
        }

        private void OnSelectionChanged(PanelSide panel)
        {
            if (!_previewCheck.Checked) return;
            Action? restore = () => _activePanel?.List.Focus();
            if (panel == _leftPanel) _leftPreview.Update(_leftPanel.GetSelectedEntry(), _isEnglish, restore);
            else if (panel == _rightPanel) _rightPreview.Update(_rightPanel.GetSelectedEntry(), _isEnglish, restore);
        }

        private PanelSide InactivePanel => _activePanel == _leftPanel ? _rightPanel : _leftPanel;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_searchBox.Focused || _leftPanel.IsPathEditing || _rightPanel.IsPathEditing)
                return base.ProcessCmdKey(ref msg, keyData);

            switch (keyData)
            {
                case Keys.Tab: var target = InactivePanel; SetActivePanel(target); target.List.Focus(); return true;
                case Keys.Control | Keys.Z: UndoLastNavigation(); return true;
                case Keys.Control | Keys.E: EqualizePanels(); return true;
                case Keys.Control | Keys.U: SwapPanels(); return true;
                case Keys.Control | Keys.R: RefreshAllPanels(); return true;
                case Keys.Control | Keys.T: OpenCmdInActiveFolder(); return true;
                case Keys.Control | Keys.J: JumpToSelectedPath(); return true;
                case Keys.F: if (_previewCheck.Checked) { ToggleActivePreviewFullscreen(); return true; } break;
                case Keys.Right:
                case Keys.Control | Keys.Right: if (_previewCheck.Checked && SeekActivePreview((keyData & Keys.Control) == Keys.Control ? 30.0 : 5.0)) return true; break;
                case Keys.Left:
                case Keys.Control | Keys.Left: if (_previewCheck.Checked && SeekActivePreview((keyData & Keys.Control) == Keys.Control ? -30.0 : -5.0)) return true; break;
                case Keys.F2: RenameSelected(); return true;
                case Keys.F5: CopySelected(); return true;
                case Keys.F6: MoveSelected(); return true;
                case Keys.F7: CreateFolderInActive(); return true;
                case Keys.F8:
                case Keys.Delete: DeleteSelected(); return true;
                case Keys.Control | Keys.F:
                case Keys.Alt | Keys.F7: _searchBox.Focus(); _searchBox.SelectAll(); return true;
                case Keys.Back: _activePanel.GoUp(); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
