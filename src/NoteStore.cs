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
        public bool Dirty { get; set; }

        public NoteItem(string id, string title, string content)
        {
            Id = id;
            Title = title;
            Content = content ?? "";
            Dirty = false;
        }
    }

    internal sealed class NoteStore
    {
        private readonly string _notesDir;
        private readonly string _indexPath;
        public List<NoteItem> Notes { get; private set; }

        public NoteStore()
        {
            _notesDir = AppConfig.NotesDir;
            _indexPath = Path.Combine(_notesDir, "_tabs.tsv");
            Notes = new List<NoteItem>();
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
                        int tab = line.IndexOf('\t');
                        string id = tab > 0 ? line.Substring(0, tab).Trim() : line.Trim();
                        string title = tab > 0 ? line.Substring(tab + 1).Trim() : "便签";
                        if (id.Length == 0 || seen.Contains(id)) continue;

                        string filePath = GetNotePath(id);
                        string content = File.Exists(filePath) ? ReadTextSafe(filePath) : "";
                        Notes.Add(new NoteItem(id, title.Length > 0 ? title : "便签", content));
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
                    Notes.Add(new NoteItem(id, id, ReadTextSafe(file)));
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
            string id = DateTime.Now.ToString("yyyyMMdd_HHmmss_") + Guid.NewGuid().ToString("N").Substring(0, 4);
            string finalTitle = string.IsNullOrWhiteSpace(title) ? ("便签 " + (Notes.Count + 1)) : title.Trim();
            NoteItem item = new NoteItem(id, finalTitle, "");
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
                item.Dirty = false;
            }
            catch
            {
                try
                {
                    File.WriteAllText(GetNotePath(item.Id), item.Content ?? "", new UTF8Encoding(false));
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
                    sb.AppendLine(item.Title);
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
    }
}
