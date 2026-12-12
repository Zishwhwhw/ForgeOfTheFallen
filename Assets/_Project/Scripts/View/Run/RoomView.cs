using System;
using System.Collections.Generic;
using FotF.Logic.Combat;
using FotF.State;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using FotF.View.World;
using UnityEngine;
using FotF.Utils.Localization;

namespace FotF.View.Run
{
    /// <summary>
    /// Шаблон комнаты (префаб): пол/стены, 4 гнезда дверей (у каждого — DoorView и глухая стена), точки спавна, сундука, портала.
    /// RunBuilder ставит комнату на сетку этажа и включает нужные двери. Бой — волны из RoomNode через Encounter (Logic).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class RoomView : MonoBehaviour
    {
        [Serializable]
        public sealed class Socket
        {
            public DoorSides side;
            [Tooltip("Точка на краю комнаты, к которой пристыкуется коридор")]
            public Transform anchor;
            public DoorView door;
            [Tooltip("Глухая стена на месте двери, когда двери нет")]
            public GameObject wall;
        }

        [Header("Шаблон")]
        [Tooltip("Для каких типов комнат подходит шаблон")]
        public RoomType[] types = { RoomType.Combat };
        public RoomSize size = RoomSize.Medium;

        [Header("Гнёзда и точки")]
        [SerializeField] Socket[] sockets = Array.Empty<Socket>();
        [SerializeField] Transform[] spawnPoints = Array.Empty<Transform>();
        [SerializeField] Transform chestPoint;
        [SerializeField] Transform portalPoint;
        [Tooltip("Визуал модификаторов: тьма, лава… (включается, если у комнаты модификатор с тем же индексом в RoomModifier)")]
        [SerializeField] GameObject[] modifierVisuals = Array.Empty<GameObject>();

        public RoomNode Node { get; private set; }
        public EncounterState Encounter { get; } = new EncounterState();
        public Vector3 ChestPoint => chestPoint ? chestPoint.position : transform.position;
        public Vector3 PortalPoint => portalPoint ? portalPoint.position : transform.position;
        public bool Fighting => Encounter.Phase == EncounterPhase.Fighting || Encounter.Phase == EncounterPhase.BetweenWaves;

        public event Action<RoomView> HeroEntered;
        public event Action<RoomView> Cleared;
        public event Action<EnemyController> EnemySpawned;
        public event Action<EnemyController> EnemyKilled;
        public event Action<string> Announce;

        HeroController _hero;
        float _waveDelay = 1f;
        int _spawnCursor;
        readonly List<EnemyController> _alive = new List<EnemyController>();

        public bool Fits(RoomType t) => Array.IndexOf(types, t) >= 0;

        public Vector3 Anchor(DoorSides side)
        {
            foreach (var s in sockets) if (s.side == side && s.anchor) return s.anchor.position;
            return transform.position;
        }

        public void Setup(RoomNode node, float waveDelay)
        {
            Node = node; _waveDelay = waveDelay;
            name = $"Room {node.Id} {node.Type}";
            foreach (var s in sockets)
            {
                bool open = (node.Doors & s.side) != 0;
                if (s.wall) s.wall.SetActive(!open);
                if (s.door) { s.door.gameObject.SetActive(open); s.door.SetLocked(false); }
            }
            for (int i = 0; i < modifierVisuals.Length; i++) if (modifierVisuals[i]) modifierVisuals[i].SetActive((int)node.Modifier == i && i != 0);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var hero = other.GetComponentInParent<HeroController>();
            if (hero == null) return;
            _hero = hero;
            HeroEntered?.Invoke(this);
        }

        /// <summary>Начать бой: двери запираются, волны по очереди.</summary>
        public void StartFight()
        {
            if (Node == null || !Node.HasFight || Encounter.Phase != EncounterPhase.NotStarted) return;
            Handle(FotF.Logic.Combat.Encounter.Start(Encounter, Node.Waves.Count));
        }

        void Update()
        {
            if (Node == null || !Fighting) return;
            Handle(FotF.Logic.Combat.Encounter.Tick(Encounter, Node.Waves.Count, _waveDelay, Time.deltaTime));
        }

        void Handle(EncounterEvent e)
        {
            switch (e)
            {
                case EncounterEvent.LockDoors:
                    SetDoorsLocked(true);
                    FotF.View.Audio.AudioDirector.Combat(true); FotF.View.Audio.AudioDirector.Sfx("door_lock");
                    if (Node.Modifier == RoomModifier.LavaFloor) ArmLava();
                    Announce?.Invoke(Loc.T("room.locked"));
                    break;
                case EncounterEvent.SpawnWave:
                    SpawnWave(Node.Waves[Encounter.WaveIndex]);
                    if (Node.Waves.Count > 1) Announce?.Invoke(Loc.T("room.wave", Encounter.WaveIndex + 1, Node.Waves.Count));
                    break;
                case EncounterEvent.Cleared:
                    SetDoorsLocked(false);
                    FotF.View.Audio.AudioDirector.Combat(false); FotF.View.Audio.AudioDirector.Sfx("door_open");
                    Cleared?.Invoke(this);
                    break;
            }
        }

        /// <summary>«Пол — лава» (GDD §8.1): зоны лавы лежат в объекте модификатора LavaFloor, загораются с запиранием дверей.</summary>
        void ArmLava()
        {
            int i = (int)RoomModifier.LavaFloor;
            if (i >= modifierVisuals.Length || !modifierVisuals[i]) return;
            foreach (var z in modifierVisuals[i].GetComponentsInChildren<FotF.View.World.Hazards.HazardZoneView>()) z.Arm();
        }

        public void SetDoorsLocked(bool locked)
        {
            foreach (var s in sockets) if (s.door && s.door.gameObject.activeSelf) s.door.SetLocked(locked);
        }

        void SpawnWave(Wave wave)
        {
            var ctx = CombatContext.Current;
            int spawned = 0;
            foreach (var g in wave.Groups)
            {
                var prefab = ctx ? ctx.EnemyPrefab(g.EnemyId) : null;
                if (prefab == null) { Debug.LogError($"[Room] нет префаба для {g.EnemyId} (CombatContext → Enemy Prefabs)", this); continue; }
                for (int i = 0; i < g.Count; i++)
                {
                    var point = spawnPoints.Length > 0 ? spawnPoints[_spawnCursor++ % spawnPoints.Length].position : transform.position;
                    var e = Instantiate(prefab, point + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.4f), Quaternion.identity, transform);
                    Track(e);
                    spawned++;
                }
            }
            FotF.Logic.Combat.Encounter.OnWaveSpawned(Encounter, spawned);
        }

