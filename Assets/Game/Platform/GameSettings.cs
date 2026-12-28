using UnityEngine;

namespace ZombieDefense.Platform
{
    /// <summary>Oyuncunun ayarları. Oyun kaydından ayrıdır; yeni oyun bunları silmez.</summary>
    public sealed class GameSettings
    {
        private readonly bool _keep; public bool Sound, Shake, Flash, Vibrate;
        /// <summary>keep false ise (deneme oyunu) diske dokunmaz.</summary>
        public GameSettings(bool keep) { _keep = keep; Sound = Load("ses"); Shake = Load("sarsinti"); Flash = Load("parlama"); Vibrate = Load("titresim"); }
        private bool Load(string k) => !_keep || PlayerPrefs.GetInt(k, 1) == 1;
        public void Save() { if (!_keep) return; PlayerPrefs.SetInt("ses", Sound ? 1 : 0); PlayerPrefs.SetInt("sarsinti", Shake ? 1 : 0); PlayerPrefs.SetInt("parlama", Flash ? 1 : 0); PlayerPrefs.SetInt("titresim", Vibrate ? 1 : 0); PlayerPrefs.Save(); }
    }
}
