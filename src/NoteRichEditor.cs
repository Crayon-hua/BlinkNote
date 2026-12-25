using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace BlinkNote
{
    internal sealed class NoteRichEditor : RichTextBox
    {
        private const int WM_SETREDRAW = 0x000B;
        private const int EM_GETSCROLLPOS = 0x04DD;
        private const int EM_SETSCROLLPOS = 0x04DE;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref POINT lParam);

        private bool _hasInlineImages;
        private bool _internalUpdating;

        public bool IsInternalUpdating { get { return _internalUpdating; } }

        public NoteRichEditor()
        {
            BorderStyle = BorderStyle.None;
            Multiline = true;
            WordWrap = true;
            AcceptsTab = true;
            DetectUrls = false;
            HideSelection = false;
            ScrollBars = RichTextBoxScrollBars.Vertical;
            EnableAutoDragDrop = false;
            AutoWordSelection = false;
            ShortcutsEnabled = true;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                if (LoadLibrary("msftedit.dll") != IntPtr.Zero)
                {
                    cp.ClassName = "RICHEDIT50W";
                }
                return cp;
            }
        }

        public void BeginSilentUpdate()
        {
            if (IsHandleCreated)
            {
                NativeMethods.SendMessage(Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            }
        }

        public void EndSilentUpdate()
        {
            if (IsHandleCreated)
            {
                NativeMethods.SendMessage(Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
                Invalidate();
            }
        }

        public void ApplyEditorColors(Color bg, Color fg, Font font)
        {
            _internalUpdating = true;
            BeginSilentUpdate();
            int selStart = SelectionStart;
            int selLen = SelectionLength;
            POINT scroll = GetScrollPos();
            try
            {
                BackColor = bg;
                ForeColor = fg;
                Font = font;
                if (TextLength > 0)
                {
                    SelectAll();
                    SelectionColor = fg;
                    SelectionFont = font;
                }
                Select(Math.Min(selStart, TextLength), Math.Min(selLen, Math.Max(0, TextLength - selStart)));
                SelectionColor = fg;
                SelectionFont = font;
                SetScrollPos(scroll);
            }
            finally
            {
                EndSilentUpdate();
                _internalUpdating = false;
            }
        }

        public void LoadNoteContent(NoteItem note, NoteStore store, Color fg, Font font)
        {
            _internalUpdating = true;
            BeginSilentUpdate();
            try
            {
                Clear();
                ForeColor = fg;
                Font = font;
                SelectionColor = fg;
                SelectionFont = font;
                _hasInlineImages = false;

                string content = note != null ? (note.Content ?? "") : "";
                HashSet<string> referenced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                int maxW = Math.Max(220, Math.Min(360, ClientSize.Width > 80 ? ClientSize.Width - 36 : 340));
                int maxH = 260;

                MatchCollection matches = InlineImageHelper.InlineImageTagRegex.Matches(content);
                if (matches.Count == 0)
                {
                    if (content.Length > 0)
                    {
                        SelectedText = content.Replace("\r\n", "\n");
                    }
                }
                else
                {
                    int cursor = 0;
                    foreach (Match m in matches)
                    {
                        if (m.Index > cursor)
                        {
                            string chunk = content.Substring(cursor, m.Index - cursor).Replace("\r\n", "\n");
                            SelectionStart = TextLength;
                            SelectionLength = 0;
                            SelectionColor = fg;
                            SelectionFont = font;
                            SelectedText = chunk;
                        }

                        string fileName = m.Groups[1].Value.Trim();
                        string fullPath = store != null ? store.GetImagePath(fileName) : "";
                        if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
                        {
                            referenced.Add(fileName);
                            InsertInlineImageInternal(fileName, fullPath, maxW, maxH, fg, font);
                        }
                        else
                        {
                            SelectionStart = TextLength;
                            SelectionLength = 0;
                            SelectionColor = fg;
                            SelectionFont = font;
                            SelectedText = m.Value;
                        }
                        cursor = m.Index + m.Length;
                    }
                    if (cursor < content.Length)
                    {
                        string tail = content.Substring(cursor).Replace("\r\n", "\n");
                        SelectionStart = TextLength;
                        SelectionLength = 0;
                        SelectionColor = fg;
                        SelectionFont = font;
                        SelectedText = tail;
                    }
                }

                // Backward-compatibility: display any legacy v1.4.0 images not yet tagged inline
                if (note != null && store != null && note.ImageFiles.Count > 0)
                {
                    foreach (string imgFile in note.ImageFiles)
                    {
                        if (referenced.Contains(imgFile)) continue;
                        string fullPath = store.GetImagePath(imgFile);
                        if (!File.Exists(fullPath)) continue;
                        if (TextLength > 0 && !Text.EndsWith("\n"))
                        {
                            SelectionStart = TextLength;
                            SelectionLength = 0;
                            SelectionColor = fg;
                            SelectionFont = font;
                            SelectedText = "\n";
                        }
                        InsertInlineImageInternal(imgFile, fullPath, maxW, maxH, fg, font);
                    }
                }

                SelectionStart = TextLength;
                SelectionLength = 0;
                SelectionColor = fg;
                SelectionFont = font;
            }
            finally
            {
                EndSilentUpdate();
                _internalUpdating = false;
            }
        }

        public bool InsertInlineImageAtCaret(string fileName, string fullPath, Color fg, Font font)
        {
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath)) return false;

            int maxW = Math.Max(220, Math.Min(360, ClientSize.Width > 80 ? ClientSize.Width - 36 : 340));
            int maxH = 260;

            _internalUpdating = true;
            BeginSilentUpdate();
            try
            {
                int pos = SelectionStart;
                string txt = Text;

                // Put image cleanly on its own line if caret is right after text on the same line
                if (pos > 0 && txt[pos - 1] != '\n')
                {
                    SelectionColor = fg;
                    SelectionFont = font;
                    SelectedText = "\n";
                }

                bool ok = InsertInlineImageInternal(fileName, fullPath, maxW, maxH, fg, font);
                if (ok)
                {
                    SelectionColor = fg;
                    SelectionFont = font;
                    SelectedText = "\n";
                }
                return ok;
            }
            finally
            {
                EndSilentUpdate();
                _internalUpdating = false;
            }
        }

        private bool InsertInlineImageInternal(string fileName, string fullPath, int maxW, int maxH, Color fg, Font font)
        {
            int dispW;
            int dispH;
            byte[] taggedPng = InlineImageHelper.BuildTaggedPreviewPng(fullPath, fileName, maxW, maxH, out dispW, out dispH);
            if (taggedPng == null) return false;

            string rtf = InlineImageHelper.BuildInlinePngRtf(taggedPng, dispW, dispH);
            SelectedRtf = rtf;
            SelectionColor = fg;
            SelectionFont = font;
            _hasInlineImages = true;
            return true;
        }

        public string SerializeToMarkdownText()
        {
            string raw = Text ?? "";
            if (!_hasInlineImages)
            {
                return raw.Replace("\r\n", "\n").Replace("\n", "\r\n");
            }

            _internalUpdating = true;
            BeginSilentUpdate();
            int oldStart = SelectionStart;
            int oldLen = SelectionLength;
            POINT scroll = GetScrollPos();
            int foundImages = 0;

            try
            {
                StringBuilder sb = new StringBuilder(raw.Length + 64);
                int lastCopied = 0;

                for (int i = 0; i < raw.Length; i++)
                {
                    if (raw[i] == ' ')
                    {
                        Select(i, 1);
                        if ((SelectionType & RichTextBoxSelectionTypes.Object) != 0)
                        {
                            string fn = InlineImageHelper.ExtractFileNameFromObjectRtf(SelectedRtf);
                            if (!string.IsNullOrEmpty(fn))
                            {
                                if (i > lastCopied)
                                {
                                    sb.Append(raw.Substring(lastCopied, i - lastCopied));
                                }
                                sb.Append(InlineImageHelper.FormatImageTag(fn));
                                lastCopied = i + 1;
                                foundImages++;
                            }
                        }
                    }
                }

                if (lastCopied < raw.Length)
                {
                    sb.Append(raw.Substring(lastCopied));
                }

                _hasInlineImages = foundImages > 0;
                Select(Math.Min(oldStart, TextLength), Math.Min(oldLen, Math.Max(0, TextLength - oldStart)));
                SetScrollPos(scroll);

                return sb.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n");
            }
            finally
            {
                EndSilentUpdate();
                _internalUpdating = false;
            }
        }

        public int CountInlineImagesFast()
        {
            if (!_hasInlineImages) return 0;
            string raw = Text ?? "";
            int count = 0;

            _internalUpdating = true;
            BeginSilentUpdate();
            int oldStart = SelectionStart;
            int oldLen = SelectionLength;
            POINT scroll = GetScrollPos();
            try
            {
                for (int i = 0; i < raw.Length; i++)
                {
                    if (raw[i] == ' ')
                    {
                        Select(i, 1);
                        if ((SelectionType & RichTextBoxSelectionTypes.Object) != 0) count++;
                    }
                }
                _hasInlineImages = count > 0;
                Select(Math.Min(oldStart, TextLength), Math.Min(oldLen, Math.Max(0, TextLength - oldStart)));
                SetScrollPos(scroll);
            }
            finally
            {
                EndSilentUpdate();
                _internalUpdating = false;
            }
            return count;
        }

        public string GetInlineImageAtPoint(Point clientPt, out int objectCharIndex)
        {
            objectCharIndex = -1;
            if (!_hasInlineImages || TextLength == 0) return null;

            int idx = GetCharIndexFromPosition(clientPt);
            int[] candidates = new int[] { idx, idx - 1 };

            _internalUpdating = true;
            BeginSilentUpdate();
            int oldStart = SelectionStart;
            int oldLen = SelectionLength;
            POINT scroll = GetScrollPos();
            try
            {
                string raw = Text;
                foreach (int c in candidates)
                {
                    if (c < 0 || c >= raw.Length || raw[c] != ' ') continue;
                    Select(c, 1);
                    if ((SelectionType & RichTextBoxSelectionTypes.Object) != 0)
                    {
                        string fn = InlineImageHelper.ExtractFileNameFromObjectRtf(SelectedRtf);
                        if (!string.IsNullOrEmpty(fn))
                        {
                            objectCharIndex = c;
                            Select(Math.Min(oldStart, TextLength), Math.Min(oldLen, Math.Max(0, TextLength - oldStart)));
                            SetScrollPos(scroll);
                            return fn;
                        }
                    }
                }
                Select(Math.Min(oldStart, TextLength), Math.Min(oldLen, Math.Max(0, TextLength - oldStart)));
                SetScrollPos(scroll);
            }
            finally
            {
                EndSilentUpdate();
                _internalUpdating = false;
            }
            return null;
        }

        public void RemoveInlineImageAt(int objectCharIndex)
        {
            if (objectCharIndex < 0 || objectCharIndex >= TextLength) return;
            Select(objectCharIndex, 1);
            SelectedText = "";
        }

        public string GetPlainTextWithoutImages()
        {
            string md = SerializeToMarkdownText();
            string stripped = InlineImageHelper.InlineImageTagRegex.Replace(md, "");
            return stripped.Trim('\r', '\n');
        }

        public void PastePlainText(string text, Color fg, Font font)
        {
            if (string.IsNullOrEmpty(text)) return;
            SelectionColor = fg;
            SelectionFont = font;
            SelectedText = text;
        }

        private POINT GetScrollPos()
        {
            POINT pt = new POINT();
            if (IsHandleCreated)
            {
                SendMessage(Handle, EM_GETSCROLLPOS, IntPtr.Zero, ref pt);
            }
            return pt;
        }

        private void SetScrollPos(POINT pt)
        {
            if (IsHandleCreated)
            {
                SendMessage(Handle, EM_SETSCROLLPOS, IntPtr.Zero, ref pt);
            }
        }
    }
}
