using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Nightfall
{
    public sealed class InventorySaveFile
    {
        readonly string path;
        bool preserveBackup;
        public bool RecoveredBackup => preserveBackup;

        public InventorySaveFile(string path) => this.path = Path.GetFullPath(path);

        public PlayerInventory Read()
        {
            string backup = path + ".bak";
            preserveBackup = false;
            if (!File.Exists(path) && !File.Exists(backup)) return new PlayerInventory();
            try { return ReadSnapshot(path); }
            catch (Exception error) when (!(error is NotSupportedException) && File.Exists(backup))
            {
                var recovered = ReadSnapshot(backup);
                preserveBackup = true;
                return recovered;
            }
        }

        static PlayerInventory ReadSnapshot(string file)
        {
            var document = JObject.Parse(File.ReadAllText(file));
            if ((int?)document["Version"] > 1)
                throw new NotSupportedException("存档来自更新的游戏版本。");
            return document.ToObject<InventorySnapshot>().Restore();
        }

        public void Write(InventorySnapshot snapshot)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                {
                    JsonSerializer.CreateDefault().Serialize(writer, snapshot);
                    writer.Flush();
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(temp, path, preserveBackup ? null : path + ".bak");
                else File.Move(temp, path);
                preserveBackup = false;
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
