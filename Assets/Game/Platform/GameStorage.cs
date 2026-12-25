using System.IO;
using UnityEngine;
using ZombieDefense.Sim;

namespace ZombieDefense.Platform
{
    /// <summary>Kayıt dosyasının telefondaki yeri.</summary>
    public static class GameStorage
    {
        public static readonly SaveFile Main = new SaveFile(Path.Combine(Application.persistentDataPath, "save.json"));
    }
}
