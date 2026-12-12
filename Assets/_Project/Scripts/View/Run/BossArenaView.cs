using System;
using FotF.View.Boss;
using FotF.View.Heroes;
using FotF.View.World;
using UnityEngine;

namespace FotF.View.Run
{
    /// <summary>Арена Голема: точка входа героя, двери, босс. Бой начинается, когда герой зашёл в триггер арены.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class BossArenaView : MonoBehaviour
    {
        [SerializeField] Transform heroEntry;
        [SerializeField] BossGolemController boss;
        [SerializeField] DoorView[] doors = Array.Empty<DoorView>();
        [SerializeField] Transform rewardPoint;

        public BossGolemController Boss => boss;
        public Vector3 HeroEntry => heroEntry ? heroEntry.position : transform.position;
        public Vector3 RewardPoint => rewardPoint ? rewardPoint.position : transform.position;
        public event Action Started;

        void OnTriggerEnter2D(Collider2D other)
        {
            var hero = other.GetComponentInParent<HeroController>();
            if (hero == null || boss == null || boss.Started) return;
            foreach (var d in doors) if (d) d.SetLocked(true);
            boss.Begin(hero);
            Started?.Invoke();
        }

        public void Unlock() { foreach (var d in doors) if (d) d.SetLocked(false); }
    }
}
