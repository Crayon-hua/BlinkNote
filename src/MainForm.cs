using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BlinkNote
{
    internal enum HeaderIconKind
    {
        Plus,
        Copy,
        Search,
        Pin,
        DockBack,
        Theme,
        Menu,
        Close
    }

    internal sealed class HeaderIconButton : Control
    {
        public HeaderIconKind IconKind { get; set; }
        public bool Active { get; set; }
        public bool IsDarkTheme { get; set; }
        public ThemePalette Palette { get; set; }

        private bool _hovered;

        public HeaderIconButton(HeaderIconKind kind)
        {
            IconKind = kind;
            Size = new Size(30, 28);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ThemePalette p = Palette ?? ThemePalette.Dark;

            if (_hovered)
            {
                Color hoverBg = IconKind == HeaderIconKind.Close
                    ? Color.FromArgb(200, 215, 68, 68)
                    : p.ButtonHoverBg;
                using (GraphicsPath path = CreateRoundedRect(new Rectangle(2, 2, Width - 4, Height - 4), 6))
                using (SolidBrush br = new SolidBrush(hoverBg))
                {
                    g.FillPath(br, path);
                }
            }

            Color fg = Active ? p.Accent : p.TextMuted;
            if (_hovered)
            {
                fg = IconKind == HeaderIconKind.Close ? Color.White : (Active ? p.Accent : p.TextPrimary);
            }

            float cx = Width / 2f;
            float cy = Height / 2f;

            using (Pen pen = new Pen(fg, 1.5f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                switch (IconKind)
                {
                    case HeaderIconKind.Plus:
                        g.DrawLine(pen, cx - 4.5f, cy, cx + 4.5f, cy);
                        g.DrawLine(pen, cx, cy - 4.5f, cx, cy + 4.5f);
                        break;

                    case HeaderIconKind.Copy:
                        g.DrawRectangle(pen, cx - 4.8f, cy - 2.6f, 6.8f, 8.2f);
                        g.DrawLine(pen, cx - 2.2f, cy - 5.2f, cx + 4.6f, cy - 5.2f);
                        g.DrawLine(pen, cx + 4.6f, cy - 5.2f, cx + 4.6f, cy + 3.0f);
                        break;

                    case HeaderIconKind.Search:
                        g.DrawEllipse(pen, cx - 5.0f, cy - 5.0f, 7.6f, 7.6f);
                        g.DrawLine(pen, cx + 1.4f, cy + 1.4f, cx + 5.2f, cy + 5.2f);
                        break;

                    case HeaderIconKind.DockBack:
                        // Arrow pointing down-left into a corner tray
                        g.DrawLine(pen, cx + 4.5f, cy - 4.5f, cx - 2.5f, cy + 2.5f);
                        g.DrawLine(pen, cx - 2.5f, cy + 2.5f, cx + 2.0f, cy + 2.5f);
                        g.DrawLine(pen, cx - 2.5f, cy + 2.5f, cx - 2.5f, cy - 2.0f);
                        g.DrawLine(pen, cx - 5.0f, cy + 5.0f, cx + 4.5f, cy + 5.0f);
                        break;

                    case HeaderIconKind.Close:
                        g.DrawLine(pen, cx - 4f, cy - 4f, cx + 4f, cy + 4f);
                        g.DrawLine(pen, cx + 4f, cy - 4f, cx - 4f, cy + 4f);
                        break;

                    case HeaderIconKind.Menu:
                        using (SolidBrush br = new SolidBrush(fg))
                        {
                            g.FillEllipse(br, cx - 5.5f, cy - 1.3f, 2.6f, 2.6f);
                            g.FillEllipse(br, cx - 1.3f, cy - 1.3f, 2.6f, 2.6f);
                            g.FillEllipse(br, cx + 2.9f, cy - 1.3f, 2.6f, 2.6f);
                        }
                        break;

                    case HeaderIconKind.Pin:
                        if (Active)
                        {
                            using (SolidBrush br = new SolidBrush(fg))
                            {
                                g.FillEllipse(br, cx - 3.5f, cy - 4.5f, 7f, 7f);
                            }
                            g.DrawLine(pen, cx, cy + 2.5f, cx, cy + 5.8f);
                        }
                        else
                        {
                            g.DrawEllipse(pen, cx - 3.2f, cy - 4.5f, 6.4f, 6.4f);
                            g.DrawLine(pen, cx, cy + 2.2f, cx, cy + 5.6f);
                        }
                        break;

                    case HeaderIconKind.Theme:
                        if (IsDarkTheme)
                        {
                            // Sun icon (click to switch to light)
                            g.DrawEllipse(pen, cx - 2.6f, cy - 2.6f, 5.2f, 5.2f);
                            for (int i = 0; i < 8; i++)
                            {
                                double ang = i * Math.PI / 4.0;
                                float x1 = cx + (float)Math.Cos(ang) * 4.4f;
                                float y1 = cy + (float)Math.Sin(ang) * 4.4f;
                                float x2 = cx + (float)Math.Cos(ang) * 6.0f;
                                float y2 = cy + (float)Math.Sin(ang) * 6.0f;
                                g.DrawLine(pen, x1, y1, x2, y2);
                            }
                        }
                        else
                        {
                            // Moon icon (click to switch to dark)
                            g.DrawArc(pen, cx - 4.5f, cy - 4.5f, 9f, 9f, 40f, 260f);
                            g.DrawArc(pen, cx - 1.2f, cy - 4.2f, 7.2f, 7.2f, 90f, 165f);
                        }
                        break;
                }
            }
        }

        public static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class ResizePassThroughPanel : Panel
    {
        public Func<Point, bool> ShouldPassThrough { get; set; }

        public ResizePassThroughPanel()
        {
            DoubleBuffered = true;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_NCHITTEST && ShouldPassThrough != null)
            {
                Form form = FindForm();
                if (form != null)
                {
                    long lp = m.LParam.ToInt64();
                    int sx = (short)(lp & 0xFFFF);
                    int sy = (short)((lp >> 16) & 0xFFFF);
                    Point formPt = form.PointToClient(new Point(sx, sy));
                    if (ShouldPassThrough(formPt))
                    {
                        m.Result = (IntPtr)NativeMethods.HTTRANSPARENT;
                        return;
                    }
                }
            }
            base.WndProc(ref m);
        }
    }

    internal sealed class MainForm : Form
    {
        private const int HotkeyId = 0xB101;
        private const int ResizeEdge = 8;
        private const int ResizeCorner = 14;
        private const int ResizeGripZone = 18;

        private readonly AppConfig _config;
        private readonly NoteStore _store;
        private readonly uint _activateMsg;
        private readonly bool _startSilent;

        private ThemePalette _theme;
        private NoteItem _activeNote;
        private bool _suppressTextChanged;
        private bool _allowExit;
        private bool _uninstalling;
        private bool _hotkeyRegistered;
        private bool _isSaving;
        private bool _modalOpen;

        private Panel _headerPanel;
        private Panel _tabsHost;
        private Label _dockDropBanner;
        private Panel _searchBar;
        private TextBox _searchBox;
        private Label _searchScopeBtn;
        private Label _searchCountLabel;
        private Button _searchPrevBtn;
        private Button _searchNextBtn;
        private Button _searchCloseBtn;
        private bool _searchAllNotes;
        private List<SearchMatch> _searchMatches;
        private int _searchMatchIndex;

        private readonly Dictionary<string, DetachedNoteForm> _detachedForms = new Dictionary<string, DetachedNoteForm>(StringComparer.OrdinalIgnoreCase);
        private bool _dockHighlightActive;

        private Panel _editorContainer;
        private NoteRichEditor _editor;
        private Panel _footerPanel;
        private Label _statusLabel;
        private Label _clipboardBadge;
        private Label _updateBadge;
        private Label _hotkeyLabel;
        private HeaderIconButton _addTabBtn;
        private HeaderIconButton _copyBtn;
        private HeaderIconButton _searchBtn;
        private HeaderIconButton _pinBtn;
        private HeaderIconButton _themeBtn;
        private HeaderIconButton _menuBtn;
        private HeaderIconButton _closeBtn;
        private ToolTip _toolTip;

        private NotifyIcon _trayIcon;
        private Icon _generatedIcon;
        private ContextMenuStrip _appMenu;
        private ToolStripMenuItem _miTopMost;
        private ToolStripMenuItem _miAutoHide;
        private ToolStripMenuItem _miDarkMode;
        private ToolStripMenuItem _miAutoStart;
        private ToolStripMenuItem _miAutoUpdate;
        private ToolStripMenuItem _miShowHide;

        private Timer _saveTimer;
        private Timer _updateTimer;
        private Timer _blurWatchTimer;
        private Timer _toastTimer;
        private string _toastMessage;
        private string _pendingClipboardText;
        private string _lastHandledClipboardText;
        private uint _lastHandledClipboardSeq;
        private int _shownAtTick;
        private readonly uint _currentPid;
        private UpdateInfo _pendingUpdate;
        private bool _checkingUpdate;

        public MainForm(uint activateMsg, bool startSilent)
        {
            _activateMsg = activateMsg;
            _startSilent = startSilent;
            _currentPid = (uint)Process.GetCurrentProcess().Id;
            _searchMatches = new List<SearchMatch>();
            _searchMatchIndex = -1;
            _config = AppConfig.Load();
            _store = new NoteStore(_config.ResolvedNotesDir);
            _store.Load();
            _theme = ThemePalette.ForMode(_config.DarkMode);

            InitFormProperties();
            InitControls();
            InitTray();
            InitTimers();

            SelectInitialNote();
            ApplyTheme();

            SystemEvents.SessionEnding += OnSessionEnding;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW;
                cp.ClassStyle |= NativeMethods.CS_DROPSHADOW;
                return cp;
            }
        }

        private void InitFormProperties()
        {
            Text = "瞬笺 BlinkNote";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(320, 220);
            Size = new Size(_config.WindowWidth, _config.WindowHeight);
            TopMost = _config.TopMost;
            Opacity = _startSilent ? 0.0 : _config.Opacity;
            DoubleBuffered = true;
            ResizeRedraw = true;
            KeyPreview = true;
            AllowDrop = true;
            Padding = new Padding(1);
            DragEnter += OnFilesDragEnter;
            DragDrop += OnFilesDragDrop;

            RestoreOrCenterBounds();
        }

        private void RestoreOrCenterBounds()
        {
            Rectangle target = new Rectangle(_config.WindowX, _config.WindowY, _config.WindowWidth, _config.WindowHeight);
            bool valid = false;
            if (_config.WindowX >= -10000 && _config.WindowY >= -10000 && (_config.WindowX != -1 || _config.WindowY != -1))
            {
                foreach (Screen scr in Screen.AllScreens)
                {
                    Rectangle intersect = Rectangle.Intersect(scr.WorkingArea, target);
                    if (intersect.Width >= 100 && intersect.Height >= 60)
                    {
                        valid = true;
                        break;
                    }
                }
            }

            if (valid)
            {
                Location = new Point(_config.WindowX, _config.WindowY);
            }
            else
            {
                Rectangle area = Screen.PrimaryScreen.WorkingArea;
                int x = area.Right - Width - 36;
                int y = area.Bottom - Height - 36;
                Location = new Point(Math.Max(area.Left + 20, x), Math.Max(area.Top + 20, y));
            }
        }

        private void InitControls()
        {
            _toolTip = new ToolTip();
            _toolTip.InitialDelay = 350;

            // Header
            _headerPanel = new ResizePassThroughPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                Padding = new Padding(8, 7, 8, 5),
                ShouldPassThrough = IsInResizeZone
            };
            _headerPanel.MouseDown += OnHeaderMouseDown;
            _headerPanel.Paint += OnHeaderPaint;

            _closeBtn = new HeaderIconButton(HeaderIconKind.Close) { Dock = DockStyle.Right };
            _closeBtn.Click += delegate { HideToTray(); };
            _toolTip.SetToolTip(_closeBtn, "隐藏到托盘 (Esc)");

            _menuBtn = new HeaderIconButton(HeaderIconKind.Menu) { Dock = DockStyle.Right };
            _menuBtn.Click += delegate
            {
                SyncMenuStates();
                _appMenu.Show(_menuBtn, new Point(0, _menuBtn.Height + 2));
            };
            _toolTip.SetToolTip(_menuBtn, "设置与更多");

            _themeBtn = new HeaderIconButton(HeaderIconKind.Theme) { Dock = DockStyle.Right };
            _themeBtn.Click += delegate { ToggleDarkMode(); };
            _toolTip.SetToolTip(_themeBtn, "切换深浅主题");

            _pinBtn = new HeaderIconButton(HeaderIconKind.Pin) { Dock = DockStyle.Right, Active = _config.TopMost };
            _pinBtn.Click += delegate { ToggleTopMost(); };
            _toolTip.SetToolTip(_pinBtn, "窗口置顶");

            _searchBtn = new HeaderIconButton(HeaderIconKind.Search) { Dock = DockStyle.Right };
            _searchBtn.Click += delegate
            {
                if (_searchBar.Visible) CloseSearchBar();
                else OpenSearchBar(false);
            };
            _toolTip.SetToolTip(_searchBtn, "快速搜索 (Ctrl+F / Ctrl+Shift+F)");

            _copyBtn = new HeaderIconButton(HeaderIconKind.Copy) { Dock = DockStyle.Right };
            _copyBtn.Click += delegate { CopyActiveNoteToClipboard(); };
            _toolTip.SetToolTip(_copyBtn, "一键复制当前便签 (Ctrl+Shift+C)");

            _tabsHost = new ResizePassThroughPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 0, 4, 0),
                ShouldPassThrough = IsInResizeZone
            };
            _tabsHost.MouseDown += OnHeaderMouseDown;
            _tabsHost.Resize += delegate
            {
                if (_activeNote != null) RebuildTabs();
            };

            _addTabBtn = new HeaderIconButton(HeaderIconKind.Plus) { Size = new Size(26, 26) };
            _addTabBtn.Click += delegate { AddNewTab(); };
            _toolTip.SetToolTip(_addTabBtn, "新建便签页 (Ctrl+T)");

            _headerPanel.Controls.Add(_tabsHost);
            _headerPanel.Controls.Add(_copyBtn);
            _headerPanel.Controls.Add(_searchBtn);
            _headerPanel.Controls.Add(_pinBtn);
            _headerPanel.Controls.Add(_themeBtn);
            _headerPanel.Controls.Add(_menuBtn);
            _headerPanel.Controls.Add(_closeBtn);

            _dockDropBanner = new Label
            {
                Dock = DockStyle.Fill,
                Text = "松开鼠标，归位到标签栏",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft YaHei UI", 9.0f, FontStyle.Bold),
                ForeColor = Color.White,
                Visible = false
            };
            _headerPanel.Controls.Add(_dockDropBanner);
            _dockDropBanner.BringToFront();

            // Inline Search Bar (hidden until Ctrl+F / Ctrl+Shift+F)
            _searchBar = new ResizePassThroughPanel
            {
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(12, 5, 10, 5),
                Visible = false,
                ShouldPassThrough = IsInResizeZone
            };
            _searchBar.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen pen = new Pen(_theme.Border, 1f))
                {
                    pe.Graphics.DrawLine(pen, 0, _searchBar.Height - 1, _searchBar.Width, _searchBar.Height - 1);
                }
            };

            _searchCloseBtn = CreateMiniSearchButton("×", 24);
            _searchCloseBtn.Click += delegate { CloseSearchBar(); };

            _searchNextBtn = CreateMiniSearchButton("↓", 24);
            _searchNextBtn.Click += delegate { NavigateSearchMatch(1); };
            _toolTip.SetToolTip(_searchNextBtn, "下一个 (Enter)");

            _searchPrevBtn = CreateMiniSearchButton("↑", 24);
            _searchPrevBtn.Click += delegate { NavigateSearchMatch(-1); };
            _toolTip.SetToolTip(_searchPrevBtn, "上一个 (Shift+Enter)");

            _searchScopeBtn = new Label
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                Text = "当前页",
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(6, 3, 6, 3),
                Cursor = Cursors.Hand,
                Font = new Font("Microsoft YaHei UI", 8.2f)
            };
            _searchScopeBtn.Click += delegate
            {
                _searchAllNotes = !_searchAllNotes;
                UpdateSearchScopeVisual();
                RefreshSearch(true);
                _searchBox.Focus();
            };
            _toolTip.SetToolTip(_searchScopeBtn, "点击切换「当前页 / 全部便签」搜索");

            _searchCountLabel = new Label
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                Text = "",
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(4, 4, 6, 0),
                Font = new Font("Segoe UI", 8.2f)
            };

            _searchBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 9.0f)
            };
            _searchBox.TextChanged += delegate { RefreshSearch(true); };
            _searchBox.KeyDown += OnSearchBoxKeyDown;

            _searchBar.Controls.Add(_searchBox);
            _searchBar.Controls.Add(_searchCountLabel);
            _searchBar.Controls.Add(_searchScopeBtn);
            _searchBar.Controls.Add(_searchPrevBtn);
            _searchBar.Controls.Add(_searchNextBtn);
            _searchBar.Controls.Add(_searchCloseBtn);

            // Footer
            _footerPanel = new ResizePassThroughPanel
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                Padding = new Padding(14, 0, 22, 6),
                ShouldPassThrough = IsInResizeZone
            };
            _footerPanel.Paint += OnFooterPaint;

            _statusLabel = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 4, 0, 0),
                Font = new Font("Microsoft YaHei UI", 8.2f)
            };

            _clipboardBadge = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                Text = "+ 贴入剪贴板",
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 4, 0, 0),
                Cursor = Cursors.Hand,
                Visible = false,
                Font = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Bold)
            };
            _clipboardBadge.Click += delegate { PasteClipboardQuick(); };

            _updateBadge = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 4, 0, 0),
                Cursor = Cursors.Hand,
                Visible = false,
                Font = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Bold)
            };
            _updateBadge.Click += delegate
            {
                if (_pendingUpdate != null) ShowUpdateDialog(_pendingUpdate);
            };
            _toolTip.SetToolTip(_updateBadge, "点击查看并一键更新到最新版本");

            _hotkeyLabel = new Label
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 4, 2, 0),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.2f)
            };
            _hotkeyLabel.Click += delegate { OpenHotkeySettings(); };
            _toolTip.SetToolTip(_hotkeyLabel, "点击修改全局呼出快捷键");

            _footerPanel.Controls.Add(_updateBadge);
            _footerPanel.Controls.Add(_clipboardBadge);
            _footerPanel.Controls.Add(_statusLabel);
            _footerPanel.Controls.Add(_hotkeyLabel);

            // Editor container (leaves comfortable outer margins for effortless edge resizing)
            _editorContainer = new ResizePassThroughPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 10, 10, 8),
                AllowDrop = true,
                ShouldPassThrough = IsInResizeZone
            };
            _editorContainer.DragEnter += OnFilesDragEnter;
            _editorContainer.DragDrop += OnFilesDragDrop;

            _editor = new NoteRichEditor
            {
                Dock = DockStyle.Fill,
                AllowDrop = true,
                Font = CreateEditorFont(_config.FontSize)
            };
            _editor.TextChanged += OnEditorTextChanged;
            _editor.MouseWheel += OnEditorMouseWheel;
            _editor.MouseMove += OnEditorMouseMove;
            _editor.MouseUp += OnEditorMouseUp;
            _editor.MouseDoubleClick += OnEditorDoubleClick;
            _editor.KeyUp += OnEditorKeyUp;
            _editor.DragEnter += OnFilesDragEnter;
            _editor.DragDrop += OnFilesDragDrop;

            _editorContainer.Controls.Add(_editor);

            Controls.Add(_editorContainer);
            Controls.Add(_searchBar);
            Controls.Add(_headerPanel);
            Controls.Add(_footerPanel);
        }

        private Button CreateMiniSearchButton(string text, int width)
        {
            Button btn = new Button
            {
                Dock = DockStyle.Right,
                Text = text,
                Width = width,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TabStop = false,
                Font = new Font("Segoe UI", 8.5f)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private static Font CreateEditorFont(float size)
        {
            return new Font("Microsoft YaHei UI", size, FontStyle.Regular);
        }

        private void InitTray()
        {
            _generatedIcon = CreateAppIcon();
            Icon = _generatedIcon;

            _appMenu = new ContextMenuStrip();
            _appMenu.ShowImageMargin = true;

            _miShowHide = new ToolStripMenuItem("显示 / 隐藏", null, delegate { ToggleVisibility(); });
            ToolStripMenuItem miNewTab = new ToolStripMenuItem("新建便签页 (Ctrl+T)", null, delegate { ShowAndFocus(); AddNewTab(); });
            ToolStripMenuItem miCopyAll = new ToolStripMenuItem("一键复制当前便签 (Ctrl+Shift+C)", null, delegate { CopyActiveNoteToClipboard(); });
            ToolStripMenuItem miPasteClip = new ToolStripMenuItem("贴入剪贴板内容 (Ctrl+Shift+V)", null, delegate { ShowAndFocus(); PasteClipboardQuick(); });
            ToolStripMenuItem miSearchAll = new ToolStripMenuItem("全局搜索便签 (Ctrl+Shift+F)", null, delegate { ShowAndFocus(); OpenSearchBar(true); });
            ToolStripMenuItem miToggleTodo = new ToolStripMenuItem("插入 / 切换待办 (Ctrl+L)", null, delegate { ShowAndFocus(); ToggleTodoAtSelection(); });
            ToolStripMenuItem miInsertTime = new ToolStripMenuItem("插入时间戳 (Ctrl+Shift+D)", null, delegate { ShowAndFocus(); InsertTimestamp(); });

            _miTopMost = new ToolStripMenuItem("窗口置顶", null, delegate { ToggleTopMost(); });
            _miAutoHide = new ToolStripMenuItem("点击外部自动隐藏", null, delegate { ToggleAutoHide(); });
            _miDarkMode = new ToolStripMenuItem("深色主题", null, delegate { ToggleDarkMode(); });

            ToolStripMenuItem miOpacity = new ToolStripMenuItem("窗口透明度");
            double[] opacities = new double[] { 1.0, 0.95, 0.88, 0.80 };
            foreach (double op in opacities)
            {
                double val = op;
                ToolStripMenuItem item = new ToolStripMenuItem(string.Format("{0}%", (int)Math.Round(val * 100)), null, delegate
                {
                    _config.Opacity = val;
                    Opacity = val;
                    foreach (DetachedNoteForm df in _detachedForms.Values)
                    {
                        if (!df.IsDisposed) df.Opacity = val;
                    }
                    _config.Save();
                });
                item.Tag = val;
                miOpacity.DropDownItems.Add(item);
            }
            miOpacity.DropDownOpening += delegate
            {
                foreach (ToolStripItem sub in miOpacity.DropDownItems)
                {
                    ToolStripMenuItem m = sub as ToolStripMenuItem;
                    if (m != null && m.Tag is double)
                    {
                        m.Checked = Math.Abs((double)m.Tag - _config.Opacity) < 0.02;
                    }
                }
            };

            ToolStripMenuItem miHotkey = new ToolStripMenuItem("设置全局快捷键...", null, delegate { OpenHotkeySettings(); });
            _miAutoStart = new ToolStripMenuItem("开机自动启动", null, delegate { ToggleAutoStart(); });

            ToolStripMenuItem miOpenFolder = new ToolStripMenuItem("打开笔记文件夹", null, delegate { OpenNotesFolder(); });
            ToolStripMenuItem miChangeFolder = new ToolStripMenuItem("更改笔记存放路径...", null, delegate { ChangeNotesFolder(); });
            ToolStripMenuItem miCheckUpdate = new ToolStripMenuItem("检查更新 (" + UpdateChecker.CurrentVersionDisplay + ")", null, delegate { CheckForUpdates(true); });
            _miAutoUpdate = new ToolStripMenuItem("自动检查更新", null, delegate { ToggleAutoUpdate(); });
            ToolStripMenuItem miUninstall = new ToolStripMenuItem("卸载瞬笺...", null, delegate { PromptAndUninstall(); });
            ToolStripMenuItem miExit = new ToolStripMenuItem("退出瞬笺", null, delegate { ExitApplication(); });

            _appMenu.Items.Add(_miShowHide);
            _appMenu.Items.Add(miNewTab);
            _appMenu.Items.Add(miCopyAll);
            _appMenu.Items.Add(miPasteClip);
            _appMenu.Items.Add(miSearchAll);
            _appMenu.Items.Add(miToggleTodo);
            _appMenu.Items.Add(miInsertTime);
            _appMenu.Items.Add(new ToolStripSeparator());
            _appMenu.Items.Add(_miTopMost);
            _appMenu.Items.Add(_miAutoHide);
            _appMenu.Items.Add(_miDarkMode);
            _appMenu.Items.Add(miOpacity);
            _appMenu.Items.Add(miHotkey);
            _appMenu.Items.Add(_miAutoStart);
            _appMenu.Items.Add(_miAutoUpdate);
            _appMenu.Items.Add(new ToolStripSeparator());
            _appMenu.Items.Add(miOpenFolder);
            _appMenu.Items.Add(miChangeFolder);
            _appMenu.Items.Add(miCheckUpdate);
            _appMenu.Items.Add(new ToolStripSeparator());
            _appMenu.Items.Add(miUninstall);
            _appMenu.Items.Add(miExit);
            _appMenu.Opening += delegate { SyncMenuStates(); };

            _trayIcon = new NotifyIcon
            {
                Icon = _generatedIcon,
                Text = "瞬笺 BlinkNote (" + _config.GetHotkeyDisplayString() + ")",
                Visible = true,
                ContextMenuStrip = _appMenu
            };
            _trayIcon.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    ToggleVisibility();
                }
            };
        }

        private void InitTimers()
        {
            _saveTimer = new Timer { Interval = 320 };
            _saveTimer.Tick += delegate
            {
                _saveTimer.Stop();
                SaveActiveNoteNow();
            };

            _updateTimer = new Timer { Interval = 4000 };
            _updateTimer.Tick += delegate
            {
                _updateTimer.Stop();
                if (_config.AutoCheckUpdate)
                {
                    long nowTicks = DateTime.UtcNow.Ticks;
                    TimeSpan elapsed = new TimeSpan(Math.Max(0, nowTicks - _config.LastUpdateCheckUtc));
                    if (_config.LastUpdateCheckUtc == 0 || elapsed.TotalHours >= 12.0)
                    {
                        CheckForUpdates(false);
                    }
                }
            };
            _updateTimer.Start();

            _blurWatchTimer = new Timer { Interval = 150 };
            _blurWatchTimer.Tick += OnBlurWatchTick;

            _toastTimer = new Timer { Interval = 1800 };
            _toastTimer.Tick += delegate
            {
                _toastTimer.Stop();
                _toastMessage = null;
                UpdateStatusText();
            };
        }

        private void OnBlurWatchTick(object sender, EventArgs e)
        {
            if (!Visible || !_config.AutoHideOnBlur || _modalOpen)
            {
                _blurWatchTimer.Stop();
                return;
            }
            if (_appMenu != null && _appMenu.Visible)
            {
                return;
            }
            if (unchecked(Environment.TickCount - _shownAtTick) < 300)
            {
                return;
            }

            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == Handle)
            {
                return;
            }

            uint fgPid;
            NativeMethods.GetWindowThreadProcessId(fg, out fgPid);
            if (fgPid != _currentPid)
            {
                HideToTray();
            }
        }

        private void BeginModal()
        {
            _modalOpen = true;
            if (_blurWatchTimer != null) _blurWatchTimer.Stop();
            TopMost = false;
        }

        private void EndModal()
        {
            _modalOpen = false;
            if (!IsDisposed)
            {
                TopMost = _config.TopMost;
                if (Visible && !_uninstalling)
                {
                    _shownAtTick = Environment.TickCount;
                    NativeMethods.ForceForeground(Handle);
                    Activate();
                    _editor.Focus();
                    SyncBlurWatchTimer();
                }
            }
        }

        private void SyncBlurWatchTimer()
        {
            if (_blurWatchTimer == null) return;
            if (Visible && _config.AutoHideOnBlur && !_modalOpen)
            {
                _blurWatchTimer.Start();
            }
            else
            {
                _blurWatchTimer.Stop();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyWin11WindowStyle(Handle, _config.DarkMode, _theme.DwmBorderColorRef);
            NativeMethods.ApplyControlTheme(_editor.Handle, _config.DarkMode);
            RegisterGlobalHotkey(false);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_startSilent)
            {
                Hide();
                Opacity = _config.Opacity;
            }
            else
            {
                _shownAtTick = Environment.TickCount;
                FocusEditorEnd();
                RefreshClipboardHint();
                SyncBlurWatchTimer();
                if (!_config.FirstRunNotified)
                {
                    BeginInvoke(new Action(MaybeShowFirstRunPrompt));
                }
            }
        }

        private void MaybeShowFirstRunPrompt()
        {
            if (_config.FirstRunNotified) return;

            BeginModal();
            try
            {
                using (FirstRunDialog dlg = new FirstRunDialog(_store.NotesDir, _config.GetHotkeyDisplayString(), _config.DarkMode))
                {
                    dlg.ShowDialog(this);
                    if (dlg.PathChanged && !string.IsNullOrWhiteSpace(dlg.SelectedNotesDir))
                    {
                        ApplyNewNotesFolder(dlg.SelectedNotesDir, true);
                    }
                }
                _config.FirstRunNotified = true;
                _config.Save();
            }
            finally
            {
                EndModal();
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            SaveActiveNoteNow();
            if (_config.AutoHideOnBlur && !_modalOpen && Visible && !_appMenu.Visible)
            {
                if (unchecked(Environment.TickCount - _shownAtTick) >= 250)
                {
                    IntPtr fg = NativeMethods.GetForegroundWindow();
                    uint fgPid = 0;
                    if (fg != IntPtr.Zero) NativeMethods.GetWindowThreadProcessId(fg, out fgPid);
                    if (fgPid != _currentPid)
                    {
                        HideToTray();
                    }
                }
            }
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            SaveWindowBounds();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }

            if (!_uninstalling)
            {
                CloseAllDetachedForms(true);
                SaveActiveNoteNow();
                if (_activeNote != null) _store.ReconcileNoteImages(_activeNote);
                SaveWindowBounds();
            }
            else
            {
                CloseAllDetachedForms(false);
                if (_saveTimer != null) _saveTimer.Stop();
            }
            UnregisterGlobalHotkey();
            SystemEvents.SessionEnding -= OnSessionEnding;

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_generatedIcon != null)
            {
                _generatedIcon.Dispose();
                _generatedIcon = null;
            }
            base.OnFormClosing(e);
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            SaveActiveNoteNow();
            SaveWindowBounds();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                ToggleVisibility();
                return;
            }

            if (_activateMsg != 0 && (uint)m.Msg == _activateMsg)
            {
                ShowAndFocus();
                return;
            }

            if (m.Msg == NativeMethods.WM_NCHITTEST)
            {
                long lp = m.LParam.ToInt64();
                int sx = (short)(lp & 0xFFFF);
                int sy = (short)((lp >> 16) & 0xFFFF);
                Point pt = PointToClient(new Point(sx, sy));
                int hit = HitTestResize(pt);
                if (hit != NativeMethods.HTCLIENT)
                {
                    m.Result = (IntPtr)hit;
                    return;
                }
            }

            base.WndProc(ref m);
        }

        private bool IsInResizeZone(Point formPt)
        {
            return HitTestResize(formPt) != NativeMethods.HTCLIENT;
        }

        private int HitTestResize(Point pt)
        {
            int w = ClientSize.Width;
            int h = ClientSize.Height;

            if (pt.X >= w - ResizeGripZone && pt.Y >= h - ResizeGripZone) return NativeMethods.HTBOTTOMRIGHT;
            if (pt.X <= ResizeCorner && pt.Y <= ResizeCorner) return NativeMethods.HTTOPLEFT;
            if (pt.X >= w - ResizeCorner && pt.Y <= ResizeCorner) return NativeMethods.HTTOPRIGHT;
            if (pt.X <= ResizeCorner && pt.Y >= h - ResizeCorner) return NativeMethods.HTBOTTOMLEFT;

            if (pt.X <= ResizeEdge) return NativeMethods.HTLEFT;
            if (pt.X >= w - ResizeEdge) return NativeMethods.HTRIGHT;
            if (pt.Y <= ResizeEdge) return NativeMethods.HTTOP;
            if (pt.Y >= h - ResizeEdge) return NativeMethods.HTBOTTOM;

            return NativeMethods.HTCLIENT;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(_theme.Border, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        private void OnHeaderPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush br = new SolidBrush(_theme.Accent))
            {
                g.FillEllipse(br, 10, (_headerPanel.Height - 8) / 2, 8, 8);
            }
            using (Pen pen = new Pen(_theme.Border, 1f))
            {
                g.DrawLine(pen, 0, _headerPanel.Height - 1, _headerPanel.Width, _headerPanel.Height - 1);
            }
        }

        private void OnFooterPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(_theme.Border, 1f))
            {
                g.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
            }

            Color dotColor = _isSaving ? _theme.SavingDot : _theme.SavedDot;
            using (SolidBrush br = new SolidBrush(dotColor))
            {
                g.FillEllipse(br, 12, (_footerPanel.Height - 6) / 2 - 1, 6, 6);
            }

            // Subtle bottom-right resize grip
            int rw = _footerPanel.Width;
            int rh = _footerPanel.Height;
            using (Pen gripPen = new Pen(Color.FromArgb(145, _theme.TextMuted), 1.3f))
            {
                gripPen.StartCap = LineCap.Round;
                gripPen.EndCap = LineCap.Round;
                g.DrawLine(gripPen, rw - 5, rh - 9, rw - 9, rh - 5);
                g.DrawLine(gripPen, rw - 5, rh - 14, rw - 14, rh - 5);
            }
        }

        private void OnHeaderMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Clicks == 1)
            {
                Point cur = Cursor.Position;
                IntPtr lParam = (IntPtr)(((cur.Y & 0xFFFF) << 16) | (cur.X & 0xFFFF));
                NativeMethods.ReleaseCapture();
                NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, (IntPtr)NativeMethods.HTCAPTION, lParam);
            }
        }

        private List<NoteItem> GetDockedNotes()
        {
            List<NoteItem> list = new List<NoteItem>();
            foreach (NoteItem item in _store.Notes)
            {
                if (!_detachedForms.ContainsKey(item.Id))
                {
                    list.Add(item);
                }
            }
            return list;
        }

        private void SelectInitialNote()
        {
            List<NoteItem> docked = GetDockedNotes();
            if (docked.Count == 0)
            {
                NoteItem created = _store.CreateNote("随手记");
                docked.Add(created);
            }

            NoteItem found = null;
            if (!string.IsNullOrEmpty(_config.ActiveNoteId))
            {
                foreach (NoteItem item in docked)
                {
                    if (item.Id == _config.ActiveNoteId)
                    {
                        found = item;
                        break;
                    }
                }
            }
            SelectNote(found ?? docked[0]);
        }

        private void SelectNote(NoteItem note)
        {
            if (note == null) return;
            DetachedNoteForm detached;
            if (_detachedForms.TryGetValue(note.Id, out detached) && !detached.IsDisposed)
            {
                detached.BringToFront();
                NativeMethods.ForceForeground(detached.Handle);
                detached.Activate();
                return;
            }

            SaveActiveNoteNow();
            if (_activeNote != null && _activeNote != note)
            {
                _store.ReconcileNoteImages(_activeNote);
            }

            _activeNote = note;
            _config.ActiveNoteId = note.Id;

            _suppressTextChanged = true;
            _editor.LoadNoteContent(note, _store, _theme.TextPrimary, _editor.Font);
            _suppressTextChanged = false;

            RebuildTabs();
            UpdateStatusText();
            _config.Save();
        }

        private void RebuildTabs()
        {
            _tabsHost.SuspendLayout();
            _tabsHost.Controls.Clear();

            int x = 16;
            int maxWidth = Math.Max(120, _tabsHost.Width - 36);
            List<NoteItem> dockedNotes = GetDockedNotes();

            foreach (NoteItem note in dockedNotes)
            {
                NoteItem item = note;
                bool isActive = item == _activeNote;

                Label tab = new Label
                {
                    Text = item.Title,
                    AutoSize = false,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Microsoft YaHei UI", 8.8f, isActive ? FontStyle.Bold : FontStyle.Regular),
                    ForeColor = isActive ? _theme.TextPrimary : _theme.TextMuted,
                    BackColor = isActive ? _theme.TabActiveBg : Color.Transparent,
                    Cursor = Cursors.Hand,
                    Height = 24,
                    Location = new Point(x, 2)
                };
                if (isActive)
                {
                    tab.Paint += delegate(object s, PaintEventArgs pe)
                    {
                        using (SolidBrush br = new SolidBrush(_theme.Accent))
                        {
                            pe.Graphics.FillRectangle(br, 6, tab.Height - 2, tab.Width - 12, 2);
                        }
                    };
                }

                Size measured = TextRenderer.MeasureText(item.Title, tab.Font);
                int w = Math.Min(110, Math.Max(46, measured.Width + 16));
                if (x + w > maxWidth && _tabsHost.Controls.Count > 0)
                {
                    break;
                }
                tab.Width = w;
                tab.Tag = item;

                bool draggingCandidate = false;
                bool detachedOnDrag = false;
                Point pressScreenPt = Point.Empty;

                tab.MouseEnter += delegate
                {
                    if (item != _activeNote) tab.BackColor = _theme.TabHoverBg;
                };
                tab.MouseLeave += delegate
                {
                    if (item != _activeNote) tab.BackColor = Color.Transparent;
                };
                tab.MouseDown += delegate(object s, MouseEventArgs e)
                {
                    if (e.Button == MouseButtons.Left && e.Clicks == 1)
                    {
                        draggingCandidate = true;
                        detachedOnDrag = false;
                        pressScreenPt = Cursor.Position;
                    }
                };
                tab.MouseMove += delegate(object s, MouseEventArgs e)
                {
                    if (!draggingCandidate || detachedOnDrag || (e.Button & MouseButtons.Left) == 0) return;
                    Point cur = Cursor.Position;
                    int dy = Math.Abs(cur.Y - pressScreenPt.Y);
                    Rectangle headerScreen = _headerPanel.RectangleToScreen(_headerPanel.ClientRectangle);
                    bool pulledOut = dy >= 26
                        || cur.Y < headerScreen.Top - 14
                        || cur.Y > headerScreen.Bottom + 14
                        || cur.X < headerScreen.Left - 24
                        || cur.X > headerScreen.Right + 24;

                    if (pulledOut)
                    {
                        draggingCandidate = false;
                        detachedOnDrag = true;
                        tab.Capture = false;
                        if (GetDockedNotes().Count <= 1)
                        {
                            ShowToast("需至少 2 个标签页才可拆出独立窗口（Ctrl+T 新建）");
                            return;
                        }
                        DetachNoteTab(item, true);
                    }
                };
                tab.MouseUp += delegate(object s, MouseEventArgs e)
                {
                    draggingCandidate = false;
                };
                tab.MouseClick += delegate(object s, MouseEventArgs e)
                {
                    if (detachedOnDrag) return;
                    if (e.Button == MouseButtons.Left)
                    {
                        SelectNote(item);
                        _editor.Focus();
                    }
                    else if (e.Button == MouseButtons.Middle)
                    {
                        CloseNoteTab(item);
                    }
                    else if (e.Button == MouseButtons.Right)
                    {
                        ShowTabContextMenu(item, tab, e.Location);
                    }
                };
                tab.DoubleClick += delegate { RenameNoteTab(item); };
                _toolTip.SetToolTip(
                    tab,
                    string.Format("{0}\r\n创建：{1:yyyy-MM-dd HH:mm}\r\n更新：{2:yyyy-MM-dd HH:mm}\r\n提示：向下拖出可独立成窗", item.Title, item.CreatedAt, item.UpdatedAt));

                _tabsHost.Controls.Add(tab);
                x += w + 4;
            }

            _addTabBtn.Location = new Point(x, 1);
            _addTabBtn.Palette = _theme;
            _tabsHost.Controls.Add(_addTabBtn);
            _tabsHost.ResumeLayout();
        }

        private void DetachNoteTab(NoteItem item, bool beginDragImmediately)
        {
            if (item == null || _detachedForms.ContainsKey(item.Id)) return;
            if (GetDockedNotes().Count <= 1)
            {
                ShowToast("需至少 2 个标签页才可拆出独立窗口（Ctrl+T 新建）");
                return;
            }

            if (item == _activeNote)
            {
                SaveActiveNoteNow();
                _store.ReconcileNoteImages(_activeNote);
            }

            _shownAtTick = Environment.TickCount;

            Point cur = Cursor.Position;
            Point initLoc;
            if (beginDragImmediately)
            {
                initLoc = new Point(cur.X - 110, Math.Max(cur.Y - 18, Top + _headerPanel.Height + 16));
            }
            else
            {
                // Place side-by-side next to MainForm like two independent browser windows
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                int rightX = Right + 14;
                int leftX = Left - 380 - 14;
                int targetX = (rightX + 380 <= wa.Right) ? rightX : (leftX >= wa.Left ? leftX : Left + 40);
                initLoc = new Point(targetX, Top);
            }

            DetachedNoteForm detached = new DetachedNoteForm(this, item, _store, _config, initLoc);
            _detachedForms[item.Id] = detached;

            if (item == _activeNote)
            {
                List<NoteItem> remaining = GetDockedNotes();
                _activeNote = null;
                if (remaining.Count > 0)
                {
                    SelectNote(remaining[0]);
                }
            }
            else
            {
                RebuildTabs();
            }

            detached.Show();
            NativeMethods.ForceForeground(detached.Handle);
            detached.Activate();
            if (beginDragImmediately)
            {
                detached.BeginImmediateDrag();
            }
        }

        public bool IsPointInDockZone(Point screenCursor)
        {
            if (!Visible || WindowState == FormWindowState.Minimized) return false;
            Rectangle headerZone = new Rectangle(Left - 12, Top - 12, Width + 24, _headerPanel.Height + 20);
            return headerZone.Contains(screenCursor);
        }

        public void SetDockDropHighlight(bool active)
        {
            if (_dockHighlightActive == active || _dockDropBanner == null) return;
            _dockHighlightActive = active;
            _dockDropBanner.BackColor = _theme.Accent;
            _dockDropBanner.Visible = active;
            if (active) _dockDropBanner.BringToFront();
        }

        public void DockBackDetachedNote(DetachedNoteForm form)
        {
            if (form == null || form.Note == null) return;
            _detachedForms.Remove(form.Note.Id);
            SetDockDropHighlight(false);
            if (!IsDisposed && !_uninstalling)
            {
                if (!Visible) Show();
                SelectNote(form.Note);
                NativeMethods.ForceForeground(Handle);
                Activate();
                _editor.Focus();
                ShowToast("便签「" + form.Note.Title + "」已归位");
            }
        }

        public void AdjustFontSizeFromChild(float delta)
        {
            AdjustFontSize(delta);
        }

        private void CloseAllDetachedForms(bool saveFirst)
        {
            List<DetachedNoteForm> list = new List<DetachedNoteForm>(_detachedForms.Values);
            _detachedForms.Clear();
            foreach (DetachedNoteForm df in list)
            {
                if (df != null && !df.IsDisposed)
                {
                    if (saveFirst) df.ForceCloseForExit();
                    else
                    {
                        try { df.Close(); } catch { }
                    }
                }
            }
        }

        private void ShowTabContextMenu(NoteItem item, Control anchor, Point loc)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem detachItem = new ToolStripMenuItem("拖出为独立窗口", null, delegate { DetachNoteTab(item, false); });
            detachItem.Enabled = GetDockedNotes().Count > 1;
            menu.Items.Add(detachItem);
            menu.Items.Add("重命名", null, delegate { RenameNoteTab(item); });
            menu.Items.Add("清空内容", null, delegate
            {
                if (item == _activeNote)
                {
                    _editor.Clear();
                }
                else
                {
                    item.Content = "";
                    item.Dirty = true;
                    _store.SaveNote(item);
                }
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("删除此便签", null, delegate { CloseNoteTab(item); });
            menu.Show(anchor, loc);
        }

        private void AddNewTab()
        {
            NoteItem created = _store.CreateNote("便签 " + (_store.Notes.Count + 1));
            SelectNote(created);
            _editor.Focus();
        }

        private void RenameNoteTab(NoteItem item)
        {
            if (item == null) return;
            BeginModal();
            try
            {
                using (RenameTabDialog dlg = new RenameTabDialog(item.Title, _config.DarkMode))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && dlg.NewTitle.Length > 0)
                    {
                        _store.RenameNote(item, dlg.NewTitle);
                        RebuildTabs();
                    }
                }
            }
            finally
            {
                EndModal();
            }
        }

        private void CloseNoteTab(NoteItem item)
        {
            if (item == null) return;
            if (item == _activeNote)
            {
                SaveActiveNoteNow();
            }

            if (!string.IsNullOrWhiteSpace(item.Content) || item.ImageFiles.Count > 0)
            {
                BeginModal();
                DialogResult res;
                try
                {
                    string extra = item.ImageFiles.Count > 0
                        ? string.Format("（含 {0} 张暂存图片）", item.ImageFiles.Count)
                        : "";
                    res = MessageBox.Show(
                        this,
                        "便签「" + item.Title + "」里还有内容" + extra + "，确定删除吗？",
                        "删除便签",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);
                }
                finally
                {
                    EndModal();
                }
                if (res != DialogResult.Yes) return;
            }

            List<NoteItem> dockedBefore = GetDockedNotes();
            int idx = dockedBefore.IndexOf(item);
            _store.DeleteNote(item);
            List<NoteItem> dockedAfter = GetDockedNotes();
            if (dockedAfter.Count == 0)
            {
                dockedAfter.Add(_store.CreateNote("随手记"));
            }
            int nextIdx = Math.Max(0, Math.Min(idx, dockedAfter.Count - 1));
            _activeNote = null;
            SelectNote(dockedAfter[nextIdx]);
            _editor.Focus();
        }

        private void SwitchTabRelative(int delta)
        {
            List<NoteItem> docked = GetDockedNotes();
            if (docked.Count <= 1 || _activeNote == null) return;
            int idx = docked.IndexOf(_activeNote);
            if (idx < 0) idx = 0;
            int next = (idx + delta + docked.Count) % docked.Count;
            SelectNote(docked[next]);
        }

        private void OnEditorTextChanged(object sender, EventArgs e)
        {
            if (_suppressTextChanged || _editor.IsInternalUpdating || _activeNote == null) return;

            _activeNote.Dirty = true;
            _isSaving = true;
            UpdateStatusText();
            _footerPanel.Invalidate();

            _saveTimer.Stop();
            _saveTimer.Start();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                if (_searchBar != null && _searchBar.Visible)
                {
                    CloseSearchBar();
                    return true;
                }
                HideToTray();
                return true;
            }

            if (keyData == (Keys.Control | Keys.F))
            {
                OpenSearchBar(false);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.F))
            {
                OpenSearchBar(true);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.C))
            {
                CopyActiveNoteToClipboard();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.V))
            {
                PasteClipboardQuick();
                return true;
            }

            // Let search box handle its own editing keys (Ctrl+A, Enter, Backspace, etc.)
            if (_searchBox != null && _searchBox.Focused)
            {
                return base.ProcessCmdKey(ref msg, keyData);
            }

            if (keyData == (Keys.Control | Keys.V) && _editor.Focused)
            {
                if (TryPasteImageFromClipboard())
                {
                    return true;
                }
                try
                {
                    if (Clipboard.ContainsText())
                    {
                        _editor.PastePlainText(Clipboard.GetText(), _theme.TextPrimary, _editor.Font);
                        return true;
                    }
                }
                catch
                {
                }
            }

            if (keyData == Keys.Enter && _editor.Focused && _editor.SelectionLength == 0)
            {
                string nextText;
                int nextCaret;
                if (EditorHelpers.HandleTodoEnter(_editor.Text, _editor.SelectionStart, out nextText, out nextCaret))
                {
                    int delta = nextText.Length - _editor.Text.Length;
                    if (delta > 0)
                    {
                        string inserted = nextText.Substring(_editor.SelectionStart, delta).Replace("\r\n", "\n");
                        _editor.PastePlainText(inserted, _theme.TextPrimary, _editor.Font);
                    }
                    else
                    {
                        int lineStart = _editor.SelectionStart;
                        while (lineStart > 0 && _editor.Text[lineStart - 1] != '\n') lineStart--;
                        _editor.Select(lineStart, _editor.SelectionStart - lineStart);
                        _editor.SelectedText = "";
                    }
                    _editor.ScrollToCaret();
                    return true;
                }
            }

            if (keyData == (Keys.Control | Keys.L))
            {
                ToggleTodoAtSelection();
                return true;
            }
            if (keyData == (Keys.Control | Keys.A))
            {
                _editor.SelectAll();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Back))
            {
                DeletePreviousWord();
                return true;
            }
            if (keyData == (Keys.Control | Keys.S))
            {
                SaveActiveNoteNow();
                return true;
            }
            if (keyData == (Keys.Control | Keys.T))
            {
                AddNewTab();
                return true;
            }
            if (keyData == (Keys.Control | Keys.W))
            {
                CloseNoteTab(_activeNote);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Tab))
            {
                SwitchTabRelative(1);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab))
            {
                SwitchTabRelative(-1);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.D))
            {
                InsertTimestamp();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Oemplus) || keyData == (Keys.Control | Keys.Add))
            {
                AdjustFontSize(1f);
                return true;
            }
            if (keyData == (Keys.Control | Keys.OemMinus) || keyData == (Keys.Control | Keys.Subtract))
            {
                AdjustFontSize(-1f);
                return true;
            }
            if (keyData == (Keys.Control | Keys.D0) || keyData == (Keys.Control | Keys.NumPad0))
            {
                SetFontSize(11.0f);
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void OnEditorMouseWheel(object sender, MouseEventArgs e)
        {
            if ((ModifierKeys & Keys.Control) != 0)
            {
                AdjustFontSize(e.Delta > 0 ? 1f : -1f);
            }
        }

        private void DeletePreviousWord()
        {
            int pos = _editor.SelectionStart;
            if (_editor.SelectionLength > 0)
            {
                _editor.SelectedText = "";
                return;
            }
            if (pos <= 0) return;

            string text = _editor.Text;
            int i = pos - 1;
            while (i > 0 && char.IsWhiteSpace(text[i]) && text[i] != '\n') i--;
            while (i > 0 && !char.IsWhiteSpace(text[i - 1])) i--;
            _editor.SelectionStart = i;
            _editor.SelectionLength = pos - i;
            _editor.SelectedText = "";
        }

        private void InsertTimestamp()
        {
            string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            _editor.PastePlainText(stamp + " ", _theme.TextPrimary, _editor.Font);
            _editor.Focus();
        }

        private void AdjustFontSize(float delta)
        {
            SetFontSize(_config.FontSize + delta);
        }

        private void SetFontSize(float newSize)
        {
            float clamped = Math.Max(8.5f, Math.Min(24f, newSize));
            if (Math.Abs(clamped - _config.FontSize) < 0.05f) return;
            _config.FontSize = clamped;
            Font nextFont = CreateEditorFont(clamped);
            _editor.ApplyEditorColors(_theme.EditorBg, _theme.TextPrimary, nextFont);
            foreach (DetachedNoteForm df in _detachedForms.Values)
            {
                if (!df.IsDisposed) df.ApplyTheme();
            }
            _config.Save();
        }

        private void SaveActiveNoteNow()
        {
            _saveTimer.Stop();
            if (_activeNote != null && _activeNote.Dirty)
            {
                _activeNote.Content = _editor.SerializeToMarkdownText();
                _store.SaveNote(_activeNote);
            }
            _store.SaveAllDirty();
            _isSaving = false;
            UpdateStatusText();
            if (_footerPanel != null) _footerPanel.Invalidate();
        }

        private void UpdateStatusText()
        {
            if (_statusLabel == null || _editor == null) return;
            if (!string.IsNullOrEmpty(_toastMessage))
            {
                _statusLabel.Text = _toastMessage;
                return;
            }

            string text = _editor.Text ?? "";
            int chars = text.Replace("\r", "").Replace("\n", "").Length;
            string state = _isSaving ? "保存中..." : "已保存";
            string imgPart = (_activeNote != null && _activeNote.ImageFiles.Count > 0)
                ? string.Format(" · {0} 图", _activeNote.ImageFiles.Count)
                : "";
            string timePart = _activeNote != null ? (" · " + EditorHelpers.FormatShortTime(_activeNote.UpdatedAt)) : "";
            _statusLabel.Text = string.Format("{0} · {1} 字{2}{3}", state, chars, imgPart, timePart);
            _hotkeyLabel.Text = _config.GetHotkeyDisplayString() + " 呼出";
            if (_toolTip != null && _store != null)
            {
                string tip = "笔记保存目录：" + _store.NotesDir;
                if (_activeNote != null)
                {
                    tip = string.Format(
                        "创建：{0:yyyy-MM-dd HH:mm}\r\n更新：{1:yyyy-MM-dd HH:mm}\r\n目录：{2}",
                        _activeNote.CreatedAt,
                        _activeNote.UpdatedAt,
                        _store.NotesDir);
                }
                _toolTip.SetToolTip(_statusLabel, tip);
            }
        }

        private void ShowToast(string message)
        {
            _toastMessage = message;
            if (_statusLabel != null) _statusLabel.Text = message;
            if (_toastTimer != null)
            {
                _toastTimer.Stop();
                _toastTimer.Start();
            }
        }

        private void CopyActiveNoteToClipboard()
        {
            string text = _editor != null ? _editor.GetPlainTextWithoutImages() : "";
            if (text.Length == 0)
            {
                ShowToast("当前便签无文本内容");
                return;
            }
            try
            {
                Clipboard.SetText(text);
                _lastHandledClipboardText = text.Trim();
                _lastHandledClipboardSeq = NativeMethods.GetClipboardSequenceNumber();
                if (_clipboardBadge != null) _clipboardBadge.Visible = false;
                ShowToast("已复制文本内容");
            }
            catch
            {
                ShowToast("复制失败，请重试");
            }
        }

        private void RefreshClipboardHint()
        {
            if (_clipboardBadge == null) return;
            try
            {
                uint seq = NativeMethods.GetClipboardSequenceNumber();

                if (Clipboard.ContainsImage())
                {
                    if (seq != 0 && seq == _lastHandledClipboardSeq)
                    {
                        _clipboardBadge.Visible = false;
                        return;
                    }
                    _pendingClipboardText = null;
                    _clipboardBadge.Text = "+ 贴入截图";
                    _toolTip.SetToolTip(_clipboardBadge, "检测到剪贴板中有图片，点击或按 Ctrl+V 直接保存为本地 PNG");
                    _clipboardBadge.Visible = true;
                    return;
                }

                if (!Clipboard.ContainsText())
                {
                    _clipboardBadge.Visible = false;
                    return;
                }
                string clip = Clipboard.GetText();
                string trimmed = (clip ?? "").Trim();
                string currentTrimmed = (_editor != null ? (_editor.Text ?? "") : "").Trim();

                if (trimmed.Length == 0 || trimmed == _lastHandledClipboardText || trimmed == currentTrimmed)
                {
                    _clipboardBadge.Visible = false;
                    return;
                }

                _pendingClipboardText = clip;
                _clipboardBadge.Text = "+ 贴入剪贴板";
                string preview = trimmed.Replace("\r", " ").Replace("\n", " ");
                if (preview.Length > 60) preview = preview.Substring(0, 60) + "...";
                _toolTip.SetToolTip(_clipboardBadge, "点击或按 Ctrl+Shift+V 贴入：\r\n" + preview);
                _clipboardBadge.Visible = true;
            }
            catch
            {
                _clipboardBadge.Visible = false;
            }
        }

        private void PasteClipboardQuick()
        {
            if (TryPasteImageFromClipboard())
            {
                return;
            }

            string textToPaste = null;
            try
            {
                if (Clipboard.ContainsText())
                {
                    textToPaste = Clipboard.GetText();
                }
            }
            catch
            {
            }
            if (string.IsNullOrEmpty(textToPaste))
            {
                textToPaste = _pendingClipboardText;
            }
            if (string.IsNullOrEmpty(textToPaste))
            {
                ShowToast("剪贴板里没有文本或图片");
                return;
            }

            string current = _editor.Text ?? "";
            if (current.Length == 0)
            {
                _editor.PastePlainText(textToPaste, _theme.TextPrimary, _editor.Font);
            }
            else if (_editor.SelectionLength > 0 || _editor.SelectionStart < current.Length)
            {
                _editor.PastePlainText(textToPaste, _theme.TextPrimary, _editor.Font);
            }
            else
            {
                _editor.SelectionStart = _editor.TextLength;
                _editor.SelectionLength = 0;
                string sep = current.EndsWith("\n") ? "" : "\n";
                _editor.PastePlainText(sep + textToPaste, _theme.TextPrimary, _editor.Font);
            }

            _lastHandledClipboardText = textToPaste.Trim();
            _lastHandledClipboardSeq = NativeMethods.GetClipboardSequenceNumber();
            _pendingClipboardText = null;
            if (_clipboardBadge != null) _clipboardBadge.Visible = false;
            _editor.Focus();
            _editor.ScrollToCaret();
            ShowToast("已贴入剪贴板");
        }

        private bool TryPasteImageFromClipboard()
        {
            if (_activeNote == null) return false;
            try
            {
                if (Clipboard.ContainsImage())
                {
                    using (Image img = Clipboard.GetImage())
                    {
                        if (img != null)
                        {
                            string fn = _store.SaveImageForNote(_activeNote, img);
                            if (!string.IsNullOrEmpty(fn))
                            {
                                _editor.InsertInlineImageAtCaret(fn, _store.GetImagePath(fn), _theme.TextPrimary, _editor.Font);
                                _activeNote.Dirty = true;
                                SaveActiveNoteNow();
                                _lastHandledClipboardSeq = NativeMethods.GetClipboardSequenceNumber();
                                if (_clipboardBadge != null) _clipboardBadge.Visible = false;
                                ShowToast("已插入截图到便签");
                                return true;
                            }
                        }
                    }
                }
                else if (Clipboard.ContainsFileDropList())
                {
                    System.Collections.Specialized.StringCollection files = Clipboard.GetFileDropList();
                    int imported = ImportImageFiles(files);
                    if (imported > 0)
                    {
                        _lastHandledClipboardSeq = NativeMethods.GetClipboardSequenceNumber();
                        if (_clipboardBadge != null) _clipboardBadge.Visible = false;
                        ShowToast(string.Format("已插入 {0} 张图片", imported));
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        private int ImportImageFiles(System.Collections.IEnumerable paths)
        {
            if (_activeNote == null || paths == null) return 0;
            int count = 0;
            foreach (object obj in paths)
            {
                string path = obj as string;
                if (NoteStore.IsSupportedImageExtension(path))
                {
                    try
                    {
                        string fn = _store.ImportImageFileForNote(_activeNote, path);
                        if (!string.IsNullOrEmpty(fn))
                        {
                            _editor.InsertInlineImageAtCaret(fn, _store.GetImagePath(fn), _theme.TextPrimary, _editor.Font);
                            count++;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            if (count > 0)
            {
                _activeNote.Dirty = true;
                SaveActiveNoteNow();
            }
            return count;
        }

        private void OnFilesDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null)
                {
                    foreach (string f in files)
                    {
                        if (NoteStore.IsSupportedImageExtension(f))
                        {
                            e.Effect = DragDropEffects.Copy;
                            return;
                        }
                    }
                }
            }
            e.Effect = DragDropEffects.None;
        }

        private void OnFilesDragDrop(object sender, DragEventArgs e)
        {
            if (e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            int imported = ImportImageFiles(files);
            if (imported > 0)
            {
                ShowToast(string.Format("已拖入插入 {0} 张图片", imported));
            }
        }

        private void ShowInlineImageMenu(string fileName, int objIdx, Point loc)
        {
            string fullPath = _store.GetImagePath(fileName);
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("查看大图", null, delegate { OpenInlineImagePreview(fileName, objIdx); });
            menu.Items.Add("复制图片到剪贴板", null, delegate { CopyImageFileToClipboard(fullPath); });
            menu.Items.Add("用系统查看器打开", null, delegate
            {
                try { Process.Start(fullPath); } catch { }
            });
            menu.Items.Add("打开图片所在位置", null, delegate
            {
                try { Process.Start("explorer.exe", "/select,\"" + fullPath + "\""); } catch { }
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("删除此图片", null, delegate { DeleteInlineImage(fileName, objIdx); });
            menu.Show(_editor, loc);
        }

        private void CopyImageFileToClipboard(string fullPath)
        {
            try
            {
                using (Image img = NoteStore.LoadImageNoLock(fullPath))
                {
                    if (img != null)
                    {
                        Clipboard.SetImage(img);
                        _lastHandledClipboardSeq = NativeMethods.GetClipboardSequenceNumber();
                        if (_clipboardBadge != null) _clipboardBadge.Visible = false;
                        ShowToast("已复制图片到剪贴板");
                    }
                }
            }
            catch
            {
                ShowToast("复制图片失败");
            }
        }

        private void OpenInlineImagePreview(string fileName, int objIdx)
        {
            string fullPath = _store.GetImagePath(fileName);
            if (!File.Exists(fullPath)) return;
            BeginModal();
            try
            {
                using (ImagePreviewDialog dlg = new ImagePreviewDialog(fullPath, _config.DarkMode))
                {
                    dlg.ShowDialog(this);
                    if (dlg.CopiedToClipboard)
                    {
                        _lastHandledClipboardSeq = NativeMethods.GetClipboardSequenceNumber();
                        if (_clipboardBadge != null) _clipboardBadge.Visible = false;
                    }
                    if (dlg.DeleteRequested)
                    {
                        DeleteInlineImage(fileName, objIdx);
                    }
                }
            }
            finally
            {
                EndModal();
            }
        }

        private void DeleteInlineImage(string fileName, int objIdx)
        {
            if (_activeNote == null || string.IsNullOrEmpty(fileName)) return;
            _editor.RemoveInlineImageAt(objIdx);
            _store.DeleteImageFromNote(_activeNote, fileName);
            _activeNote.Dirty = true;
            SaveActiveNoteNow();
            ShowToast("已删除图片");
        }

        private void ToggleTodoAtSelection()
        {
            string txt = _editor.Text ?? "";
            int selStart = _editor.SelectionStart;
            int selEnd = selStart + _editor.SelectionLength;

            int lineStart = selStart;
            while (lineStart > 0 && txt[lineStart - 1] != '\n') lineStart--;
            int lineEnd = selEnd;
            if (selEnd > selStart && selEnd > 0 && txt[selEnd - 1] == '\n') lineEnd = selEnd - 1;
            else while (lineEnd < txt.Length && txt[lineEnd] != '\n') lineEnd++;

            string block = txt.Substring(lineStart, Math.Max(0, lineEnd - lineStart));
            int ns;
            int nl;
            string toggled = EditorHelpers.ToggleTodoLines(block, 0, block.Length, out ns, out nl).Replace("\r\n", "\n");
            _editor.Select(lineStart, Math.Max(0, lineEnd - lineStart));
            _editor.PastePlainText(toggled, _theme.TextPrimary, _editor.Font);
            _editor.Focus();
            _editor.ScrollToCaret();
        }

        private void OnEditorDoubleClick(object sender, MouseEventArgs e)
        {
            int objIdx;
            string fn = _editor.GetInlineImageAtPoint(e.Location, out objIdx);
            if (!string.IsNullOrEmpty(fn))
            {
                OpenInlineImagePreview(fn, objIdx);
            }
        }

        private void OnEditorMouseMove(object sender, MouseEventArgs e)
        {
            if ((ModifierKeys & Keys.Control) != 0)
            {
                int idx = _editor.GetCharIndexFromPosition(e.Location);
                string url = EditorHelpers.ExtractUrlAtIndex(_editor.Text, idx);
                _editor.Cursor = url != null ? Cursors.Hand : Cursors.IBeam;
            }
            else if (_editor.Cursor != Cursors.IBeam)
            {
                _editor.Cursor = Cursors.IBeam;
            }
        }

        private void OnEditorKeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ControlKey && _editor.Cursor != Cursors.IBeam)
            {
                _editor.Cursor = Cursors.IBeam;
            }
        }

        private void OnEditorMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                int objIdx;
                string fn = _editor.GetInlineImageAtPoint(e.Location, out objIdx);
                if (!string.IsNullOrEmpty(fn))
                {
                    ShowInlineImageMenu(fn, objIdx, e.Location);
                    return;
                }
            }
            else if (e.Button == MouseButtons.Left && (ModifierKeys & Keys.Control) != 0 && _editor.SelectionLength == 0)
            {
                int idx = _editor.GetCharIndexFromPosition(e.Location);
                string url = EditorHelpers.ExtractUrlAtIndex(_editor.Text, idx);
                if (!string.IsNullOrEmpty(url))
                {
                    try
                    {
                        Process.Start(url);
                        ShowToast("已在浏览器打开链接");
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void OpenSearchBar(bool allNotes)
        {
            _searchAllNotes = allNotes;
            UpdateSearchScopeVisual();
            _searchBar.Visible = true;
            _searchBtn.Active = true;
            _searchBtn.Invalidate();

            string selected = _editor.SelectedText ?? "";
            if (selected.Length > 0 && selected.Length <= 64 && selected.IndexOf('\n') < 0 && selected.IndexOf('\r') < 0)
            {
                _searchBox.Text = selected;
            }

            _searchBox.Focus();
            _searchBox.SelectAll();
            RefreshSearch(true);
        }

        private void CloseSearchBar()
        {
            _searchBar.Visible = false;
            _searchBtn.Active = false;
            _searchBtn.Invalidate();
            _searchMatches.Clear();
            _searchMatchIndex = -1;
            _editor.Focus();
        }

        private void UpdateSearchScopeVisual()
        {
            if (_searchScopeBtn == null) return;
            _searchScopeBtn.Text = _searchAllNotes ? "全部便签" : "当前页";
            _searchScopeBtn.ForeColor = _searchAllNotes ? _theme.Accent : _theme.TextMuted;
            _searchScopeBtn.BackColor = _searchAllNotes ? _theme.TabActiveBg : Color.Transparent;
        }

        private void OnSearchBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                NavigateSearchMatch(e.Shift ? -1 : 1);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                CloseSearchBar();
            }
        }

        private void RefreshSearch(bool jumpToFirst)
        {
            if (_activeNote != null && _activeNote.Dirty)
            {
                _activeNote.Content = _editor.SerializeToMarkdownText();
            }
            string q = _searchBox != null ? (_searchBox.Text ?? "") : "";
            _searchMatches = EditorHelpers.FindMatches(_store.Notes, _activeNote, q, _searchAllNotes);

            if (q.Length == 0)
            {
                _searchMatchIndex = -1;
                _searchCountLabel.Text = "";
                return;
            }

            if (_searchMatches.Count == 0)
            {
                _searchMatchIndex = -1;
                _searchCountLabel.Text = "无匹配";
                return;
            }

            if (jumpToFirst || _searchMatchIndex < 0 || _searchMatchIndex >= _searchMatches.Count)
            {
                _searchMatchIndex = 0;
            }
            ApplySearchMatch(_searchMatchIndex);
        }

        private void NavigateSearchMatch(int delta)
        {
            if (_searchMatches == null || _searchMatches.Count == 0)
            {
                RefreshSearch(true);
                return;
            }
            _searchMatchIndex = (_searchMatchIndex + delta + _searchMatches.Count) % _searchMatches.Count;
            ApplySearchMatch(_searchMatchIndex);
        }

        private void ApplySearchMatch(int index)
        {
            if (index < 0 || index >= _searchMatches.Count) return;
            SearchMatch m = _searchMatches[index];
            if (m.Note != _activeNote)
            {
                SelectNote(m.Note);
            }
            if (m.Start >= 0 && m.Start + m.Length <= _editor.Text.Length)
            {
                _editor.SelectionStart = m.Start;
                _editor.SelectionLength = m.Length;
                _editor.ScrollToCaret();
            }
            _searchCountLabel.Text = string.Format("{0}/{1}", index + 1, _searchMatches.Count);
        }

        private void ApplyTheme()
        {
            _theme = ThemePalette.ForMode(_config.DarkMode);

            BackColor = _theme.WindowBg;
            _headerPanel.BackColor = _theme.HeaderBg;
            _tabsHost.BackColor = _theme.HeaderBg;
            _searchBar.BackColor = _theme.HeaderBg;
            _searchBox.BackColor = _theme.TabActiveBg;
            _searchBox.ForeColor = _theme.TextPrimary;
            _searchCountLabel.ForeColor = _theme.TextMuted;
            UpdateSearchScopeVisual();
            Button[] miniBtns = new Button[] { _searchPrevBtn, _searchNextBtn, _searchCloseBtn };
            foreach (Button b in miniBtns)
            {
                b.BackColor = _theme.HeaderBg;
                b.ForeColor = _theme.TextMuted;
                b.FlatAppearance.MouseOverBackColor = _theme.ButtonHoverBg;
            }
            _footerPanel.BackColor = _theme.FooterBg;
            _editorContainer.BackColor = _theme.EditorBg;
            _editor.ApplyEditorColors(_theme.EditorBg, _theme.TextPrimary, CreateEditorFont(_config.FontSize));
            if (_dockDropBanner != null) _dockDropBanner.BackColor = _theme.Accent;

            foreach (DetachedNoteForm df in _detachedForms.Values)
            {
                if (!df.IsDisposed) df.ApplyTheme();
            }

            _statusLabel.ForeColor = _theme.TextMuted;
            _clipboardBadge.ForeColor = _theme.Accent;
            _updateBadge.ForeColor = _theme.Accent;
            _hotkeyLabel.ForeColor = _theme.TextMuted;

            HeaderIconButton[] buttons = new HeaderIconButton[] { _addTabBtn, _copyBtn, _searchBtn, _pinBtn, _themeBtn, _menuBtn, _closeBtn };
            foreach (HeaderIconButton btn in buttons)
            {
                btn.Palette = _theme;
                btn.IsDarkTheme = _config.DarkMode;
                btn.Invalidate();
            }
            _pinBtn.Active = _config.TopMost;

            if (IsHandleCreated)
            {
                NativeMethods.ApplyWin11WindowStyle(Handle, _config.DarkMode, _theme.DwmBorderColorRef);
                NativeMethods.ApplyControlTheme(_editor.Handle, _config.DarkMode);
            }

            RebuildTabs();
            UpdateStatusText();
            Invalidate(true);
        }

        private void ToggleVisibility()
        {
            if (Visible && NativeMethods.GetForegroundWindow() == Handle)
            {
                HideToTray();
            }
            else if (Visible)
            {
                ShowAndFocus();
            }
            else
            {
                ShowAndFocus();
            }
        }

        private void ShowAndFocus()
        {
            _shownAtTick = Environment.TickCount;
            if (!Visible)
            {
                Show();
            }
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }
            TopMost = _config.TopMost;
            BringToFront();
            NativeMethods.ForceForeground(Handle);
            Activate();
            FocusEditorEnd();
            RefreshClipboardHint();
            SyncBlurWatchTimer();
            MaybeShowFirstRunPrompt();
        }

        private void FocusEditorEnd()
        {
            _editor.Focus();
            _editor.SelectionStart = _editor.Text.Length;
            _editor.SelectionLength = 0;
        }

        private void HideToTray()
        {
            if (_blurWatchTimer != null) _blurWatchTimer.Stop();
            SaveActiveNoteNow();
            if (_activeNote != null) _store.ReconcileNoteImages(_activeNote);
            SaveWindowBounds();
            Hide();
        }

        private void ToggleTopMost()
        {
            _config.TopMost = !_config.TopMost;
            TopMost = _config.TopMost;
            _pinBtn.Active = _config.TopMost;
            _pinBtn.Invalidate();
            _config.Save();
        }

        private void ToggleAutoHide()
        {
            _config.AutoHideOnBlur = !_config.AutoHideOnBlur;
            _config.Save();
            if (Visible)
            {
                _shownAtTick = Environment.TickCount;
                NativeMethods.ForceForeground(Handle);
                Activate();
            }
            SyncBlurWatchTimer();
        }

        private void ToggleDarkMode()
        {
            _config.DarkMode = !_config.DarkMode;
            _config.Save();
            ApplyTheme();
        }

        private void ToggleAutoStart()
        {
            bool currentlyEnabled = AppConfig.IsAutoStartEnabled();
            AppConfig.SetAutoStart(!currentlyEnabled);
        }

        private void ToggleAutoUpdate()
        {
            _config.AutoCheckUpdate = !_config.AutoCheckUpdate;
            _config.Save();
        }

        private void CheckForUpdates(bool manual)
        {
            if (_checkingUpdate) return;
            _checkingUpdate = true;

            if (manual && _statusLabel != null)
            {
                _statusLabel.Text = "正在检查更新...";
            }

            UpdateChecker.CheckAsync(delegate(UpdateInfo info, Exception err)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    _checkingUpdate = false;
                    UpdateStatusText();

                    if (err != null || info == null)
                    {
                        if (manual)
                        {
                            BeginModal();
                            try
                            {
                                MessageBox.Show(
                                    this,
                                    "检查更新失败，请检查网络连接后重试。",
                                    "检查更新",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning);
                            }
                            finally
                            {
                                EndModal();
                            }
                        }
                        return;
                    }

                    _config.LastUpdateCheckUtc = DateTime.UtcNow.Ticks;
                    _config.Save();

                    if (UpdateChecker.IsNewer(info))
                    {
                        _pendingUpdate = info;
                        _updateBadge.Text = "↑ 新版本 " + info.TagName;
                        _updateBadge.Visible = true;

                        if (manual)
                        {
                            ShowUpdateDialog(info);
                        }
                        else if (_trayIcon != null)
                        {
                            _trayIcon.ShowBalloonTip(
                                4000,
                                "瞬笺 BlinkNote 发现新版本",
                                "新版本 " + info.TagName + " 已发布，呼出窗口点击左下角即可一键更新。",
                                ToolTipIcon.Info);
                        }
                    }
                    else
                    {
                        _updateBadge.Visible = false;
                        if (manual)
                        {
                            BeginModal();
                            try
                            {
                                MessageBox.Show(
                                    this,
                                    "当前已是最新版本 (" + UpdateChecker.CurrentVersionDisplay + ")。",
                                    "检查更新",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Information);
                            }
                            finally
                            {
                                EndModal();
                            }
                        }
                    }
                }));
            });
        }

        private void ShowUpdateDialog(UpdateInfo info)
        {
            if (info == null) return;
            if (!Visible) ShowAndFocus();

            BeginModal();
            try
            {
                using (UpdateDialog dlg = new UpdateDialog(info, _config.DarkMode))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ReadyToRestart && !string.IsNullOrEmpty(dlg.DownloadedNewExePath))
                    {
                        SaveActiveNoteNow();
                        SaveWindowBounds();
                        UpdateChecker.LaunchSelfReplaceAndRestart(dlg.DownloadedNewExePath);
                        ExitApplication();
                    }
                }
            }
            finally
            {
                EndModal();
            }
        }

        private void OpenHotkeySettings()
        {
            if (!Visible) ShowAndFocus();
            BeginModal();
            UnregisterGlobalHotkey();
            try
            {
                using (HotkeyDialog dlg = new HotkeyDialog(_config.HotkeyModifiers, _config.HotkeyKey, _config.DarkMode))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        uint prevMod = _config.HotkeyModifiers;
                        uint prevKey = _config.HotkeyKey;
                        _config.HotkeyModifiers = dlg.SelectedModifiers;
                        _config.HotkeyKey = dlg.SelectedKey;

                        if (RegisterGlobalHotkey(true))
                        {
                            _config.Save();
                            UpdateStatusText();
                            if (_trayIcon != null)
                            {
                                _trayIcon.Text = "瞬笺 BlinkNote (" + _config.GetHotkeyDisplayString() + ")";
                            }
                        }
                        else
                        {
                            _config.HotkeyModifiers = prevMod;
                            _config.HotkeyKey = prevKey;
                            RegisterGlobalHotkey(false);
                        }
                    }
                    else
                    {
                        RegisterGlobalHotkey(false);
                    }
                }
            }
            finally
            {
                EndModal();
            }
        }

        private bool RegisterGlobalHotkey(bool showErrorDialog)
        {
            UnregisterGlobalHotkey();
            uint mods = _config.HotkeyModifiers | NativeMethods.MOD_NOREPEAT;
            _hotkeyRegistered = NativeMethods.RegisterHotKey(Handle, HotkeyId, mods, _config.HotkeyKey);

            if (!_hotkeyRegistered)
            {
                string hk = _config.GetHotkeyDisplayString();
                if (showErrorDialog)
                {
                    MessageBox.Show(
                        this,
                        "快捷键 " + hk + " 已被其他程序占用，请换一个组合键。",
                        "快捷键冲突",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                else if (_trayIcon != null)
                {
                    _trayIcon.ShowBalloonTip(3500, "瞬笺 BlinkNote", "快捷键 " + hk + " 被占用，请右键托盘图标修改快捷键。", ToolTipIcon.Warning);
                }
            }
            return _hotkeyRegistered;
        }

        private void UnregisterGlobalHotkey()
        {
            if (_hotkeyRegistered && IsHandleCreated)
            {
                NativeMethods.UnregisterHotKey(Handle, HotkeyId);
                _hotkeyRegistered = false;
            }
        }

        private void SyncMenuStates()
        {
            _miShowHide.Text = (Visible ? "隐藏瞬笺" : "显示瞬笺") + " (" + _config.GetHotkeyDisplayString() + ")";
            _miTopMost.Checked = _config.TopMost;
            _miAutoHide.Checked = _config.AutoHideOnBlur;
            _miDarkMode.Checked = _config.DarkMode;
            _miAutoStart.Checked = AppConfig.IsAutoStartEnabled();
            _miAutoUpdate.Checked = _config.AutoCheckUpdate;
        }

        private void OpenNotesFolder()
        {
            try
            {
                Directory.CreateDirectory(_store.NotesDir);
                Process.Start("explorer.exe", _store.NotesDir);
            }
            catch
            {
            }
        }

        private void ChangeNotesFolder()
        {
            if (!Visible) ShowAndFocus();
            BeginModal();
            try
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "选择新的笔记存放文件夹（现有笔记会自动复制过去）";
                    fbd.SelectedPath = Directory.Exists(_store.NotesDir) ? _store.NotesDir : AppConfig.DefaultNotesDir;
                    fbd.ShowNewFolderButton = true;
                    if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                    {
                        ApplyNewNotesFolder(fbd.SelectedPath, true);
                        MessageBox.Show(
                            this,
                            "笔记存放路径已更改为：\r\n" + _store.NotesDir,
                            "存放路径已更新",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                }
            }
            finally
            {
                EndModal();
            }
        }

        private void ApplyNewNotesFolder(string newDir, bool copyExisting)
        {
            SaveActiveNoteNow();
            _store.ChangeDirectory(newDir, copyExisting);
            _config.CustomNotesDir = newDir;
            _activeNote = null;
            SelectInitialNote();
            _config.Save();
            UpdateStatusText();
        }

        private void SaveWindowBounds()
        {
            if (WindowState != FormWindowState.Normal) return;
            _config.WindowX = Left;
            _config.WindowY = Top;
            _config.WindowWidth = Width;
            _config.WindowHeight = Height;
            _config.Save();
        }

        private void PromptAndUninstall()
        {
            if (!Visible) ShowAndFocus();

            // Check unsaved edits BEFORE flushing, then flush to disk so if the user clicks "打开目录备份" their latest text is right there!
            UninstallSummary summary = Uninstaller.Analyze(_store);
            if (summary.HasUnsavedEdits)
            {
                SaveActiveNoteNow();
            }

            BeginModal();
            try
            {
                using (UninstallDialog dlg = new UninstallDialog(summary, _config.DarkMode))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        _uninstalling = true;
                        Uninstaller.LaunchSelfUninstall(summary, dlg.DeleteNotes);
                        ExitApplication();
                    }
                }
            }
            finally
            {
                EndModal();
            }
        }

        private void ExitApplication()
        {
            _allowExit = true;
            Close();
        }

        private static Icon CreateAppIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (GraphicsPath bg = HeaderIconButton.CreateRoundedRect(new Rectangle(2, 2, 28, 28), 7))
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new Rectangle(2, 2, 28, 28),
                    Color.FromArgb(98, 158, 255),
                    Color.FromArgb(62, 108, 232),
                    45f))
                {
                    g.FillPath(brush, bg);
                }

                // Minimalist note lines + spark dot
                using (Pen pen = new Pen(Color.White, 2.2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, 9, 11, 22, 11);
                    g.DrawLine(pen, 9, 16, 22, 16);
                    g.DrawLine(pen, 9, 21, 16, 21);
                }
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(255, 224, 112)))
                {
                    g.FillEllipse(dot, 19.5f, 19.5f, 4.2f, 4.2f);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }
    }
}
