using System;
using System.Collections.Generic;
using System.Text;

namespace BlinkNote
{
    internal sealed class SearchMatch
    {
        public NoteItem Note { get; set; }
        public int Start { get; set; }
        public int Length { get; set; }
    }

    internal static class EditorHelpers
    {
        private const string UncheckedBox = "\u2610 "; // ☐ 
        private const string CheckedBox = "\u2611 ";   // ☑ 

        public static string ToggleTodoLines(string text, int selStart, int selLength, out int newSelStart, out int newSelLength)
        {
            text = text ?? "";
            int safeStart = Math.Max(0, Math.Min(selStart, text.Length));
            int safeEnd = Math.Max(safeStart, Math.Min(safeStart + Math.Max(0, selLength), text.Length));

            // Expand to full line boundaries
            int lineStart = safeStart;
            while (lineStart > 0 && text[lineStart - 1] != '\n') lineStart--;

            int lineEnd = safeEnd;
            // If multi-line selection ends right at start of a new line, don't include that next line
            if (safeEnd > safeStart && safeEnd > 0 && text[safeEnd - 1] == '\n')
            {
                lineEnd = safeEnd - 1;
                if (lineEnd > lineStart && text[lineEnd - 1] == '\r') lineEnd--;
            }
            else
            {
                while (lineEnd < text.Length && text[lineEnd] != '\r' && text[lineEnd] != '\n') lineEnd++;
            }

            string block = text.Substring(lineStart, lineEnd - lineStart);
            string[] rawLines = block.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
            bool usesCrLf = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0 || text.Length == 0;
            string sep = usesCrLf ? "\r\n" : "\n";

            StringBuilder replaced = new StringBuilder();
            for (int i = 0; i < rawLines.Length; i++)
            {
                if (i > 0) replaced.Append(sep);
                replaced.Append(ToggleSingleTodoLine(rawLines[i]));
            }

            string newBlock = replaced.ToString();
            string result = text.Substring(0, lineStart) + newBlock + text.Substring(lineEnd);

            if (rawLines.Length == 1 && selLength == 0)
            {
                int delta = newBlock.Length - block.Length;
                newSelStart = Math.Max(lineStart, Math.Min(result.Length, safeStart + delta));
                newSelLength = 0;
            }
            else
            {
                newSelStart = lineStart;
                newSelLength = newBlock.Length;
            }
            return result;
        }

        private static string ToggleSingleTodoLine(string line)
        {
            int indent = 0;
            while (indent < line.Length && (line[indent] == ' ' || line[indent] == '\t')) indent++;
            string prefix = line.Substring(0, indent);
            string rest = line.Substring(indent);

            if (rest.StartsWith(UncheckedBox))
            {
                return prefix + CheckedBox + rest.Substring(UncheckedBox.Length);
            }
            if (rest.StartsWith(CheckedBox))
            {
                return prefix + UncheckedBox + rest.Substring(CheckedBox.Length);
            }
            if (rest.StartsWith("- [ ] "))
            {
                return prefix + "- [x] " + rest.Substring(6);
            }
            if (rest.StartsWith("- [x] ") || rest.StartsWith("- [X] "))
            {
                return prefix + "- [ ] " + rest.Substring(6);
            }
            return prefix + UncheckedBox + rest;
        }

        public static bool HandleTodoEnter(string text, int caretPos, out string newText, out int newCaretPos)
        {
            newText = text;
            newCaretPos = caretPos;
            if (string.IsNullOrEmpty(text) || caretPos < 0 || caretPos > text.Length) return false;

            int lineStart = caretPos;
            while (lineStart > 0 && text[lineStart - 1] != '\n') lineStart--;

            int lineEnd = caretPos;
            while (lineEnd < text.Length && text[lineEnd] != '\r' && text[lineEnd] != '\n') lineEnd++;

            string line = text.Substring(lineStart, lineEnd - lineStart);
            int indent = 0;
            while (indent < line.Length && (line[indent] == ' ' || line[indent] == '\t')) indent++;
            string indentStr = line.Substring(0, indent);
            string rest = line.Substring(indent);

            string marker = null;
            string nextMarker = null;
            if (rest.StartsWith(UncheckedBox)) { marker = UncheckedBox; nextMarker = UncheckedBox; }
            else if (rest.StartsWith(CheckedBox)) { marker = CheckedBox; nextMarker = UncheckedBox; }
            else if (rest.StartsWith("- [ ] ")) { marker = "- [ ] "; nextMarker = "- [ ] "; }
            else if (rest.StartsWith("- [x] ") || rest.StartsWith("- [X] ")) { marker = rest.Substring(0, 6); nextMarker = "- [ ] "; }

            if (marker == null) return false;

            // Only handle when caret is at or after the marker
            int afterMarkerPos = lineStart + indent + marker.Length;
            if (caretPos < afterMarkerPos) return false;

            string contentAfterMarker = rest.Substring(marker.Length);
            if (contentAfterMarker.Trim().Length == 0 && caretPos == lineEnd)
            {
                // Empty todo item -> clear prefix cleanly instead of adding another empty todo
                newText = text.Substring(0, lineStart) + indentStr + text.Substring(lineEnd);
                newCaretPos = lineStart + indentStr.Length;
                return true;
            }

            string insertion = "\r\n" + indentStr + nextMarker;
            newText = text.Substring(0, caretPos) + insertion + text.Substring(caretPos);
            newCaretPos = caretPos + insertion.Length;
            return true;
        }

