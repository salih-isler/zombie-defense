using System.Collections.Generic;
using UnityEngine;

namespace ZombieDefense.View
{
    public enum Sound { Tabanca, Tufek, Sapan, Inilti, Olum, Odun, Devrilme, Kaya, Darbe, Kirilma, Yikim, Altin, Dugme, Seviye, Gece, Pompali, Agir, Patlama }

    /// <summary>Sesler Resources/Sesler altındadır: ad_1, ad_2... çeşitlerdir. Aynı ses üst üste yığılmaz; kaynak yetmezse yeni ses atlanır.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private sealed class Entry { public AudioClip[] Clips; public float Volume, Gap, Next; public int Max, Last = -1; }
        // ses: düzey, iki çalış arası en az süre (sn), aynı anda en çok kaç tane
        private static readonly (Sound s, float volume, float gap, int max)[] Table =
        {
            (Sound.Tabanca, 0.5f, 0.06f, 3), (Sound.Tufek, 0.6f, 0.08f, 3), (Sound.Sapan, 0.3f, 0.08f, 2), (Sound.Inilti, 0.4f, 0.6f, 2), (Sound.Olum, 0.4f, 0.15f, 2), (Sound.Odun, 0.45f, 0.08f, 2), (Sound.Devrilme, 0.7f, 0.3f, 2), (Sound.Kaya, 0.35f, 0.08f, 2),
            (Sound.Darbe, 0.5f, 0.12f, 2), (Sound.Kirilma, 0.7f, 0.15f, 2), (Sound.Yikim, 0.9f, 1f, 1), (Sound.Altin, 0.22f, 0.09f, 2), (Sound.Dugme, 0.4f, 0.03f, 2), (Sound.Seviye, 0.45f, 0.5f, 1), (Sound.Gece, 0.6f, 1f, 1), (Sound.Pompali, 0.6f, 0.1f, 2), (Sound.Agir, 0.42f, 0.09f, 4), (Sound.Patlama, 0.75f, 0.12f, 3)
        };
        private readonly Entry[] _all = new Entry[Table.Length]; private readonly AudioSource[] _pool = new AudioSource[16]; private readonly int[] _playing = new int[16];
        private AudioSource _day, _night, _fire; private float _dayTo, _nightTo, _fireTo; private CameraRig _rig;
        /// <summary>Kaç kez çalındığı; deneme oyunu denetler.</summary>
        public readonly int[] Played = new int[Table.Length];

        public static SoundPlayer Create(CameraRig rig)
        {
            var p = new GameObject("Sesler").AddComponent<SoundPlayer>(); p._rig = rig;
            foreach (var t in Table) { var list = new List<AudioClip>(); string name = t.s.ToString().ToLowerInvariant(); for (int i = 1; ; i++) { var c = Resources.Load<AudioClip>($"Sesler/{name}_{i}"); if (c == null) break; list.Add(c); } if (list.Count == 0) Debug.LogError("Ses yok: " + name); p._all[(int)t.s] = new Entry { Clips = list.ToArray(), Volume = t.volume, Gap = t.gap, Max = t.max }; }
            for (int i = 0; i < p._pool.Length; i++) p._pool[i] = p.Source();
            p._day = p.Loop("gunduz_ortam"); p._night = p.Loop("gece_ortam"); p._fire = p.Loop("ates"); return p;
        }
        private AudioSource Source() { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; return a; }
        private AudioSource Loop(string name) { var a = Source(); a.clip = Resources.Load<AudioClip>("Sesler/" + name); if (a.clip == null) Debug.LogError("Ses yok: " + name); a.loop = true; a.volume = 0; a.Play(); return a; }

        public void Play(Sound s) => Play(s, 1f, 0f);
        /// <summary>Haritadaki ses: ekranın yanındaysa o taraftan, uzaktaysa kısık gelir.</summary>
        public void Play(Sound s, Vector3 at, float volume = 1f) { Hear(at, out float near, out float pan); Play(s, volume * near, pan); }
        private void Hear(Vector3 at, out float near, out float pan) { var d = at - _rig.FocusPoint; near = Mathf.Clamp01(1.25f - Mathf.Sqrt(d.x * d.x + d.z * d.z) / 45f) * Mathf.Lerp(1f, 0.65f, Mathf.InverseLerp(_rig.MinDistance, _rig.MaxDistance, _rig.ZoomDistance)); pan = Mathf.Clamp(d.x / 30f, -0.6f, 0.6f); }

        private void Play(Sound s, float volume, float pan)
        {
            var e = _all[(int)s]; if (e.Clips.Length == 0 || volume < 0.05f || Time.unscaledTime < e.Next) return;
            int free = -1, same = 0; for (int i = 0; i < _pool.Length; i++) if (!_pool[i].isPlaying) free = i; else if (_playing[i] == (int)s) same++;
            if (free < 0 || same >= e.Max) return;
            int k = Random.Range(0, e.Clips.Length); if (k == e.Last) k = (k + 1) % e.Clips.Length; e.Last = k; e.Next = Time.unscaledTime + e.Gap; Played[(int)s]++;
            var a = _pool[free]; _playing[free] = (int)s; a.clip = e.Clips[k]; a.volume = e.Volume * volume * Random.Range(0.88f, 1f); a.pitch = s == Sound.Dugme ? 1f : Random.Range(0.95f, 1.05f); a.panStereo = pan; a.Play();
        }

        /// <summary>Gündüz kuşlar, gece cırcır böcekleri; ateş yanıyorsa çıtırtısı.</summary>
        public void Ambience(bool night, bool fire, Vector3 fireAt) { _dayTo = night ? 0f : 0.35f; _nightTo = night ? 0.4f : 0f; Hear(fireAt, out float near, out float pan); _fireTo = fire ? 0.5f * near : 0f; _fire.panStereo = pan; }
        private void Update() { float k = Time.unscaledDeltaTime * 0.2f; _day.volume = Mathf.MoveTowards(_day.volume, _dayTo, k); _night.volume = Mathf.MoveTowards(_night.volume, _nightTo, k); _fire.volume = Mathf.MoveTowards(_fire.volume, _fireTo, k * 2f); }
        public (float day, float night, float fire) Loops => (_day.volume, _night.volume, _fire.volume);
    }
}
