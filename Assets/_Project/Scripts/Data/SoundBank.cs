using System;
using UnityEngine;

namespace FotF.Data
{
    /// <summary>
    /// Звуки и музыка по id (GDD §10.3). Клипы — AI-генерация с коммерческой лицензией / лицензионные паки (запись в DECISIONS.md).
    /// Пустой клип — тишина без ошибок: код уже зовёт события, ассеты добавляются позже.
    /// </summary>
    [CreateAssetMenu(menuName = "FotF/Data/Sound Bank", fileName = "sound_bank")]
    public sealed class SoundBank : ScriptableObject
    {
        [Serializable]
        public sealed class Sfx
        {
            [Tooltip("hit, crit, kill, pickup_gold, pickup_weapon, chest_open, door_lock, door_open, dash, swap, forge_ritual, forge_done, jackpot, bomb, hero_hurt, hero_death, ui_click…")]
            public string id;
            public AudioClip[] clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Разброс высоты ±, чтобы повтор не резал слух")]
            [Range(0f, 0.3f)] public float pitchJitter = 0.05f;
        }

        [Serializable]
        public sealed class Music
        {
            [Tooltip("castle, refuge, prologue, boss_golem, forge, menu")]
            public string id;
            [Tooltip("Спокойный слой (коридоры)")] public AudioClip calm;
            [Tooltip("Барабаны — громче, когда двери заперты (GDD §10.3). Та же длина и темп, что calm")] public AudioClip drums;
        }

        public Sfx[] sfx = Array.Empty<Sfx>();
        public Music[] music = Array.Empty<Music>();
        [Tooltip("Время смены трека / слоя, с")] public float crossfadeSeconds = 1.5f;

        public Sfx FindSfx(string id) { foreach (var s in sfx) if (s != null && s.id == id) return s; return null; }
        public Music FindMusic(string id) { foreach (var m in music) if (m != null && m.id == id) return m; return null; }
    }
}