        public static string ExtractUrlAtIndex(string text, int charIndex)
        {
            if (string.IsNullOrEmpty(text) || charIndex < 0 || charIndex >= text.Length) return null;
            if (IsUrlBoundary(text[charIndex])) return null;

            int start = charIndex;
            while (start > 0 && !IsUrlBoundary(text[start - 1])) start--;

            int end = charIndex;
            while (end < text.Length && !IsUrlBoundary(text[end])) end++;

            string token = text.Substring(start, end - start);

            // Strip leading wrappers like (, [, <, quotes
            while (token.Length > 0 && "([<\"'`\u3010\uff08".IndexOf(token[0]) >= 0)
            {
                token = token.Substring(1);
            }

            int schemeIdx = token.IndexOf("https://", StringComparison.OrdinalIgnoreCase);
            if (schemeIdx < 0) schemeIdx = token.IndexOf("http://", StringComparison.OrdinalIgnoreCase);
            if (schemeIdx < 0) return null;
            if (schemeIdx > 0) token = token.Substring(schemeIdx);

            // Trim common trailing punctuation
            while (token.Length > 0 && ".,;:!?)]}>\"'`\u3002\uff0c\uff1b\uff1a\uff01\uff1f\u3011\uff09".IndexOf(token[token.Length - 1]) >= 0)
            {
                token = token.Substring(0, token.Length - 1);
            }

            if (token.Length <= "http://".Length) return null;

            Uri uri;
            if (Uri.TryCreate(token, UriKind.Absolute, out uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                return uri.AbsoluteUri;
            }
            return null;
        }

        private static bool IsUrlBoundary(char c)
        {
            return char.IsWhiteSpace(c) || c == '\r' || c == '\n' || c > 0x7E || c == '<' || c == '>' || c == '"' || c == '\'';
        }

        public static List<SearchMatch> FindMatches(List<NoteItem> notes, NoteItem activeNote, string query, bool allNotes)
        {
            List<SearchMatch> matches = new List<SearchMatch>();
            if (string.IsNullOrEmpty(query)) return matches;

            List<NoteItem> targets = new List<NoteItem>();
            if (allNotes && notes != null)
            {
                if (activeNote != null) targets.Add(activeNote);
                foreach (NoteItem n in notes)
                {
                    if (n != activeNote) targets.Add(n);
                }
            }
            else if (activeNote != null)
            {
                targets.Add(activeNote);
            }

            foreach (NoteItem note in targets)
            {
                // Replace inline image tags with single placeholder space so indices match NoteRichEditor.Text
                string content = InlineImageHelper.InlineImageTagRegex.Replace(
                    (note.Content ?? "").Replace("\r\n", "\n"),
                    " ");
                int idx = 0;
                while (idx <= content.Length - query.Length)
                {
                    int found = content.IndexOf(query, idx, StringComparison.OrdinalIgnoreCase);
                    if (found < 0) break;
                    matches.Add(new SearchMatch { Note = note, Start = found, Length = query.Length });
                    idx = found + Math.Max(1, query.Length);
                }
            }

            return matches;
        }

        public static string FormatShortTime(DateTime dt)
        {
            DateTime now = DateTime.Now;
            if (dt.Date == now.Date)
            {
                return dt.ToString("HH:mm");
            }
            if (dt.Year == now.Year)
            {
                return dt.ToString("MM-dd HH:mm");
            }
            return dt.ToString("yyyy-MM-dd");
        }
    }
}
