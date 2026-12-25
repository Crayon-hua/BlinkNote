using System;
using System.Drawing;
using System.Windows.Forms;

namespace BlinkNote
{
    internal sealed class HotkeyDialog : Form
    {
        public uint SelectedModifiers { get; private set; }
        public uint SelectedKey { get; private set; }

        private readonly Label _previewLabel;
        private readonly Label _hintLabel;
        private readonly Button _okButton;
        private readonly Button _cancelButton;
        private readonly Button _resetButton;
        private readonly ThemePalette _theme;

        public HotkeyDialog(uint currentModifiers, uint currentKey, bool isDark)
        {
            SelectedModifiers = currentModifiers;
            SelectedKey = currentKey;
            _theme = ThemePalette.ForMode(isDark);

            Text = "设置全局呼出快捷键";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(340, 175);
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            KeyPreview = true;
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);

            Label titleLabel = new Label
            {
                Text = "请直接按下想要的组合键（需包含 Ctrl / Alt / Shift / Win）：",
                Location = new Point(18, 16),
                Size = new Size(304, 24),
                ForeColor = _theme.TextMuted
            };

            _previewLabel = new Label
            {
                Text = AppConfig.FormatHotkey(SelectedModifiers, (Keys)SelectedKey),
                Location = new Point(18, 46),
                Size = new Size(304, 42),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                BackColor = _theme.TabActiveBg,
                ForeColor = _theme.Accent,
                BorderStyle = BorderStyle.FixedSingle
            };

            _hintLabel = new Label
            {
                Text = "示例：Alt + Q、Alt + ~、Ctrl + Alt + N",
                Location = new Point(18, 95),
                Size = new Size(304, 20),
                ForeColor = _theme.TextMuted,
                Font = new Font("Microsoft YaHei UI", 8.5f)
            };

            _resetButton = CreateFlatButton("恢复默认", new Point(18, 128), new Size(84, 30), false);
            _resetButton.Click += delegate
            {
                SelectedModifiers = NativeMethods.MOD_ALT;
                SelectedKey = (uint)Keys.Q;
                UpdatePreview("已恢复默认快捷键");
            };

            _cancelButton = CreateFlatButton("取消", new Point(156, 128), new Size(78, 30), false);
            _cancelButton.DialogResult = DialogResult.Cancel;

            _okButton = CreateFlatButton("确定", new Point(244, 128), new Size(78, 30), true);
            _okButton.DialogResult = DialogResult.OK;

            Controls.Add(titleLabel);
            Controls.Add(_previewLabel);
            Controls.Add(_hintLabel);
            Controls.Add(_resetButton);
            Controls.Add(_cancelButton);
            Controls.Add(_okButton);

            NativeMethods.ApplyWin11WindowStyle(Handle, isDark, _theme.DwmBorderColorRef);
        }

        private Button CreateFlatButton(string text, Point location, Size size, bool primary)
        {
            Button btn = new Button
            {
                Text = text,
                Location = location,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? _theme.Accent : _theme.TabActiveBg,
                ForeColor = primary ? Color.White : _theme.TextPrimary,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btn.FlatAppearance.BorderColor = primary ? _theme.Accent : _theme.Border;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;

            if (e.KeyCode == Keys.Escape && e.Modifiers == Keys.None)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.Menu ||
                e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin)
            {
                return;
            }

            uint mods = 0;
            if (e.Control) mods |= NativeMethods.MOD_CONTROL;
            if (e.Alt) mods |= NativeMethods.MOD_ALT;
            if (e.Shift) mods |= NativeMethods.MOD_SHIFT;

            if (mods == 0)
            {
                _hintLabel.Text = "请至少搭配 Ctrl、Alt 或 Shift 使用";
                return;
            }

            SelectedModifiers = mods;
            SelectedKey = (uint)e.KeyCode;
            UpdatePreview("按下「确定」生效");
        }

        private void UpdatePreview(string hint)
        {
            _previewLabel.Text = AppConfig.FormatHotkey(SelectedModifiers, (Keys)SelectedKey);
            _hintLabel.Text = hint;
        }
    }

    internal sealed class RenameTabDialog : Form
    {
        public string NewTitle { get { return _input.Text.Trim(); } }
        private readonly TextBox _input;

        public RenameTabDialog(string currentTitle, bool isDark)
        {
            ThemePalette theme = ThemePalette.ForMode(isDark);
            Text = "重命名便签";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(300, 120);
            BackColor = theme.WindowBg;
            ForeColor = theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);

            _input = new TextBox
            {
                Text = currentTitle ?? "",
                Location = new Point(18, 22),
                Size = new Size(264, 28),
                BackColor = theme.TabActiveBg,
                ForeColor = theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle
            };
            _input.SelectAll();

            Button cancelBtn = new Button
            {
                Text = "取消",
                Location = new Point(128, 70),
                Size = new Size(72, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = theme.TabActiveBg,
                ForeColor = theme.TextPrimary,
                DialogResult = DialogResult.Cancel
            };
            cancelBtn.FlatAppearance.BorderColor = theme.Border;

            Button okBtn = new Button
            {
                Text = "确定",
                Location = new Point(210, 70),
                Size = new Size(72, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = theme.Accent,
                ForeColor = Color.White,
                DialogResult = DialogResult.OK
            };
            okBtn.FlatAppearance.BorderColor = theme.Accent;

            Controls.Add(_input);
            Controls.Add(cancelBtn);
            Controls.Add(okBtn);

            AcceptButton = okBtn;
            CancelButton = cancelBtn;

            NativeMethods.ApplyWin11WindowStyle(Handle, isDark, theme.DwmBorderColorRef);
        }
    }
}
