using FotF.Data;
using FotF.View.Run;
using UnityEngine;

namespace FotF.View.Audio
{
    /// <summary>
    /// Музыка и звуки (GDD §10.3): трек биома в 2 слоях — спокойный в коридорах + барабаны при запирании дверей; отдельные треки
    /// босса и кузницы; переходы без стыков (кроссфейд, слои синхронны). SFX — по id из SoundBank. Громкость — настройки игрока.
    /// Объект с этим компонентом и 5 AudioSource (2 пары слоёв + SFX) лежит в каждой сцене.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        [SerializeField] SoundBank bank;
        [Tooltip("Трек сцены при старте: castle / refuge / prologue / menu")]
        [SerializeField] string startMusic = "castle";
        [Tooltip("Две пары источников для кроссфейда: [0,1] — calm/drums текущего, [2,3] — следующего")]
        [SerializeField] AudioSource[] layers = new AudioSource[4];
        [SerializeField] AudioSource sfxSource;

        static AudioDirector _current;
        int _front;                      // 0 или 2 — какая пара играет
        float _fade = 1f, _drums, _drumsTarget;
        string _musicId, _baseId;

        void Awake() { _current = this; }
        void OnDestroy() { if (_current == this) _current = null; }

        void Start()
        {
            foreach (var l in layers) if (l) { l.loop = true; l.volume = 0f; }
            PlayMusic(startMusic);
        }

        /// <summary>Основной трек сцены/этапа (биом, босс).</summary>
        public static void PlayMusic(string id) { if (_current) { _current._baseId = id; _current.Switch(id); } }

        /// <summary>Временный трек поверх основного (ритуал кузницы); Restore — вернуть основной.</summary>
        public static void PlayOver(string id) { if (_current) _current.Switch(id); }
        public static void Restore() { if (_current && _current._baseId != null) _current.Switch(_current._baseId); }

        /// <summary>Двери заперты / открыты: слой барабанов громче / тише.</summary>
        public static void Combat(bool on) { if (_current) _current._drumsTarget = on ? 1f : 0f; }

        public static void Sfx(string id) { if (_current) _current.PlaySfx(id); }

        void Switch(string id)
        {
            if (id == _musicId || bank == null) return;
            var m = bank.FindMusic(id);
            _musicId = id;
            if (m == null) return;
            int back = _front == 0 ? 2 : 0;
            Set(layers[back], m.calm); Set(layers[back + 1], m.drums);
            _front = back; _fade = 0f;
        }

        static void Set(AudioSource s, AudioClip c)
        {
            if (!s) return;
            s.clip = c; s.time = 0f;
            if (c) s.Play(); else s.Stop();
        }

        void PlaySfx(string id)
        {
            if (bank == null || !sfxSource) return;
            var s = bank.FindSfx(id);
            if (s == null || s.clips.Length == 0) return;
            var clip = s.clips[Random.Range(0, s.clips.Length)];
            if (!clip) return;
            sfxSource.pitch = 1f + Random.Range(-s.pitchJitter, s.pitchJitter);
            sfxSource.PlayOneShot(clip, s.volume * GameSession.Settings.SfxVolume);
        }

        void Update()
        {
            float cross = bank ? Mathf.Max(0.01f, bank.crossfadeSeconds) : 1f;
            float dt = Time.unscaledDeltaTime;            // музыка не замирает на микропаузах и в паузе
            _fade = Mathf.MoveTowards(_fade, 1f, dt / cross);
            _drums = Mathf.MoveTowards(_drums, _drumsTarget, dt / cross);
            float music = GameSession.Settings.MusicVolume;
            int back = _front == 0 ? 2 : 0;
            Vol(_front, _fade * music, _drums);
            Vol(back, (1f - _fade) * music, _drums);
        }

        void Vol(int pair, float v, float drums)
        {
            if (layers.Length < pair + 2) return;
            if (layers[pair]) layers[pair].volume = v;
            if (layers[pair + 1]) layers[pair + 1].volume = v * drums;
        }
    }
}
