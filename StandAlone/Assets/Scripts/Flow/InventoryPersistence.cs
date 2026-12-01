using System;
using System.IO;
using System.Threading.Tasks;

namespace Nightfall
{
    // SceneFlow is the single writer. Snapshot capture and publication run on Unity's main thread.
    internal sealed class InventoryPersistence
    {
        InventorySaveFile file;
        Task writing;
        bool dirty, unreadable, savedForQuit;
        public string Notice { get; private set; }

        readonly Action<string> logError;
        public InventoryPersistence(Action<string> logError) => this.logError = logError;

        public void Start(string directory)
        {
            file = new InventorySaveFile(Path.Combine(directory, "inventory.json"));
            try
            {
                InventorySession.Current = file.Read();
                if (file.RecoveredBackup) Notice = "已从备份恢复物品存档。";
            }
            catch (Exception error)
            {
                unreadable = true;
                Report("无法读取物品存档，已保护原文件。", error);
            }
        }

        public void Changed(bool inRaid)
        {
            if (!inRaid) dirty = true;
        }

        public void Update(bool inRaid)
        {
            if (file == null || unreadable) return;
            if (writing != null && (!writing.IsCompleted || !JoinWriter())) return;
            if (!dirty || inRaid) return;
            dirty = false;
            try
            {
                var snapshot = InventorySnapshot.Capture(InventorySession.Current);
                writing = Task.Run(() => file.Write(snapshot));
            }
            catch (Exception error) { Report("物品自动保存失败。", error); }
        }

        bool JoinWriter()
        {
            if (writing == null) return true;
            try { writing.GetAwaiter().GetResult(); return true; }
            catch (Exception error) { Report("物品自动保存失败。", error); return false; }
            finally { writing = null; }
        }

        public bool Transition(bool abandonRaid)
        {
            if (file == null) return true;
            if (unreadable) return false;
            JoinWriter();
            try
            {
                if (abandonRaid)
                    InventorySession.Current = file.Read();
                else
                    file.Write(InventorySnapshot.Capture(InventorySession.Current));
                dirty = false;
                Notice = null;
                return true;
            }
            catch (Exception error)
            {
                Report("无法完成物品存档，请检查磁盘后重试。", error);
                return false;
            }
        }

        public bool Quit(bool inRaid)
        {
            if (savedForQuit || unreadable) return true;
            if (inRaid) JoinWriter();
            savedForQuit = inRaid || Transition(false);
            return savedForQuit;
        }

        void Report(string message, Exception error)
        {
            Notice = message;
            logError(message + " " + error.Message);
        }
    }
}
