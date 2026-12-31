using System;
using System.IO;
using UnityEngine;

namespace PomodoroGarden
{
    public static class SaveFile
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "garden.json");

        public static SaveData Load()
        {
            foreach (var path in new[] { FilePath, FilePath + ".bak" })
            {
                try
                {
                    if (File.Exists(path) && JsonUtility.FromJson<SaveData>(File.ReadAllText(path)) is SaveData d) return d;
                }
                catch (Exception e) { Debug.LogWarning("[Save] could not read " + path + ": " + e.Message); }
            }
            return new SaveData();
        }

        public static void Save(SaveData data)
        {
            try
            {
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, FilePath + ".bak");
                else File.Move(tmp, FilePath);
            }
            catch (Exception e) { Debug.LogError("[Save] failed: " + e.Message); }
        }
    }
}