        /// <summary>Посчитать врага в бою комнаты (волна, дети слизня, подмога капитана, мимик).</summary>
        public void Track(EnemyController e)
        {
            e.SetTarget(_hero);
            _alive.Add(e);
            e.Died += OnDied;
            e.ChildSpawned += child => { Track(child); FotF.Logic.Combat.Encounter.OnWaveSpawned(Encounter, 1); };
            EnemySpawned?.Invoke(e);
        }

        void OnDied(EnemyController e)
        {
            _alive.Remove(e);
            FotF.Logic.Combat.Encounter.OnEnemyDied(Encounter);
            EnemyKilled?.Invoke(e);
        }

        /// <summary>Бой вне волн (мимик, нападение на торговца): запереть двери и ждать смерти всех отслеживаемых.</summary>
        public void StartAdHocFight(EnemyController e)
        {
            if (Encounter.Phase == EncounterPhase.NotStarted) { Encounter.Phase = EncounterPhase.Fighting; SetDoorsLocked(true); }
            else if (Encounter.Phase == EncounterPhase.Cleared) { Encounter.Phase = EncounterPhase.Fighting; SetDoorsLocked(true); }
            Track(e);
            FotF.Logic.Combat.Encounter.OnWaveSpawned(Encounter, 1);
            Encounter.WaveIndex = Mathf.Max(Encounter.WaveIndex, Node != null ? Node.Waves.Count - 1 : 0);
        }
    }
}
