using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PLFileBrowser
{
    public partial class MainForm : Form
    {
        private readonly PanelSide _leftPanel;
        private readonly PanelSide _rightPanel;
        private PanelSide _activePanel;

        private readonly TextBox _searchBox;
        private readonly CheckBox _searchGlobalCheck;
        private readonly Button _searchBtn;
        private readonly Label _statusLabel;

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
            var lblSearch = new Label { Text = "ES Sök (Ctrl+F):", ForeColor = Color.White, AutoSize = true, Dock = DockStyle.Left, Padding = new Padding(0, 4, 6, 0) };
            _searchBox = new TextBox { Dock = DockStyle.Fill, BackColor = Color.FromArgb(40, 40, 55), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _searchGlobalCheck = new CheckBox { Text = "Hela datorn", ForeColor = Color.LightGray, AutoSize = true, Dock = DockStyle.Right, Padding = new Padding(8, 3, 8, 0) };
            _searchBtn = new Button { Text = "Sök", Width = 75, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(0, 110, 160), ForeColor = Color.White };

            _searchBtn.Click += async (s, e) => await RunEsSearchAsync();
            _searchBox.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await RunEsSearchAsync();
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    _activePanel.List.Focus();
                }
            };

            topBar.Controls.Add(_searchBox);
            topBar.Controls.Add(_searchGlobalCheck);
            topBar.Controls.Add(_searchBtn);
            topBar.Controls.Add(lblSearch);

            var split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Black,
                Margin = new Padding(0),
                Padding = new Padding(2)
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var startDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            _leftPanel = new PanelSide(startDir, SetActivePanel, OpenSelectedItem);
            _rightPanel = new PanelSide("C:\\", SetActivePanel, OpenSelectedItem);

            split.Controls.Add(_leftPanel.Container, 0, 0);
            split.Controls.Add(_rightPanel.Container, 1, 0);

            var bottomBar = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.Black };
            _statusLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                BackColor = Color.FromArgb(20, 20, 30),
                ForeColor = Color.Yellow,
                Text = " Redo.",
                TextAlign = ContentAlignment.MiddleLeft
            };

            var fnBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 1, Margin = new Padding(0) };
            for (int i = 0; i < 6; i++) fnBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16.66f));

            AddFnButton(fnBar, 0, "Enter Öppna", () => OpenSelectedItem(_activePanel));
            AddFnButton(fnBar, 1, "F5 Kopiera", CopySelected);
            AddFnButton(fnBar, 2, "F6 Flytta", MoveSelected);
            AddFnButton(fnBar, 3, "F7 Ny mapp", CreateFolderInActive);
            AddFnButton(fnBar, 4, "F8 Ta bort", DeleteSelected);
            AddFnButton(fnBar, 5, "Ctrl+F ES-Sök", () => { _searchBox.Focus(); _searchBox.SelectAll(); });

            bottomBar.Controls.Add(fnBar);
            bottomBar.Controls.Add(_statusLabel);

            Controls.Add(split);
            Controls.Add(topBar);
            Controls.Add(bottomBar);

            _activePanel = _leftPanel;
            SetActivePanel(_leftPanel);
        }

        private void AddFnButton(TableLayoutPanel bar, int col, string text, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = NcActiveHeader,
                ForeColor = Color.Black,
                Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                Margin = new Padding(1)
            };
            btn.Click += (s, e) => onClick();
            bar.Controls.Add(btn, col, 0);
        }

        private void SetActivePanel(PanelSide panel)
        {
            _activePanel = panel;
            _leftPanel.SetActiveState(_leftPanel == panel);
            _rightPanel.SetActiveState(_rightPanel == panel);
        }

        private PanelSide InactivePanel => _activePanel == _leftPanel ? _rightPanel : _leftPanel;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_searchBox.Focused)
                return base.ProcessCmdKey(ref msg, keyData);

            switch (keyData)
            {
                case Keys.Tab:
                    var target = InactivePanel;
                    SetActivePanel(target);
                    target.List.Focus();
                    return true;
                case Keys.F5:
                    CopySelected();
                    return true;
                case Keys.F6:
                    MoveSelected();
                    return true;
                case Keys.F7:
                    CreateFolderInActive();
                    return true;
                case Keys.F8:
                case Keys.Delete:
                    DeleteSelected();
                    return true;
                case Keys.Control | Keys.F:
                case Keys.Alt | Keys.F7:
                    _searchBox.Focus();
                    _searchBox.SelectAll();
                    return true;
                case Keys.Back:
                    _activePanel.GoUp();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
