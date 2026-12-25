using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace BlinkNote
{
    internal sealed class DetachedNoteForm : Form
    {
        private const int WM_MOVING = 0x0216;
        private const int ResizeEdge = 8;
        private const int ResizeCorner = 14;
        private const int ResizeGripZone = 18;

        public NoteItem Note { get; private set; }

        private readonly MainForm _ownerMain;
        private readonly NoteStore _store;
        private readonly AppConfig _config;
        private ThemePalette _theme;

        private ResizePassThroughPanel _headerPanel;
        private Label _titleLabel;
        private HeaderIconButton _copyBtn;
        private HeaderIconButton _pinBtn;
        private HeaderIconButton _dockBtn;
        private HeaderIconButton _closeBtn;
        private ResizePassThroughPanel _editorContainer;
        private NoteRichEditor _editor;
        private ResizePassThroughPanel _footerPanel;
        private Label _statusLabel;
        private ToolTip _toolTip;

        private Timer _saveTimer;
        private Timer _toastTimer;
        private string _toastMessage;
        private bool _isSaving;
        private bool _isClosingForDockOrExit;
        private bool _isDraggingWindow;
        private bool _hasLeftDockZone;

        public DetachedNoteForm(MainForm ownerMain, NoteItem note, NoteStore store, AppConfig config, Point initialLocation)
        {
            _ownerMain = ownerMain;
            Note = note;
            _store = store;
            _config = config;
            _theme = ThemePalette.ForMode(_config.DarkMode);
            _hasLeftDockZone = true;

            Text = note.Title + " · 瞬笺";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(280, 200);
            Size = new Size(Math.Max(340, Math.Min(460, _config.WindowWidth)), Math.Max(260, Math.Min(360, _config.WindowHeight)));
            Location = ClampToScreens(initialLocation, Size);
            TopMost = _config.TopMost;
            Opacity = _config.Opacity;
            DoubleBuffered = true;
            ResizeRedraw = true;
            KeyPreview = true;
            AllowDrop = true;
            Padding = new Padding(1);

            DragEnter += OnFilesDragEnter;
            DragDrop += OnFilesDragDrop;

            InitControls();
            InitTimers();
            ApplyTheme();

            _editor.LoadNoteContent(Note, _store, _theme.TextPrimary, _editor.Font);
            UpdateStatusText();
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

        private static Point ClampToScreens(Point loc, Size sz)
        {
            Rectangle wa = Screen.FromPoint(loc).WorkingArea;
            int x = Math.Max(wa.Left + 8, Math.Min(wa.Right - sz.Width - 8, loc.X));
            int y = Math.Max(wa.Top + 8, Math.Min(wa.Bottom - sz.Height - 8, loc.Y));
            return new Point(x, y);
        }

        private void InitControls()
        {
            _toolTip = new ToolTip { InitialDelay = 300 };

            _headerPanel = new ResizePassThroughPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(10, 6, 8, 5),
                ShouldPassThrough = IsInResizeZone
            };
            _headerPanel.MouseDown += OnHeaderMouseDown;
            _headerPanel.Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush br = new SolidBrush(_theme.Accent))
                {
                    pe.Graphics.FillEllipse(br, 10, (_headerPanel.Height - 8) / 2, 8, 8);
                }
                using (Pen pen = new Pen(_theme.Border, 1f))
                {
                    pe.Graphics.DrawLine(pen, 0, _headerPanel.Height - 1, _headerPanel.Width, _headerPanel.Height - 1);
                }
            };

            _closeBtn = new HeaderIconButton(HeaderIconKind.Close) { Dock = DockStyle.Right };
            _closeBtn.Click += delegate { DockBackToMain(); };
            _toolTip.SetToolTip(_closeBtn, "收回到主标签栏");

            _dockBtn = new HeaderIconButton(HeaderIconKind.DockBack) { Dock = DockStyle.Right };
            _dockBtn.Click += delegate { DockBackToMain(); };
            _toolTip.SetToolTip(_dockBtn, "归位回主窗口标签栏（也可直接拖回主窗口顶部）");

            _pinBtn = new HeaderIconButton(HeaderIconKind.Pin) { Dock = DockStyle.Right, Active = TopMost };
            _pinBtn.Click += delegate
            {
                TopMost = !TopMost;
                _pinBtn.Active = TopMost;
                _pinBtn.Invalidate();
            };
            _toolTip.SetToolTip(_pinBtn, "窗口置顶");

            _copyBtn = new HeaderIconButton(HeaderIconKind.Copy) { Dock = DockStyle.Right };
            _copyBtn.Click += delegate { CopyNoteText(); };
            _toolTip.SetToolTip(_copyBtn, "一键复制文本 (Ctrl+Shift+C)");

            _titleLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = Note.Title,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 4, 0),
                Font = new Font("Microsoft YaHei UI", 9.0f, FontStyle.Bold),
                Cursor = Cursors.SizeAll
            };
            _titleLabel.MouseDown += OnHeaderMouseDown;
            _titleLabel.DoubleClick += delegate { RenameCurrentNote(); };
            _toolTip.SetToolTip(_titleLabel, "按住拖动（拖回主窗口顶部可归位）· 双击重命名");

            _headerPanel.Controls.Add(_titleLabel);
            _headerPanel.Controls.Add(_copyBtn);
            _headerPanel.Controls.Add(_pinBtn);
            _headerPanel.Controls.Add(_dockBtn);
            _headerPanel.Controls.Add(_closeBtn);

            _footerPanel = new ResizePassThroughPanel
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                Padding = new Padding(14, 0, 22, 6),
                ShouldPassThrough = IsInResizeZone
            };
            _footerPanel.Paint += delegate(object s, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(_theme.Border, 1f))
                {
                    g.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
                }
                Color dot = _isSaving ? _theme.SavingDot : _theme.SavedDot;
                using (SolidBrush br = new SolidBrush(dot))
                {
                    g.FillEllipse(br, 12, (_footerPanel.Height - 6) / 2 - 1, 6, 6);
                }
                int rw = _footerPanel.Width;
                int rh = _footerPanel.Height;
                using (Pen gp = new Pen(Color.FromArgb(145, _theme.TextMuted), 1.3f))
                {
                    gp.StartCap = LineCap.Round;
                    gp.EndCap = LineCap.Round;
                    g.DrawLine(gp, rw - 5, rh - 9, rw - 9, rh - 5);
                    g.DrawLine(gp, rw - 5, rh - 14, rw - 14, rh - 5);
                }
            };

            _statusLabel = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 4, 0, 0),
                Font = new Font("Microsoft YaHei UI", 8.2f)
            };

            Label hintLbl = new Label
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                Text = "拖回顶部可归位",
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 4, 2, 0),
                Font = new Font("Microsoft YaHei UI", 8.0f),
                ForeColor = _theme.TextMuted
            };
            _footerPanel.Controls.Add(_statusLabel);
            _footerPanel.Controls.Add(hintLbl);

            _editorContainer = new ResizePassThroughPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 10, 10, 8),
                AllowDrop = true,
                ShouldPassThrough = IsInResizeZone
            };
            _editorContainer.DragEnter += OnFilesDragEnter;
            _editorContainer.DragDrop += OnFilesDragDrop;

            _editor = new NoteRichEditor
            {
                Dock = DockStyle.Fill,
                AllowDrop = true,
                Font = new Font("Microsoft YaHei UI", _config.FontSize, FontStyle.Regular)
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
            Controls.Add(_headerPanel);
            Controls.Add(_footerPanel);
        }

        private void InitTimers()
        {
            _saveTimer = new Timer { Interval = 320 };
            _saveTimer.Tick += delegate
            {
                _saveTimer.Stop();
                SaveNow();
            };

            _toastTimer = new Timer { Interval = 1800 };
            _toastTimer.Tick += delegate
            {
                _toastTimer.Stop();
                _toastMessage = null;
                UpdateStatusText();
            };
        }

        public void BeginImmediateDrag()
        {
            _isDraggingWindow = true;
            _hasLeftDockZone = false;
            Point cur = Cursor.Position;
            IntPtr lParam = (IntPtr)(((cur.Y & 0xFFFF) << 16) | (cur.X & 0xFFFF));
            NativeMethods.ReleaseCapture();
            NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, (IntPtr)NativeMethods.HTCAPTION, lParam);
        }

        public void ApplyTheme()
        {
            _theme = ThemePalette.ForMode(_config.DarkMode);
            BackColor = _theme.WindowBg;
            _headerPanel.BackColor = _theme.HeaderBg;
            _footerPanel.BackColor = _theme.FooterBg;
            _editorContainer.BackColor = _theme.EditorBg;
            _titleLabel.ForeColor = _theme.TextPrimary;
            _statusLabel.ForeColor = _theme.TextMuted;
            Opacity = _config.Opacity;

            foreach (Control c in _footerPanel.Controls)
            {
                if (c is Label && c != _statusLabel) c.ForeColor = _theme.TextMuted;
            }

            HeaderIconButton[] btns = new HeaderIconButton[] { _copyBtn, _pinBtn, _dockBtn, _closeBtn };
            foreach (HeaderIconButton b in btns)
            {
                b.Palette = _theme;
                b.IsDarkTheme = _config.DarkMode;
                b.Invalidate();
            }

            Font editorFont = new Font("Microsoft YaHei UI", _config.FontSize, FontStyle.Regular);
            _editor.ApplyEditorColors(_theme.EditorBg, _theme.TextPrimary, editorFont);

            if (IsHandleCreated)
            {
                NativeMethods.ApplyWin11WindowStyle(Handle, _config.DarkMode, _theme.DwmBorderColorRef);
                NativeMethods.ApplyControlTheme(_editor.Handle, _config.DarkMode);
            }
            Invalidate(true);
        }

        public void SaveNow()
        {
            if (_saveTimer != null) _saveTimer.Stop();
            if (Note != null && Note.Dirty)
            {
                Note.Content = _editor.SerializeToMarkdownText();
                _store.SaveNote(Note);
                _store.SaveIndex();
            }
            _isSaving = false;
            UpdateStatusText();
            if (_footerPanel != null) _footerPanel.Invalidate();
        }

        public void ForceCloseForExit()
        {
            _isClosingForDockOrExit = true;
            SaveNow();
            _store.ReconcileNoteImages(Note);
            Close();
        }

        private void DockBackToMain()
        {
            if (_isClosingForDockOrExit) return;
            _isClosingForDockOrExit = true;
            SaveNow();
            _store.ReconcileNoteImages(Note);
            _ownerMain.SetDockDropHighlight(false);
            _ownerMain.DockBackDetachedNote(this);
            Close();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyWin11WindowStyle(Handle, _config.DarkMode, _theme.DwmBorderColorRef);
            NativeMethods.ApplyControlTheme(_editor.Handle, _config.DarkMode);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(_theme.Border, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            SaveNow();
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            bool wasDragging = _isDraggingWindow;
            bool allowDock = _hasLeftDockZone;
            _isDraggingWindow = false;
            _hasLeftDockZone = true;
            _ownerMain.SetDockDropHighlight(false);

            if (wasDragging && allowDock && _ownerMain.IsPointInDockZone(Cursor.Position))
            {
                DockBackToMain();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_isClosingForDockOrExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                DockBackToMain();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOVING)
            {
                _isDraggingWindow = true;
                bool over = _ownerMain.IsPointInDockZone(Cursor.Position);
                if (!over)
                {
                    _hasLeftDockZone = true;
                }
                _ownerMain.SetDockDropHighlight(_hasLeftDockZone && over);
            }
            else if (m.Msg == NativeMethods.WM_NCHITTEST)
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

        private void OnHeaderMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Clicks == 1)
            {
                _isDraggingWindow = true;
                _hasLeftDockZone = !_ownerMain.IsPointInDockZone(Cursor.Position);
                Point cur = Cursor.Position;
                IntPtr lParam = (IntPtr)(((cur.Y & 0xFFFF) << 16) | (cur.X & 0xFFFF));
                NativeMethods.ReleaseCapture();
                NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, (IntPtr)NativeMethods.HTCAPTION, lParam);
            }
        }

        private void OnEditorTextChanged(object sender, EventArgs e)
        {
            if (_editor.IsInternalUpdating || Note == null) return;
            Note.Dirty = true;
            _isSaving = true;
            UpdateStatusText();
            _footerPanel.Invalidate();
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.V) && _editor.Focused)
            {
                if (TryPasteImageOrPlainText()) return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.C))
            {
                CopyNoteText();
                return true;
            }
            if (keyData == (Keys.Control | Keys.L))
            {
                ToggleTodo();
                return true;
            }
            if (keyData == (Keys.Control | Keys.S))
            {
                SaveNow();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.D))
            {
                _editor.PastePlainText(DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " ", _theme.TextPrimary, _editor.Font);
                return true;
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
                        // Empty todo cleared
                        int lineStart = _editor.SelectionStart;
                        while (lineStart > 0 && _editor.Text[lineStart - 1] != '\n') lineStart--;
                        _editor.Select(lineStart, _editor.SelectionStart - lineStart);
                        _editor.SelectedText = "";
                    }
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private bool TryPasteImageOrPlainText()
        {
            try
            {
                if (Clipboard.ContainsImage())
                {
                    using (Image img = Clipboard.GetImage())
                    {
                        if (img != null)
                        {
                            string fn = _store.SaveImageForNote(Note, img);
                            if (!string.IsNullOrEmpty(fn))
                            {
                                _editor.InsertInlineImageAtCaret(fn, _store.GetImagePath(fn), _theme.TextPrimary, _editor.Font);
                                Note.Dirty = true;
                                SaveNow();
                                ShowToast("已插入截图");
                                return true;
                            }
                        }
                    }
                }
                else if (Clipboard.ContainsFileDropList())
                {
                    int n = ImportDroppedImages(Clipboard.GetFileDropList());
                    if (n > 0)
                    {
                        ShowToast(string.Format("已插入 {0} 张图片", n));
                        return true;
                    }
                }
                else if (Clipboard.ContainsText())
                {
                    _editor.PastePlainText(Clipboard.GetText(), _theme.TextPrimary, _editor.Font);
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        private int ImportDroppedImages(System.Collections.IEnumerable paths)
        {
            if (paths == null) return 0;
            int count = 0;
            foreach (object o in paths)
            {
                string path = o as string;
                if (NoteStore.IsSupportedImageExtension(path))
                {
                    try
                    {
                        string fn = _store.ImportImageFileForNote(Note, path);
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
                Note.Dirty = true;
                SaveNow();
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
            int n = ImportDroppedImages(files);
            if (n > 0) ShowToast(string.Format("已插入 {0} 张图片", n));
        }

        private void ToggleTodo()
        {
            int selStart = _editor.SelectionStart;
            int lineStart = selStart;
            string txt = _editor.Text;
            while (lineStart > 0 && txt[lineStart - 1] != '\n') lineStart--;
            int lineEnd = selStart;
            while (lineEnd < txt.Length && txt[lineEnd] != '\n') lineEnd++;

            string line = txt.Substring(lineStart, lineEnd - lineStart);
            int ns;
            int nl;
            string toggled = EditorHelpers.ToggleTodoLines(line, 0, 0, out ns, out nl);
            _editor.Select(lineStart, lineEnd - lineStart);
            _editor.PastePlainText(toggled, _theme.TextPrimary, _editor.Font);
        }

        private void CopyNoteText()
        {
            string plain = _editor.GetPlainTextWithoutImages();
            if (plain.Length == 0)
            {
                ShowToast("当前便签无文本内容");
                return;
            }
            try
            {
                Clipboard.SetText(plain);
                ShowToast("已复制文本内容");
            }
            catch
            {
            }
        }

        private void RenameCurrentNote()
        {
            bool prevTop = TopMost;
            TopMost = false;
            try
            {
                using (RenameTabDialog dlg = new RenameTabDialog(Note.Title, _config.DarkMode))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && dlg.NewTitle.Length > 0)
                    {
                        _store.RenameNote(Note, dlg.NewTitle);
                        _titleLabel.Text = Note.Title;
                        Text = Note.Title + " · 瞬笺";
                    }
                }
            }
            finally
            {
                TopMost = prevTop;
                _editor.Focus();
            }
        }

        private void OnEditorMouseWheel(object sender, MouseEventArgs e)
        {
            if ((ModifierKeys & Keys.Control) != 0)
            {
                _ownerMain.AdjustFontSizeFromChild(e.Delta > 0 ? 1f : -1f);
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
                    ShowInlineImageContextMenu(fn, objIdx, e.Location);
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

        private void OnEditorDoubleClick(object sender, MouseEventArgs e)
        {
            int objIdx;
            string fn = _editor.GetInlineImageAtPoint(e.Location, out objIdx);
            if (!string.IsNullOrEmpty(fn))
            {
                OpenInlineImagePreview(fn, objIdx);
            }
        }

        private void ShowInlineImageContextMenu(string fileName, int objIdx, Point loc)
        {
            string fullPath = _store.GetImagePath(fileName);
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("查看大图", null, delegate { OpenInlineImagePreview(fileName, objIdx); });
            menu.Items.Add("复制图片到剪贴板", null, delegate
            {
                try
                {
                    using (Image img = NoteStore.LoadImageNoLock(fullPath))
                    {
                        if (img != null) { Clipboard.SetImage(img); ShowToast("已复制图片到剪贴板"); }
                    }
                }
                catch { }
            });
            menu.Items.Add("定位图片文件", null, delegate
            {
                try { Process.Start("explorer.exe", "/select,\"" + fullPath + "\""); } catch { }
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("删除此图片", null, delegate
            {
                _editor.RemoveInlineImageAt(objIdx);
                _store.DeleteImageFromNote(Note, fileName);
                Note.Dirty = true;
                SaveNow();
                ShowToast("已删除图片");
            });
            menu.Show(_editor, loc);
        }

        private void OpenInlineImagePreview(string fileName, int objIdx)
        {
            string fullPath = _store.GetImagePath(fileName);
            if (!File.Exists(fullPath)) return;
            bool prevTop = TopMost;
            TopMost = false;
            try
            {
                using (ImagePreviewDialog dlg = new ImagePreviewDialog(fullPath, _config.DarkMode))
                {
                    dlg.ShowDialog(this);
                    if (dlg.DeleteRequested)
                    {
                        _editor.RemoveInlineImageAt(objIdx);
                        _store.DeleteImageFromNote(Note, fileName);
                        Note.Dirty = true;
                        SaveNow();
                        ShowToast("已删除图片");
                    }
                }
            }
            finally
            {
                TopMost = prevTop;
                _editor.Focus();
            }
        }

        private void ShowToast(string msg)
        {
            _toastMessage = msg;
            if (_statusLabel != null) _statusLabel.Text = msg;
            if (_toastTimer != null)
            {
                _toastTimer.Stop();
                _toastTimer.Start();
            }
        }

        private void UpdateStatusText()
        {
            if (_statusLabel == null || _editor == null) return;
            if (!string.IsNullOrEmpty(_toastMessage))
            {
                _statusLabel.Text = _toastMessage;
                return;
            }
            string txt = _editor.Text ?? "";
            int chars = txt.Replace("\r", "").Replace("\n", "").Length;
            string state = _isSaving ? "保存中..." : "已保存";
            _statusLabel.Text = string.Format("{0} · {1} 字", state, chars);
        }
    }
}
