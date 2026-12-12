using System;
using FotF.Data;
using FotF.Logic.Prologue;
using FotF.Utils.Localization;
using FotF.View.Cameras;
using FotF.View.Combat;
using FotF.View.Heroes;
using FotF.View.UI;
using FotF.View.UI.Localization;
using FotF.View.World;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FotF.View.Run
{
    /// <summary>
    /// Пролог (GDD §2.2, §2.5, п.140): 5 комнат обучения без сюжета — 1 ходьба и прицел, 2 стрельба по манекену и смена оружия,
    /// 3 dash через провал/шипы, 4 бой (RoomController с волной), 5 первый сплав в кузнице → портал в убежище.
    /// Двери между комнатами открываются по PrologueTracker. Сцена Prologue собирается в редакторе.
    /// </summary>
    public sealed class PrologueDirector : MonoBehaviour
    {
        [SerializeField] CombatContext combat;
        [Tooltip("Герой пролога — Рыцарь со вторым оружием (для смены и сплава)")]
        [SerializeField] HeroController heroPrefab;
        [SerializeField] Transform heroSpawn;
        [SerializeField] AimCameraFollow cameraFollow;
        [SerializeField] HeroHudView hud;
        [Tooltip("Подсказка текущего шага")]
        [SerializeField] TextMeshProUGUI hintText;
        [Tooltip("Двери после комнат 1–4 (индекс = номер пройденной комнаты)")]
        [SerializeField] DoorView[] gates = Array.Empty<DoorView>();
        [SerializeField] RoomController fightRoom;
        [SerializeField] ForgeView forge;
        [SerializeField] PortalView exitPortal;
        [Tooltip("Сколько пройти шагом в первой комнате, юниты (раскладка уровня)")]
        [SerializeField] float moveDistance = 6f;

        PrologueTracker _t;
        HeroController _hero;
        Vector3 _lastPos;
        float _walked;

        void Start()
        {
            LocTables.Ensure(combat ? combat.Database : null);
            _t = new PrologueTracker();
            _t.RoomCompleted += OnRoomCompleted;

            _hero = Instantiate(heroPrefab, heroSpawn ? heroSpawn.position : Vector3.zero, Quaternion.identity);
            _hero.RestartSceneOnDeath = true;              // запасной путь, если смерть всё же случится
            _hero.Immortal = true;                         // в обучении герой не умирает (решение владельца 13.12)
            _hero.Dashed += () => Report(PrologueEvent.Dashed);
            _hero.Swapped += () => Report(PrologueEvent.Swapped);
            _lastPos = _hero.transform.position;
            if (cameraFollow) { cameraFollow.SetTarget(_hero); cameraFollow.Snap(); }
            if (hud) hud.Bind(_hero);

            foreach (var g in gates) if (g) g.SetLocked(true);
            TrainingDummyView.Hit += OnDummyHit;
            if (fightRoom) fightRoom.Cleared += OnFightCleared;
            if (forge) forge.Fused += OnFused;
            if (exitPortal) { exitPortal.gameObject.SetActive(false); exitPortal.Used += Finish; }
            Loc.Changed += Hint;
            Hint();
        }

        void OnDestroy()
        {
            TrainingDummyView.Hit -= OnDummyHit;
            Loc.Changed -= Hint;
        }

        void Update()
        {
            if (_hero == null || _t.Finished || _t.Current != PrologueStep.Move) return;
            _walked += Vector3.Distance(_hero.transform.position, _lastPos);
            _lastPos = _hero.transform.position;
            if (_walked >= moveDistance) Report(PrologueEvent.Moved);
        }

        /// <summary>Шаги внутри одной комнаты (манекен → смена оружия) тоже меняют подсказку, не только переход в новую комнату.</summary>
        void Report(PrologueEvent e) { _t.Report(e); Hint(); }

        void OnDummyHit(TrainingDummyView _) => Report(PrologueEvent.HitDummy);
        void OnFightCleared() => Report(PrologueEvent.RoomCleared);
        void OnFused(FotF.Logic.Fusion.FusionResult r, FotF.State.WeaponInstance a, FotF.State.WeaponInstance b) => Report(PrologueEvent.Fused);

        void OnRoomCompleted(int room)
        {
            if (room < gates.Length && gates[room]) gates[room].SetLocked(false);
            if (_t.Finished && exitPortal)
            {
                exitPortal.gameObject.SetActive(true);
                if (hud) hud.Announce(Loc.T("run.portal_home"));
            }
            Hint();
        }

        void Hint()
        {
            if (!hintText) return;
            hintText.text = _t.Finished ? Loc.T("prologue.hint.Done") : Loc.T("prologue.hint." + _t.Current);
        }

        void Finish()
        {
            GameSession.Profile.PrologueDone = true;
            GameSession.SaveProfile();
            SceneManager.LoadScene(GameSession.HubScene);
        }
    }
}
