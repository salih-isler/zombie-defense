using UnityEngine;

namespace ZombieDefense.Platform
{
    /// <summary>Oyuncunun ayarları. Oyun kaydından ayrıdır; yeni oyun bunları silmez.</summary>
    public sealed class GameSettings
    {
        private readonly bool _keep; public bool Shake, Flash, Vibrate;
        /// <summary>keep false ise (deneme oyunu) diske dokunmaz.</summary>
        public GameSettings(bool keep) { _keep = keep; Shake = Load("sarsinti"); Flash = Load("parlama"); Vibrate = Load("titresim"); }
        private bool Load(string k) => !_keep || PlayerPrefs.GetInt(k, 1) == 1;
        public void Save() { if (!_keep) return; PlayerPrefs.SetInt("sarsinti", Shake ? 1 : 0); PlayerPrefs.SetInt("parlama", Flash ? 1 : 0); PlayerPrefs.SetInt("titresim", Vibrate ? 1 : 0); PlayerPrefs.Save(); }
    }
}
