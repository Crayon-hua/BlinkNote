using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BlinkNote
{
    internal sealed class NoteItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool Dirty { get; set; }

        public NoteItem(string id, string title, string content, DateTime createdAt, DateTime updatedAt)
        {
            Id = id;
            Title = title;
            Content = content ?? "";
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
            Dirty = false;
        }
    }

    internal sealed class NoteStore
    {
        private string _notesDir;
        private string _indexPath;
        public List<NoteItem> Notes { get; private set; }
        public string NotesDir { get { return _notesDir; } }

        public NoteStore(string notesDir)
        {
            _notesDir = notesDir;
            _indexPath = Path.Combine(_notesDir, "_tabs.tsv");
            Notes = new List<NoteItem>();
        }

        public void ChangeDirectory(string newDir, bool copyExisting)
        {
            if (string.IsNullOrWhiteSpace(newDir)) return;
            string oldDir = _notesDir;
            SaveAllDirty();
            Directory.CreateDirectory(newDir);

            if (copyExisting && !string.Equals(Path.GetFullPath(oldDir), Path.GetFullPath(newDir), StringComparison.OrdinalIgnoreCase))
            {
                foreach (NoteItem item in Notes)
                {
                    string target = Path.Combine(newDir, item.Id + ".txt");
                    if (!File.Exists(target))
                    {
                        try { File.WriteAllText(target, item.Content ?? "", new UTF8Encoding(false)); } catch { }
                    }
                }
                string oldIndex = Path.Combine(oldDir, "_tabs.tsv");
                string newIndex = Path.Combine(newDir, "_tabs.tsv");
                if (File.Exists(oldIndex) && !File.Exists(newIndex))
                {
                    try { File.Copy(oldIndex, newIndex, false); } catch { }
                }
            }

            _notesDir = newDir;
            _indexPath = Path.Combine(_notesDir, "_tabs.tsv");
            Load();
        }

        public void Load()
        {
            Directory.CreateDirectory(_notesDir);
            Notes.Clear();

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (File.Exists(_indexPath))
            {
                try
                {
                    string[] lines = File.ReadAllLines(_indexPath, Encoding.UTF8);
                    foreach (string line in lines)
                    {
                        if (string.IsNullOrEmpty(line)) continue;
                        string[] parts = line.Split('\t');
                        string id = parts[0].Trim();
                        string title = parts.Length > 1 ? parts[1].Trim() : "便签";
                        if (id.Length == 0 || seen.Contains(id)) continue;

                        string filePath = GetNotePath(id);
                        bool fileExists = File.Exists(filePath);
                        string content = fileExists ? ReadTextSafe(filePath) : "";

                        DateTime createdAt = fileExists ? SafeGetCreationTime(filePath) : DateTime.Now;
                        DateTime updatedAt = fileExists ? SafeGetLastWriteTime(filePath) : createdAt;

                        long cTicks;
                        long uTicks;
                        if (parts.Length >= 3 && long.TryParse(parts[2].Trim(), out cTicks) && cTicks > 0)
                        {
                            try { createdAt = new DateTime(cTicks, DateTimeKind.Local); } catch { }
                        }
                        if (parts.Length >= 4 && long.TryParse(parts[3].Trim(), out uTicks) && uTicks > 0)
                        {
                            try { updatedAt = new DateTime(uTicks, DateTimeKind.Local); } catch { }
                        }

                        Notes.Add(new NoteItem(id, title.Length > 0 ? title : "便签", content, createdAt, updatedAt));
                        seen.Add(id);
                    }
                }
                catch
                {
                }
            }

            // Pick up any stray .txt files dropped in the notes folder
            try
            {
                string[] files = Directory.GetFiles(_notesDir, "*.txt");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string file in files)
                {
                    string id = Path.GetFileNameWithoutExtension(file);
                    if (string.IsNullOrEmpty(id) || seen.Contains(id)) continue;
                    DateTime c = SafeGetCreationTime(file);
                    DateTime u = SafeGetLastWriteTime(file);
                    Notes.Add(new NoteItem(id, id, ReadTextSafe(file), c, u));
                    seen.Add(id);
                }
            }
            catch
            {
            }

            if (Notes.Count == 0)
            {
                NoteItem first = CreateNote("随手记");
                first.Content = "";
                SaveNote(first);
            }
        }

        public NoteItem CreateNote(string title)
        {
            DateTime now = DateTime.Now;
            string id = now.ToString("yyyyMMdd_HHmmss_") + Guid.NewGuid().ToString("N").Substring(0, 4);
            string finalTitle = string.IsNullOrWhiteSpace(title) ? ("便签 " + (Notes.Count + 1)) : title.Trim();
            NoteItem item = new NoteItem(id, finalTitle, "", now, now);
            Notes.Add(item);
            SaveNote(item);
            SaveIndex();
            return item;
        }

        public void RenameNote(NoteItem item, string newTitle)
        {
            if (item == null) return;
            string cleaned = (newTitle ?? "").Replace("\t", " ").Replace("\r", "").Replace("\n", "").Trim();
            if (cleaned.Length == 0) return;
            item.Title = cleaned;
            item.UpdatedAt = DateTime.Now;
            SaveIndex();
        }

        public void DeleteNote(NoteItem item)
        {
            if (item == null) return;
            Notes.Remove(item);
            try
            {
                string path = GetNotePath(item.Id);
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
            }

            if (Notes.Count == 0)
            {
                CreateNote("随手记");
            }
            else
            {
                SaveIndex();
            }
        }

        public void SaveNote(NoteItem item)
        {
            if (item == null) return;
            try
            {
                Directory.CreateDirectory(_notesDir);
                string path = GetNotePath(item.Id);
                string tmpPath = path + ".tmp";
                File.WriteAllText(tmpPath, item.Content ?? "", new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    File.Replace(tmpPath, path, null);
                }
                else
                {
                    File.Move(tmpPath, path);
                }
                if (item.Dirty)
                {
                    item.UpdatedAt = DateTime.Now;
                }
                item.Dirty = false;
            }
            catch
            {
                try
                {
                    File.WriteAllText(GetNotePath(item.Id), item.Content ?? "", new UTF8Encoding(false));
                    if (item.Dirty)
                    {
                        item.UpdatedAt = DateTime.Now;
                    }
                    item.Dirty = false;
                }
                catch
                {
                }
            }
        }

        public void SaveAllDirty()
        {
            bool anySaved = false;
            foreach (NoteItem item in Notes)
            {
                if (item.Dirty)
                {
                    SaveNote(item);
                    anySaved = true;
                }
            }
            if (anySaved)
            {
                SaveIndex();
            }
        }

        public void SaveIndex()
        {
            try
            {
                Directory.CreateDirectory(_notesDir);
                StringBuilder sb = new StringBuilder();
                foreach (NoteItem item in Notes)
                {
                    sb.Append(item.Id);
                    sb.Append('\t');
                    sb.Append(item.Title);
                    sb.Append('\t');
                    sb.Append(item.CreatedAt.Ticks);
                    sb.Append('\t');
                    sb.AppendLine(item.UpdatedAt.Ticks.ToString());
                }
                File.WriteAllText(_indexPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public string GetNotePath(string id)
        {
            return Path.Combine(_notesDir, id + ".txt");
        }

        private static string ReadTextSafe(string path)
        {
            try
            {
                return File.ReadAllText(path, Encoding.UTF8);
            }
            catch
            {
                return "";
            }
        }

        private static DateTime SafeGetCreationTime(string path)
        {
            try { return File.GetCreationTime(path); } catch { return DateTime.Now; }
        }

        private static DateTime SafeGetLastWriteTime(string path)
        {
            try { return File.GetLastWriteTime(path); } catch { return DateTime.Now; }
        }
    }
}
