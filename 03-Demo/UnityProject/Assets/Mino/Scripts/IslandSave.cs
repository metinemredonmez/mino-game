using System;
using System.IO;
using UnityEngine;

namespace MinoIsland
{
    public static class IslandSave
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "mino-v1.json");
        public static bool IsVolatile { get; private set; }

        static IslandState Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var model = JsonUtility.FromJson<IslandState>(File.ReadAllText(path));
                return model != null && model.Valid() ? model : null;
            }
            catch (Exception) { return null; }
        }

        public static IslandState Load() =>
            Read(FilePath) ?? Read(FilePath + ".tmp") ?? Read(FilePath + ".bak") ?? new IslandState();

        public static void Save(IslandState state, bool reset = false)
        {
            if (!state.Valid()) throw new InvalidOperationException("Geçersiz ada kaydı.");
            try
            {
                string path = FilePath, temp = path + ".tmp", backup = path + ".bak";
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temp, JsonUtility.ToJson(state));
                if (Read(temp) == null) throw new IOException();
                if (Read(path) != null && !reset) File.Copy(path, backup, true);
                File.Delete(path);
                File.Move(temp, path);
                if (reset) File.Copy(path, backup, true);
                IsVolatile = false;
            }
            catch (Exception)
            {
                IsVolatile = true;
                Debug.LogWarning("Ada kaydedilemedi. Bu oturumda ilerleme bellekte kalacak.");
            }
        }
    }
}
