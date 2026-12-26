using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace TodoApp
{
    public sealed class LoadResult
    {
        public List<TodoItem> Items { get; set; }
        public string Warning { get; set; }
    }

    public sealed class TodoStore
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private readonly string _directoryPath;
        private readonly string _filePath;

        public string DirectoryPath { get { return _directoryPath; } }
        public string FilePath { get { return _filePath; } }

        public TodoStore(string customDirectory)
        {
            if (!string.IsNullOrWhiteSpace(customDirectory))
            {
                _directoryPath = Path.GetFullPath(customDirectory);
            }
            else
            {
                _directoryPath = ResolveDefaultDirectory();
            }
            _filePath = Path.Combine(_directoryPath, "todos.json");
        }

        public static string ResolveDefaultDirectory()
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrWhiteSpace(documents))
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (!string.IsNullOrWhiteSpace(profile))
                {
                    documents = Path.Combine(profile, "Documents");
                }
                else
                {
                    documents = Environment.ExpandEnvironmentVariables("%USERPROFILE%\\Documents");
                }
            }
            return Path.Combine(documents, "TodoApp");
        }

        public string DisplayPath
        {
            get
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (!string.IsNullOrWhiteSpace(profile) &&
                    _filePath.StartsWith(profile, StringComparison.OrdinalIgnoreCase))
                {
                    string trimmed = _filePath.Substring(profile.Length).TrimStart('\\', '/');
                    return trimmed;
                }
                return _filePath;
            }
        }

        public LoadResult Load()
        {
            LoadResult result = new LoadResult();
            result.Items = new List<TodoItem>();

            try
            {
                EnsureDirectory();
            }
            catch (Exception ex)
            {
                result.Warning = "Could not create folder: " + ex.Message;
                return result;
            }

            if (!File.Exists(_filePath))
            {
                try
                {
                    Save(result.Items);
                }
                catch (Exception ex)
                {
                    result.Warning = "Could not initialize todos.json: " + ex.Message;
                }
                return result;
            }

            try
            {
                string raw = File.ReadAllText(_filePath, Utf8NoBom);
                result.Items = JsonCodec.Deserialize(raw);
            }
            catch (Exception ex)
            {
                string backupPath = CreateCorruptBackup();
                if (backupPath != null)
                {
                    result.Warning = "Corrupt todos.json backed up to " + Path.GetFileName(backupPath) + " (" + ex.Message + ")";
                }
                else
                {
                    result.Warning = "Could not read todos.json: " + ex.Message;
                }
            }

            return result;
        }

        public void Save(IList<TodoItem> items)
        {
            EnsureDirectory();
            string json = JsonCodec.Serialize(items);
            string tempPath = _filePath + ".tmp";

            int maxAttempts = 4;
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    using (FileStream fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] bytes = Utf8NoBom.GetBytes(json);
                        fs.Write(bytes, 0, bytes.Length);
                        fs.Flush(true);
                    }

                    if (File.Exists(_filePath))
                    {
                        try
                        {
                            File.Replace(tempPath, _filePath, null, true);
                        }
                        catch (PlatformNotSupportedException)
                        {
                            File.Delete(_filePath);
                            File.Move(tempPath, _filePath);
                        }
                        catch (IOException)
                        {
                            File.Delete(_filePath);
                            File.Move(tempPath, _filePath);
                        }
                    }
                    else
                    {
                        File.Move(tempPath, _filePath);
                    }
                    return;
                }
                catch (Exception)
                {
                    if (attempt == maxAttempts)
                    {
                        TryDeleteTemp(tempPath);
                        throw;
                    }
                    Thread.Sleep(60 * attempt);
                }
            }
        }

        private void EnsureDirectory()
        {
            if (!Directory.Exists(_directoryPath))
            {
                Directory.CreateDirectory(_directoryPath);
            }
        }

        private string CreateCorruptBackup()
        {
            try
            {
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string backup = Path.Combine(_directoryPath, "todos.corrupt-" + stamp + ".json.bak");
                File.Copy(_filePath, backup, true);
                return backup;
            }
            catch
            {
                return null;
            }
        }

        private static void TryDeleteTemp(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }
    }
}
