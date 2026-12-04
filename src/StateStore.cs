using System;
using System.IO;
using System.Runtime.Serialization.Json;

namespace DesktopTodo
{
    public sealed class StateStore
    {
        public string DirectoryPath { get; private set; }
        public string FilePath { get { return Path.Combine(DirectoryPath, "tasks.json"); } }
        public string RecoveryNotice { get; private set; }

        public StateStore(string directory) { DirectoryPath = Path.GetFullPath(directory); }

        private AppState Read(string path)
        {
            using (FileStream stream = File.OpenRead(path))
            {
                AppState value = (AppState)new DataContractJsonSerializer(typeof(AppState)).ReadObject(stream);
                if (value == null) throw new InvalidDataException("数据文件为空。");
                value.Validate();
                return value;
            }
        }

        public AppState Load()
        {
            Directory.CreateDirectory(DirectoryPath);
            if (!File.Exists(FilePath))
            {
                if (File.Exists(FilePath + ".bak")) return Recover(new FileNotFoundException());
                return new AppState();
            }
            try { return Read(FilePath); }
            catch (Exception original)
            {
                if (original is UnauthorizedAccessException) throw;
                return Recover(original);
            }
        }

        private AppState Recover(Exception original)
        {
            AppState backup;
            try { backup = Read(FilePath + ".bak"); }
            catch { throw new InvalidDataException("任务文件无法读取，备份也不可用。原文件已保留，请检查 Data 文件夹。", original); }
            string saved = FilePath + ".damaged-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
            if (File.Exists(FilePath)) File.Copy(FilePath, saved, false);
            // Restore through a separate file without replacing the known-good backup.
            string pending = FilePath + ".recovery-" + Guid.NewGuid().ToString("N");
            File.Copy(FilePath + ".bak", pending);
            if (File.Exists(FilePath)) File.Replace(pending, FilePath, null);
            else File.Move(pending, FilePath);
            RecoveryNotice = "已从上一次备份恢复；损坏文件已留在 Data 文件夹。";
            return backup;
        }

        public void Save(AppState state)
        {
            state.Validate();
            Directory.CreateDirectory(DirectoryPath);
            string pending = Path.Combine(DirectoryPath, ".save-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    new DataContractJsonSerializer(typeof(AppState)).WriteObject(stream, state);
                    stream.Flush(true);
                }
                if (File.Exists(FilePath)) File.Replace(pending, FilePath, FilePath + ".bak", true);
                else File.Move(pending, FilePath);
            }
            finally { if (File.Exists(pending)) File.Delete(pending); }
        }
    }
}
