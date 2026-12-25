using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace BlinkNote
{
    internal sealed class KeyOption
    {
        public Keys Key { get; private set; }
        public string Label { get; private set; }

        public KeyOption(Keys key)
        {
            Key = key;
            Label = AppConfig.FormatKeyName(key);
        }

        public override string ToString()
        {
            return Label;
        }
    }

    internal sealed class HotkeyCaptureBox : Control
    {
        public ThemePalette Palette { get; set; }
        public bool IsActive { get; private set; }

        public HotkeyCaptureBox()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.Selectable,
                true);
            TabStop = true;
            Cursor = Cursors.Hand;
            ImeMode = ImeMode.Disable;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.DisableIme(Handle);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            IsActive = true;
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            IsActive = false;
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemePalette p = Palette ?? ThemePalette.Dark;
            Graphics g = e.Graphics;
            g.Clear(p.TabActiveBg);

            Color borderColor = IsActive ? p.Accent : p.Border;
            float borderWidth = IsActive ? 2f : 1f;
            using (Pen pen = new Pen(borderColor, borderWidth))
            {
                g.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
            }

            TextRenderer.DrawText(
                g,
                Text ?? "",
                Font,
                ClientRectangle,
                p.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class HotkeyDialog : Form
    {
        public uint SelectedModifiers { get; private set; }
        public uint SelectedKey { get; private set; }

        private readonly ThemePalette _theme;
        private readonly HotkeyCaptureBox _captureBox;
        private readonly Label _hintLabel;
        private readonly CheckBox _chkCtrl;
        private readonly CheckBox _chkAlt;
        private readonly CheckBox _chkShift;
        private readonly CheckBox _chkWin;
        private readonly ComboBox _keyCombo;
        private bool _syncingControls;

        public HotkeyDialog(uint currentModifiers, uint currentKey, bool isDark)
        {
            SelectedModifiers = currentModifiers;
            SelectedKey = currentKey;
            _theme = ThemePalette.ForMode(isDark);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "设置全局呼出快捷键";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            ImeMode = ImeMode.Disable;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel root = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 5,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(18, 16, 18, 16),
                BackColor = _theme.WindowBg
            };

            Label titleLabel = new Label
            {
                Text = "点击下方输入框直接按下组合键，或使用下方选项手动设置：",
                AutoSize = true,
                MaximumSize = new Size(420, 0),
                ForeColor = _theme.TextPrimary,
                Margin = new Padding(0, 0, 0, 10)
            };

            _captureBox = new HotkeyCaptureBox
            {
                Palette = _theme,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Size = new Size(380, 48),
                MinimumSize = new Size(380, 48),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 12)
            };

            // Manual modifier + key picker row (always synced with capture box)
            FlowLayoutPanel pickerRow = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 8)
            };

            _chkCtrl = CreateModCheckBox("Ctrl");
            _chkAlt = CreateModCheckBox("Alt");
            _chkShift = CreateModCheckBox("Shift");
            _chkWin = CreateModCheckBox("Win");

            Label plusLbl = new Label
            {
                Text = "+",
                AutoSize = true,
                ForeColor = _theme.TextMuted,
                Margin = new Padding(4, 5, 6, 0)
            };

            _keyCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 96,
                FlatStyle = FlatStyle.Flat,
                BackColor = _theme.TabActiveBg,
                ForeColor = _theme.TextPrimary,
                Font = new Font("Segoe UI", 9.5f),
                Margin = new Padding(0, 1, 0, 0)
            };
            PopulateKeyCombo();
            _keyCombo.SelectedIndexChanged += OnManualControlChanged;

            pickerRow.Controls.Add(_chkCtrl);
            pickerRow.Controls.Add(_chkAlt);
            pickerRow.Controls.Add(_chkShift);
            pickerRow.Controls.Add(_chkWin);
            pickerRow.Controls.Add(plusLbl);
            pickerRow.Controls.Add(_keyCombo);

            _hintLabel = new Label
            {
                Text = "推荐：Alt + Q、Alt + ~、Ctrl + Alt + N（需至少勾选一个修饰键）",
                AutoSize = true,
                MaximumSize = new Size(420, 0),
                ForeColor = _theme.TextMuted,
                Font = new Font("Microsoft YaHei UI", 8.5f),
                Margin = new Padding(0, 2, 0, 14)
            };

            // Buttons row
            TableLayoutPanel btnRow = new TableLayoutPanel
            {
                ColumnCount = 4,
                RowCount = 1,
                Dock = DockStyle.Fill,
                AutoSize = true,
                Margin = new Padding(0)
            };
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Button resetBtn = CreateFlatButton("恢复默认", false);
            resetBtn.Click += delegate
            {
                SelectedModifiers = NativeMethods.MOD_ALT;
                SelectedKey = (uint)Keys.Q;
                SyncControlsFromSelection("已恢复默认快捷键 Alt + Q");
                _captureBox.Focus();
            };

            Button cancelBtn = CreateFlatButton("取消", false);
            cancelBtn.Margin = new Padding(0, 0, 8, 0);
            cancelBtn.DialogResult = DialogResult.Cancel;

            Button okBtn = CreateFlatButton("确定", true);
            okBtn.Click += delegate
            {
                if (SelectedModifiers == 0)
                {
                    _hintLabel.Text = "请至少搭配 Ctrl、Alt、Shift 或 Win 中任意一个键";
                    _hintLabel.ForeColor = _theme.SavingDot;
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            btnRow.Controls.Add(resetBtn, 0, 0);
            btnRow.Controls.Add(cancelBtn, 2, 0);
            btnRow.Controls.Add(okBtn, 3, 0);

            root.Controls.Add(titleLabel, 0, 0);
            root.Controls.Add(_captureBox, 0, 1);
            root.Controls.Add(pickerRow, 0, 2);
            root.Controls.Add(_hintLabel, 0, 3);
            root.Controls.Add(btnRow, 0, 4);

            Controls.Add(root);

            SyncControlsFromSelection("按下组合键即可录入，点击「确定」保存生效");

            Shown += delegate
            {
                BringToFront();
                NativeMethods.ForceForeground(Handle);
                Activate();
                _captureBox.Focus();
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.DisableIme(Handle);
            NativeMethods.ApplyWin11WindowStyle(Handle, _theme == ThemePalette.Dark, _theme.DwmBorderColorRef);
        }

        private CheckBox CreateModCheckBox(string text)
        {
            CheckBox cb = new CheckBox
            {
                Text = text,
                AutoSize = true,
                ForeColor = _theme.TextPrimary,
                Font = new Font("Segoe UI", 9.2f),
                Margin = new Padding(0, 4, 10, 0),
                Cursor = Cursors.Hand
            };
            cb.CheckedChanged += OnManualControlChanged;
            return cb;
        }

        private Button CreateFlatButton(string text, bool primary)
        {
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(80, 32),
                Padding = new Padding(10, 2, 10, 2),
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? _theme.Accent : _theme.TabActiveBg,
                ForeColor = primary ? Color.White : _theme.TextPrimary,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = primary ? _theme.Accent : _theme.Border;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private void PopulateKeyCombo()
        {
            List<Keys> keys = new List<Keys>();
            for (Keys k = Keys.A; k <= Keys.Z; k++) keys.Add(k);
            for (Keys k = Keys.D0; k <= Keys.D9; k++) keys.Add(k);
            keys.Add(Keys.Oemtilde);
            keys.Add(Keys.Space);
            keys.Add(Keys.OemMinus);
            keys.Add(Keys.Oemplus);
            keys.Add(Keys.OemOpenBrackets);
            keys.Add(Keys.OemCloseBrackets);
            keys.Add(Keys.OemSemicolon);
            keys.Add(Keys.OemQuotes);
            keys.Add(Keys.Oemcomma);
            keys.Add(Keys.OemPeriod);
            keys.Add(Keys.OemQuestion);
            for (Keys k = Keys.F1; k <= Keys.F12; k++) keys.Add(k);
            keys.Add(Keys.Insert);
            keys.Add(Keys.Home);
            keys.Add(Keys.End);

            foreach (Keys k in keys)
            {
                _keyCombo.Items.Add(new KeyOption(k));
            }
        }

        private void OnManualControlChanged(object sender, EventArgs e)
        {
            if (_syncingControls) return;

            uint mods = 0;
            if (_chkCtrl.Checked) mods |= NativeMethods.MOD_CONTROL;
            if (_chkAlt.Checked) mods |= NativeMethods.MOD_ALT;
            if (_chkShift.Checked) mods |= NativeMethods.MOD_SHIFT;
            if (_chkWin.Checked) mods |= NativeMethods.MOD_WIN;

            SelectedModifiers = mods;
            KeyOption opt = _keyCombo.SelectedItem as KeyOption;
            if (opt != null)
            {
                SelectedKey = (uint)opt.Key;
            }

            if (mods == 0)
            {
                _captureBox.Text = AppConfig.FormatKeyName((Keys)SelectedKey);
                _hintLabel.Text = "请至少勾选 Ctrl、Alt、Shift 或 Win 中任意一个修饰键";
                _hintLabel.ForeColor = _theme.SavingDot;
            }
            else
            {
                _captureBox.Text = AppConfig.FormatHotkey(SelectedModifiers, (Keys)SelectedKey);
                _hintLabel.Text = "已选择 " + _captureBox.Text + "，点击「确定」生效";
                _hintLabel.ForeColor = _theme.TextMuted;
            }
            _captureBox.Invalidate();
        }

        private void SyncControlsFromSelection(string hint)
        {
            _syncingControls = true;
            try
            {
                _chkCtrl.Checked = (SelectedModifiers & NativeMethods.MOD_CONTROL) != 0;
                _chkAlt.Checked = (SelectedModifiers & NativeMethods.MOD_ALT) != 0;
                _chkShift.Checked = (SelectedModifiers & NativeMethods.MOD_SHIFT) != 0;
                _chkWin.Checked = (SelectedModifiers & NativeMethods.MOD_WIN) != 0;

                Keys targetKey = (Keys)SelectedKey;
                int foundIdx = -1;
                for (int i = 0; i < _keyCombo.Items.Count; i++)
                {
                    KeyOption opt = _keyCombo.Items[i] as KeyOption;
                    if (opt != null && opt.Key == targetKey)
                    {
                        foundIdx = i;
                        break;
                    }
                }
                if (foundIdx < 0)
                {
                    foundIdx = _keyCombo.Items.Add(new KeyOption(targetKey));
                }
                _keyCombo.SelectedIndex = foundIdx;

                _captureBox.Text = AppConfig.FormatHotkey(SelectedModifiers, targetKey);
                _captureBox.Invalidate();
                _hintLabel.Text = hint;
                _hintLabel.ForeColor = _theme.TextMuted;
            }
            finally
            {
                _syncingControls = false;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }

            // Capture shortcut whenever the capture box is focused (or any modifier+key is pressed outside dropdown)
            bool hasModifier = (keyData & (Keys.Control | Keys.Alt | Keys.Shift)) != 0;
            if (_captureBox.Focused || (hasModifier && !_keyCombo.DroppedDown))
            {
                Keys key = keyData & Keys.KeyCode;

                if (IsModifierOnlyKey(key) || key == Keys.None || key == Keys.ProcessKey || key == Keys.Packet)
                {
                    return true;
                }

                uint mods = 0;
                if ((keyData & Keys.Control) != 0) mods |= NativeMethods.MOD_CONTROL;
                if ((keyData & Keys.Alt) != 0) mods |= NativeMethods.MOD_ALT;
                if ((keyData & Keys.Shift) != 0) mods |= NativeMethods.MOD_SHIFT;

                if (mods == 0)
                {
                    // Allow standalone Enter to confirm only if not inside capture box
                    if (!_captureBox.Focused)
                    {
                        return base.ProcessCmdKey(ref msg, keyData);
                    }
                    _hintLabel.Text = "请至少搭配 Ctrl、Alt、Shift（或在下方勾选 Win）使用";
                    _hintLabel.ForeColor = _theme.SavingDot;
                    return true;
                }

                SelectedModifiers = mods;
                SelectedKey = (uint)key;
                SyncControlsFromSelection("已录入 " + AppConfig.FormatHotkey(mods, key) + "，点击「确定」生效");
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private static bool IsModifierOnlyKey(Keys key)
        {
            return key == Keys.ControlKey || key == Keys.LControlKey || key == Keys.RControlKey ||
                   key == Keys.Menu || key == Keys.LMenu || key == Keys.RMenu ||
                   key == Keys.ShiftKey || key == Keys.LShiftKey || key == Keys.RShiftKey ||
                   key == Keys.LWin || key == Keys.RWin;
        }
    }

    internal sealed class RenameTabDialog : Form
    {
        public string NewTitle { get { return _input.Text.Trim(); } }
        private readonly TextBox _input;
        private readonly bool _isDark;
        private readonly ThemePalette _theme;

        public RenameTabDialog(string currentTitle, bool isDark)
        {
            _isDark = isDark;
            _theme = ThemePalette.ForMode(isDark);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "重命名便签";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel root = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 2,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(18, 16, 18, 16)
            };

            _input = new TextBox
            {
                Text = currentTitle ?? "",
                Width = 280,
                BackColor = _theme.TabActiveBg,
                ForeColor = _theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, 0, 14)
            };
            _input.SelectAll();

            FlowLayoutPanel btnRow = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                AutoSize = true,
                Margin = new Padding(0)
            };

            Button okBtn = new Button
            {
                Text = "确定",
                AutoSize = true,
                MinimumSize = new Size(76, 32),
                Padding = new Padding(8, 2, 8, 2),
                FlatStyle = FlatStyle.Flat,
                BackColor = _theme.Accent,
                ForeColor = Color.White,
                DialogResult = DialogResult.OK,
                Cursor = Cursors.Hand
            };
            okBtn.FlatAppearance.BorderColor = _theme.Accent;

            Button cancelBtn = new Button
            {
                Text = "取消",
                AutoSize = true,
                MinimumSize = new Size(76, 32),
                Padding = new Padding(8, 2, 8, 2),
                Margin = new Padding(0, 0, 8, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = _theme.TabActiveBg,
                ForeColor = _theme.TextPrimary,
                DialogResult = DialogResult.Cancel,
                Cursor = Cursors.Hand
            };
            cancelBtn.FlatAppearance.BorderColor = _theme.Border;

            btnRow.Controls.Add(okBtn);
            btnRow.Controls.Add(cancelBtn);

            root.Controls.Add(_input, 0, 0);
            root.Controls.Add(btnRow, 0, 1);
            Controls.Add(root);

            AcceptButton = okBtn;
            CancelButton = cancelBtn;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyWin11WindowStyle(Handle, _isDark, _theme.DwmBorderColorRef);
        }
    }

    internal sealed class FirstRunDialog : Form
    {
        public string SelectedNotesDir { get; private set; }
        public bool PathChanged { get; private set; }

        private readonly bool _isDark;
        private readonly ThemePalette _theme;
        private readonly TextBox _pathBox;

        public FirstRunDialog(string currentNotesDir, string hotkeyText, bool isDark)
        {
            SelectedNotesDir = currentNotesDir;
            PathChanged = false;
            _isDark = isDark;
            _theme = ThemePalette.ForMode(isDark);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "欢迎使用 瞬笺 BlinkNote";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel root = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 5,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(20, 18, 20, 18)
            };

            Label heading = new Label
            {
                Text = "首次使用提示：笔记自动存放位置",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold),
                ForeColor = _theme.TextPrimary,
                Margin = new Padding(0, 0, 0, 8)
            };

            Label desc = new Label
            {
                Text = "瞬笺会自动把你写的内容实时保存为本地纯文本（.txt），无需手动保存，也随时可备份或更换位置：",
                AutoSize = true,
                MaximumSize = new Size(430, 0),
                ForeColor = _theme.TextMuted,
                Margin = new Padding(0, 0, 0, 10)
            };

            _pathBox = new TextBox
            {
                Text = currentNotesDir,
                ReadOnly = true,
                Width = 420,
                BackColor = _theme.TabActiveBg,
                ForeColor = _theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f),
                Margin = new Padding(0, 0, 0, 10)
            };

            Label tips = new Label
            {
                Text = string.Format("• 全局呼出 / 隐藏：{0}（点击右下角可随时修改）\r\n• 写完按 Esc 立刻藏回系统托盘，平时不占桌面", hotkeyText),
                AutoSize = true,
                MaximumSize = new Size(430, 0),
                ForeColor = _theme.TextMuted,
                Font = new Font("Microsoft YaHei UI", 8.8f),
                Margin = new Padding(0, 0, 0, 16)
            };

            TableLayoutPanel btnRow = new TableLayoutPanel
            {
                ColumnCount = 4,
                RowCount = 1,
                Dock = DockStyle.Fill,
                AutoSize = true,
                Margin = new Padding(0)
            };
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Button changeBtn = CreateButton("更改存放路径...", false);
            changeBtn.Margin = new Padding(0, 0, 8, 0);
            changeBtn.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "选择瞬笺笔记（.txt）的存放文件夹";
                    fbd.SelectedPath = Directory.Exists(SelectedNotesDir) ? SelectedNotesDir : AppConfig.DefaultNotesDir;
                    fbd.ShowNewFolderButton = true;
                    if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                    {
                        SelectedNotesDir = fbd.SelectedPath;
                        PathChanged = true;
                        _pathBox.Text = SelectedNotesDir;
                    }
                }
            };

            Button openBtn = CreateButton("打开目录", false);
            openBtn.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(SelectedNotesDir);
                    Process.Start("explorer.exe", SelectedNotesDir);
                }
                catch
                {
                }
            };

            Button okBtn = CreateButton("知道了，开始使用", true);
            okBtn.DialogResult = DialogResult.OK;

            btnRow.Controls.Add(changeBtn, 0, 0);
            btnRow.Controls.Add(openBtn, 1, 0);
            btnRow.Controls.Add(okBtn, 3, 0);

            root.Controls.Add(heading, 0, 0);
            root.Controls.Add(desc, 0, 1);
            root.Controls.Add(_pathBox, 0, 2);
            root.Controls.Add(tips, 0, 3);
            root.Controls.Add(btnRow, 0, 4);

            Controls.Add(root);
            AcceptButton = okBtn;
            CancelButton = okBtn;
        }

        private Button CreateButton(string text, bool primary)
        {
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(84, 32),
                Padding = new Padding(10, 2, 10, 2),
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? _theme.Accent : _theme.TabActiveBg,
                ForeColor = primary ? Color.White : _theme.TextPrimary,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = primary ? _theme.Accent : _theme.Border;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyWin11WindowStyle(Handle, _isDark, _theme.DwmBorderColorRef);
        }
    }

    internal sealed class UpdateDialog : Form
    {
        public string DownloadedNewExePath { get; private set; }
        public bool ReadyToRestart { get; private set; }

        private readonly UpdateInfo _info;
        private readonly bool _isDark;
        private readonly ThemePalette _theme;
        private readonly Label _statusLabel;
        private readonly ProgressBar _progressBar;
        private readonly Button _updateBtn;
        private readonly Button _browserBtn;
        private readonly Button _laterBtn;
        private bool _downloading;

        public UpdateDialog(UpdateInfo info, bool isDark)
        {
            _info = info;
            _isDark = isDark;
            _theme = ThemePalette.ForMode(isDark);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "发现新版本";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel root = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 5,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(20, 18, 20, 18)
            };

            Label heading = new Label
            {
                Text = string.Format("瞬笺 BlinkNote {0} 已发布", info.TagName),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold),
                ForeColor = _theme.TextPrimary,
                Margin = new Padding(0, 0, 0, 6)
            };

            Label verInfo = new Label
            {
                Text = string.Format("当前版本：{0}  →  最新版本：{1}", UpdateChecker.CurrentVersionDisplay, info.TagName),
                AutoSize = true,
                ForeColor = _theme.Accent,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 10)
            };

            _statusLabel = new Label
            {
                Text = "点击「立即更新并重启」将自动下载最新单文件并无缝重启（你的所有笔记不会丢失）。",
                AutoSize = true,
                MaximumSize = new Size(410, 0),
                ForeColor = _theme.TextMuted,
                Margin = new Padding(0, 0, 0, 10)
            };

            _progressBar = new ProgressBar
            {
                Width = 410,
                Height = 14,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Visible = false,
                Margin = new Padding(0, 0, 0, 12)
            };

            TableLayoutPanel btnRow = new TableLayoutPanel
            {
                ColumnCount = 4,
                RowCount = 1,
                Dock = DockStyle.Fill,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0)
            };
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _browserBtn = CreateButton("前往发布页", false);
            _browserBtn.Click += delegate
            {
                try { Process.Start(_info.ReleasePageUrl); } catch { }
            };

            _laterBtn = CreateButton("稍后再说", false);
            _laterBtn.Margin = new Padding(0, 0, 8, 0);
            _laterBtn.DialogResult = DialogResult.Cancel;

            _updateBtn = CreateButton("立即更新并重启", true);
            _updateBtn.Click += OnStartUpdateClick;

            btnRow.Controls.Add(_browserBtn, 0, 0);
            btnRow.Controls.Add(_laterBtn, 2, 0);
            btnRow.Controls.Add(_updateBtn, 3, 0);

            root.Controls.Add(heading, 0, 0);
            root.Controls.Add(verInfo, 0, 1);
            root.Controls.Add(_statusLabel, 0, 2);
            root.Controls.Add(_progressBar, 0, 3);
            root.Controls.Add(btnRow, 0, 4);

            Controls.Add(root);
            CancelButton = _laterBtn;
        }

        private void OnStartUpdateClick(object sender, EventArgs e)
        {
            if (_downloading) return;
            _downloading = true;
            _updateBtn.Enabled = false;
            _laterBtn.Enabled = false;
            _progressBar.Visible = true;
            _progressBar.Style = ProgressBarStyle.Marquee;
            _statusLabel.Text = "正在下载 " + _info.TagName + " ...";
            _statusLabel.ForeColor = _theme.TextMuted;

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string path = UpdateChecker.DownloadUpdateFile(_info.DownloadUrl, delegate(int pct)
                    {
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke(new Action(delegate
                            {
                                _progressBar.Style = ProgressBarStyle.Continuous;
                                _progressBar.Value = Math.Max(0, Math.Min(100, pct));
                                _statusLabel.Text = string.Format("正在下载 {0} ... {1}%", _info.TagName, pct);
                            }));
                        }
                    });

                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new Action(delegate
                        {
                            DownloadedNewExePath = path;
                            ReadyToRestart = true;
                            DialogResult = DialogResult.OK;
                            Close();
                        }));
                    }
                }
                catch (Exception ex)
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new Action(delegate
                        {
                            _downloading = false;
                            _updateBtn.Enabled = true;
                            _laterBtn.Enabled = true;
                            _progressBar.Visible = false;
                            _statusLabel.Text = "自动下载失败：" + ex.Message + "（可点击左侧「前往发布页」手动下载）";
                            _statusLabel.ForeColor = _theme.SavingDot;
                        }));
                    }
                }
            });
        }

        private Button CreateButton(string text, bool primary)
        {
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(84, 32),
                Padding = new Padding(10, 2, 10, 2),
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? _theme.Accent : _theme.TabActiveBg,
                ForeColor = primary ? Color.White : _theme.TextPrimary,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = primary ? _theme.Accent : _theme.Border;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyWin11WindowStyle(Handle, _isDark, _theme.DwmBorderColorRef);
        }
    }

    internal sealed class UninstallDialog : Form
    {
        public bool DeleteNotes { get { return _chkDeleteNotes.Checked; } }

        private readonly bool _isDark;
        private readonly ThemePalette _theme;
        private readonly CheckBox _chkDeleteNotes;

        public UninstallDialog(UninstallSummary summary, bool isDark)
        {
            _isDark = isDark;
            _theme = ThemePalette.ForMode(isDark);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "卸载 瞬笺 BlinkNote";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            bool hasData = summary != null && (summary.NonEmptyNoteCount > 0 || summary.ImageCount > 0 || summary.HasUnsavedEdits);

            TableLayoutPanel root = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 5,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(20, 18, 20, 18)
            };

            Label heading = new Label
            {
                Text = "确定要彻底卸载 瞬笺 BlinkNote 吗？",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold),
                ForeColor = _theme.TextPrimary,
                Margin = new Padding(0, 0, 0, 8)
            };

            Label scopeLabel = new Label
            {
                Text = "卸载后将绿色清理程序文件、开机自启项、开始菜单快捷方式及本地配置，不留系统残留。",
                AutoSize = true,
                MaximumSize = new Size(430, 0),
                ForeColor = _theme.TextMuted,
                Margin = new Padding(0, 0, 0, 10)
            };

            // Data warning box if user has notes or unsaved content
            Panel warnPanel = new Panel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = _theme.TabActiveBg,
                Padding = new Padding(12, 10, 12, 10),
                Margin = new Padding(0, 0, 0, 12),
                Visible = hasData
            };
            warnPanel.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen pen = new Pen(_theme.SavingDot, 1.2f))
                {
                    pe.Graphics.DrawRectangle(pen, 0, 0, warnPanel.Width - 1, warnPanel.Height - 1);
                }
            };

            string warnText;
            string imgPart = (summary != null && summary.ImageCount > 0) ? string.Format(" 和 {0} 张暂存图片", summary.ImageCount) : "";
            if (summary != null && summary.HasUnsavedEdits)
            {
                warnText = string.Format(
                    "提醒：你当前有刚编辑尚未保存的笔记（共 {0} 篇含内容便签、约 {1} 字{2}）。\r\n如果还需要这些内容，请先点击下方「打开目录备份」再卸载！\r\n存放路径：{3}",
                    Math.Max(1, summary.NonEmptyNoteCount),
                    summary.TotalCharCount,
                    imgPart,
                    summary.NotesDir);
            }
            else if (summary != null && (summary.NonEmptyNoteCount > 0 || summary.ImageCount > 0))
            {
                warnText = string.Format(
                    "提醒：检测到你还有 {0} 篇含内容的便签（共 {1} 字）{2}。\r\n彻底卸载会删除这些内容，建议先备份重要文件。\r\n存放路径：{3}",
                    summary.NonEmptyNoteCount,
                    summary.TotalCharCount,
                    imgPart,
                    summary.NotesDir);
            }
            else
            {
                warnText = "";
            }

            Label warnLabel = new Label
            {
                Text = warnText,
                AutoSize = true,
                MaximumSize = new Size(406, 0),
                ForeColor = _theme.SavingDot,
                Font = new Font("Microsoft YaHei UI", 8.8f)
            };
            warnPanel.Controls.Add(warnLabel);

            _chkDeleteNotes = new CheckBox
            {
                Text = "同时删除全部本地笔记文件（彻底清理所有内容）",
                Checked = true,
                AutoSize = true,
                ForeColor = _theme.TextPrimary,
                Margin = new Padding(0, 0, 0, 16),
                Cursor = Cursors.Hand
            };

            TableLayoutPanel btnRow = new TableLayoutPanel
            {
                ColumnCount = 4,
                RowCount = 1,
                Dock = DockStyle.Fill,
                AutoSize = true,
                Margin = new Padding(0)
            };
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Button backupBtn = CreateButton("打开目录备份", false);
            backupBtn.Click += delegate
            {
                try
                {
                    string dir = summary != null ? summary.NotesDir : AppConfig.DefaultNotesDir;
                    Directory.CreateDirectory(dir);
                    Process.Start("explorer.exe", dir);
                }
                catch
                {
                }
            };

            Button cancelBtn = CreateButton("取消", false);
            cancelBtn.Margin = new Padding(0, 0, 8, 0);
            cancelBtn.DialogResult = DialogResult.Cancel;

            Button confirmBtn = CreateDangerButton("确认彻底卸载");
            confirmBtn.DialogResult = DialogResult.OK;

            btnRow.Controls.Add(backupBtn, 0, 0);
            btnRow.Controls.Add(cancelBtn, 2, 0);
            btnRow.Controls.Add(confirmBtn, 3, 0);

            root.Controls.Add(heading, 0, 0);
            root.Controls.Add(scopeLabel, 0, 1);
            root.Controls.Add(warnPanel, 0, 2);
            root.Controls.Add(_chkDeleteNotes, 0, 3);
            root.Controls.Add(btnRow, 0, 4);

            Controls.Add(root);
            CancelButton = cancelBtn;
        }

        private Button CreateButton(string text, bool primary)
        {
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(84, 32),
                Padding = new Padding(10, 2, 10, 2),
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? _theme.Accent : _theme.TabActiveBg,
                ForeColor = primary ? Color.White : _theme.TextPrimary,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = primary ? _theme.Accent : _theme.Border;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private Button CreateDangerButton(string text)
        {
            Color danger = Color.FromArgb(212, 66, 66);
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(104, 32),
                Padding = new Padding(10, 2, 10, 2),
                FlatStyle = FlatStyle.Flat,
                BackColor = danger,
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = danger;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyWin11WindowStyle(Handle, _isDark, _theme.DwmBorderColorRef);
        }
    }

    internal sealed class ImagePreviewDialog : Form
    {
        public bool DeleteRequested { get; private set; }
        public bool CopiedToClipboard { get; private set; }

        private readonly string _imagePath;
        private readonly bool _isDark;
        private readonly ThemePalette _theme;
        private Image _loadedImage;
        private readonly Label _infoLabel;

        public ImagePreviewDialog(string imagePath, bool isDark)
        {
            _imagePath = imagePath;
            _isDark = isDark;
            _theme = ThemePalette.ForMode(isDark);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "图片预览 · " + Path.GetFileName(imagePath);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.2f);
            KeyPreview = true;

            _loadedImage = NoteStore.LoadImageNoLock(imagePath);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int maxW = (int)(wa.Width * 0.78);
            int maxH = (int)(wa.Height * 0.78);
            int imgW = _loadedImage != null ? _loadedImage.Width : 480;
            int imgH = _loadedImage != null ? _loadedImage.Height : 320;
            double scale = Math.Min(1.0, Math.Min((double)(maxW - 40) / Math.Max(1, imgW), (double)(maxH - 96) / Math.Max(1, imgH)));
            int clientW = Math.Max(480, (int)(imgW * scale) + 32);
            int clientH = Math.Max(320, (int)(imgH * scale) + 84);
            ClientSize = new Size(Math.Min(maxW, clientW), Math.Min(maxH, clientH));
            MinimumSize = new Size(440, 280);

            Panel bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                Padding = new Padding(14, 10, 14, 10),
                BackColor = _theme.HeaderBg
            };
            bottomBar.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen pen = new Pen(_theme.Border, 1f))
                {
                    pe.Graphics.DrawLine(pen, 0, 0, bottomBar.Width, 0);
                }
            };

            _infoLabel = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0, 6, 0, 0),
                ForeColor = _theme.TextMuted,
                Text = _loadedImage != null ? string.Format("{0} × {1} px", _loadedImage.Width, _loadedImage.Height) : "无法加载图片"
            };

            FlowLayoutPanel actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0)
            };

            Button copyBtn = CreateButton("复制图片 (Ctrl+C)", true);
            copyBtn.Click += delegate { CopyImageNow(); };

            Button openSysBtn = CreateButton("系统查看", false);
            openSysBtn.Click += delegate
            {
                try { Process.Start(_imagePath); } catch { }
            };

            Button locateBtn = CreateButton("定位文件", false);
            locateBtn.Click += delegate
            {
                try { Process.Start("explorer.exe", "/select,\"" + _imagePath + "\""); } catch { }
            };

            Button delBtn = CreateDangerButton("删除");
            delBtn.Click += delegate
            {
                DeleteRequested = true;
                DialogResult = DialogResult.OK;
                Close();
            };

            actions.Controls.Add(copyBtn);
            actions.Controls.Add(openSysBtn);
            actions.Controls.Add(locateBtn);
            actions.Controls.Add(delBtn);

            bottomBar.Controls.Add(_infoLabel);
            bottomBar.Controls.Add(actions);

            PictureBox pic = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = _theme.WindowBg,
                Padding = new Padding(12),
                Image = _loadedImage
            };

            Controls.Add(pic);
            Controls.Add(bottomBar);

            Shown += delegate
            {
                BringToFront();
                NativeMethods.ForceForeground(Handle);
                Activate();
            };
        }

        private void CopyImageNow()
        {
            if (_loadedImage == null) return;
            try
            {
                Clipboard.SetImage(_loadedImage);
                CopiedToClipboard = true;
                _infoLabel.Text = "已复制到剪贴板，可直接 Ctrl+V 粘贴发送";
                _infoLabel.ForeColor = _theme.Accent;
            }
            catch
            {
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }
            if (keyData == (Keys.Control | Keys.C))
            {
                CopyImageNow();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (_loadedImage != null)
            {
                _loadedImage.Dispose();
                _loadedImage = null;
            }
        }

        private Button CreateButton(string text, bool primary)
        {
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(72, 30),
                Padding = new Padding(8, 2, 8, 2),
                Margin = new Padding(6, 0, 0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? _theme.Accent : _theme.TabActiveBg,
                ForeColor = primary ? Color.White : _theme.TextPrimary,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = primary ? _theme.Accent : _theme.Border;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private Button CreateDangerButton(string text)
        {
            Color danger = Color.FromArgb(212, 66, 66);
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(60, 30),
                Padding = new Padding(8, 2, 8, 2),
                Margin = new Padding(6, 0, 0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = danger,
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = danger;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyWin11WindowStyle(Handle, _isDark, _theme.DwmBorderColorRef);
        }
    }
}
