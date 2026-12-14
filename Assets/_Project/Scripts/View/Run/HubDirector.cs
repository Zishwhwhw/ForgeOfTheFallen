using System;
using System.Collections.Generic;
using FotF.Data;
using FotF.Logic.Fusion;
using FotF.Logic.Hub;
using FotF.Logic.Save;
using FotF.State;
using FotF.Utils.Localization;
using FotF.View.Bridge;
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
    /// Убежище — пещера-оазис (GDD §9.1, §4.3). Выбор героя: камера летит к герою на его месте, листание ← →, панель статов и лора,
    /// живая примерка (герой встаёт и бьёт манекен стартовым оружием, раз в несколько секунд — навык); «Выбрать» → герой встаёт с оружием,
    /// управление у игрока. Остальные герои сидят на местах: E — разговор и совет, затем E — играть за него.
    /// Полигон сплавов — манекены + стенд с увиденным оружием и гибридами из дневника; портал в Замок.
    /// Сцена Refuge собирается в редакторе; код только связывает готовые объекты.
    /// </summary>
    public sealed class HubDirector : MonoBehaviour
    {
        [Header("Сцена")]
        [SerializeField] CombatContext combat;
        [Tooltip("Префабы героев (как в RunDirector); управляемый герой меняется при выборе на пьедестале")]
        [SerializeField] HeroController[] heroPrefabs = Array.Empty<HeroController>();
        [SerializeField] Transform heroSpawn;
        [SerializeField] AimCameraFollow cameraFollow;
        [SerializeField] HeroPedestalView[] pedestals = Array.Empty<HeroPedestalView>();
        [SerializeField] PortalView portal;
        [SerializeField] FusionStandView stand;
        [SerializeField] WeaponPickupView weaponPickupPrefab;

        [Header("UI")]
        [SerializeField] HeroHudView hud;
        [SerializeField] HeroSelectView select;
        [SerializeField] FotF.View.UI.Menu.PauseMenuView pause;
        [Tooltip("Примерка: удар раз в N с, навык раз в M с")]
        [SerializeField] Vector2 demoRhythm = new Vector2(1.2f, 5f);
        [Tooltip("Сдвиг камеры при выборе: панель слева, герой правее центра, юниты")]
        [SerializeField] Vector2 selectCameraOffset = new Vector2(-3.5f, 0f);
        [SerializeField] TextMeshProUGUI crystalsText, statsText;

        HeroController _hero;
        string _selected;
        List<RangeEntry> _range = new List<RangeEntry>();
        int _rangeIndex;
        FusionRules _fusion;
        GameDatabase _db;

        ProfileState Profile => GameSession.Profile;

        void Start()
        {
            _db = combat ? combat.Database : null;
            LocTables.Ensure(_db);
            _fusion = _db && _db.fusion ? DataBridge.Fusion(_db.fusion) : FusionRules.Default;

            var p = Profile;
            foreach (var ped in pedestals)
                if (ped && ped.Hero && ped.Hero.unlockedFromStart && !p.UnlockedHeroes.Contains(ped.Hero.id)) p.UnlockedHeroes.Add(ped.Hero.id);
            _selected = MetaService.IsUnlocked(p, p.LastHeroId) ? p.LastHeroId : "hero.knight";

            foreach (var ped in pedestals)
            {
                if (!ped) continue;
                var pd = ped;
                pd.Point.PromptText = () => PedestalPrompt(pd);
                pd.Point.OnUse = _ => OnPedestal(pd);
            }
            if (select)
            {
                select.Prev += () => Browse(_browse - 1);
                select.Next += () => Browse(_browse + 1);
                select.Choose += ChooseBrowsed;
                select.Back += () => SceneManager.LoadScene(0);
            }
            if (pause) pause.Blocked = () => select && select.IsOpen;
            // «Играть» из меню — сразу выбор героя; из забега — выбранный герой у точки появления
            if (GameSession.OpenHeroSelect && select) OpenSelect(Array.FindIndex(pedestals, d => d && d.Hero && d.Hero.id == _selected));
            else SpawnHero(heroSpawn ? heroSpawn.position : Vector3.zero);
            if (portal) portal.Used += EnterPortal;
            SetupStand();
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() => Loc.Changed -= Refresh;

        // ── герой ──
        void SpawnHero(Vector3 at)
        {
            var prefab = Array.Find(heroPrefabs, h => h && h.Definition && h.Definition.id == _selected);
            if (prefab == null) prefab = heroPrefabs.Length > 0 ? heroPrefabs[0] : null;
            if (prefab == null) { Debug.LogError("[Hub] нет префаба героя", this); return; }
            if (_hero) Destroy(_hero.gameObject);
            _hero = Instantiate(prefab, at, Quaternion.identity);
            _hero.RestartSceneOnDeath = false;          // манекены не бьют, но на всякий случай
            _hero.Arm();
            if (cameraFollow) { cameraFollow.SetTarget(_hero); cameraFollow.Snap(); }
            if (hud) hud.Bind(_hero);
            ShowSeats();
        }

        // ── выбор героя (GDD §4.3) ──
        int _browse = -1;
        HeroController _demo;
        Coroutine _demoLoop;
        readonly HashSet<HeroPedestalView> _talked = new HashSet<HeroPedestalView>();

        HeroController PrefabOf(string id) => Array.Find(heroPrefabs, h => h && h.Definition && h.Definition.id == id);

        /// <summary>Открыть выбор на герое index: управляемый герой убирается, камера летит к месту героя.</summary>
        public void OpenSelect(int index)
        {
            if (_hero) { Destroy(_hero.gameObject); _hero = null; }
            if (hud) hud.gameObject.SetActive(false);
            select.Open();
            _browse = -1;
            Browse(Mathf.Max(0, index));
        }

        void Browse(int index)
        {
            int n = pedestals.Length; if (n == 0) return;
            index = (index % n + n) % n;
            if (index == _browse && _demo) return;
            _browse = index;
            var ped = pedestals[index];
            StopDemo();
            // живая примерка: герой встаёт со своего места со стартовым оружием и бьёт свой манекен
            var prefab = PrefabOf(ped.Hero.id);
            if (prefab)
            {
                _demo = Instantiate(prefab, ped.Seat.position, Quaternion.identity);
                _demo.RestartSceneOnDeath = false; _demo.Immortal = true; _demo.InputLocked = true;
                _demo.Arm();
                if (ped.DemoTarget) _demo.DemoAimPoint = ped.DemoTarget.position;
                _demoLoop = StartCoroutine(DemoLoop(_demo));
            }
            ShowSeats();
            if (cameraFollow) cameraFollow.Focus(ped.Seat, selectCameraOffset);              // герой справа от панели
            var p = Profile;
            select.Show(ped.Hero, ped.Hero.startWeapon, MetaService.IsUnlocked(p, ped.Hero.id), 0, 2);
        }

        System.Collections.IEnumerator DemoLoop(HeroController h)
        {
            float skillAt = demoRhythm.y * 0.5f, t = 0f;
            while (h)
            {
                h.DemoFire = true;
                yield return new WaitForSeconds(0.15f);
                if (!h) yield break;
                h.DemoFire = false;
                yield return new WaitForSeconds(Mathf.Max(0.1f, demoRhythm.x - 0.15f));
                t += demoRhythm.x;
                if (t >= skillAt && h) { h.DemoSkill(); skillAt += demoRhythm.y; }
            }
        }

        void StopDemo()
        {
            if (_demoLoop != null) StopCoroutine(_demoLoop);
            _demoLoop = null;
            if (_demo) Destroy(_demo.gameObject);
            _demo = null;
        }

        void ChooseBrowsed()
        {
            if (_browse < 0) return;
            var ped = pedestals[_browse]; var h = ped.Hero; var p = Profile;
            if (!MetaService.IsUnlocked(p, h.id))
            {
                if (!MetaService.TryUnlock(p, h.id, h.unlockPrice)) { Say(Loc.T("hub.need_crystals", h.unlockPrice)); return; }
                GameSession.SaveProfile();
                Say(Loc.T("hub.unlocked", Names.Of(h.id)));
                select.Show(h, h.startWeapon, true, 0, 2);
                Refresh();
                return;                                                   // открыл — выбор следующим нажатием
            }
            _selected = h.id; p.LastHeroId = h.id; GameSession.SaveProfile();
            GameSession.OpenHeroSelect = false;
            var at = _demo ? _demo.transform.position : ped.Seat.position;
            StopDemo();
            select.Close();
            if (hud) hud.gameObject.SetActive(true);
            SpawnHero(at);                                                // герой встаёт с места с оружием, управление у игрока
            Say(Loc.T($"hero.{h.id.Replace("hero.", "")}.pick"));
            Refresh();
        }

        /// <summary>Сидящие фигуры: прячем ту, чей герой сейчас стоит (примерка или выбранный), остальные на местах.</summary>
        void ShowSeats()
        {
            foreach (var ped in pedestals)
            {
                if (!ped || !ped.Hero) continue;
                bool standing = (_demo && _browse >= 0 && pedestals[_browse] == ped) || (_hero && ped.Hero.id == _selected);
                ped.SetSitting(!standing);
                ped.Point.Enabled = !standing && !(select && select.IsOpen);
            }
        }

        string PedestalPrompt(HeroPedestalView ped)
        {
            var h = ped.Hero; if (!h) return "";
            var name = Names.Of(h.id);
            return _talked.Contains(ped) ? Loc.T("hub.prompt_select", name) : Loc.T("hub.prompt_talk", name);
        }

        /// <summary>Герой на месте: первое E — разговор и совет, следующее — выбор на нём (GDD §4.3).</summary>
        void OnPedestal(HeroPedestalView ped)
        {
            var h = ped.Hero; if (!h) return;
            if (!_talked.Contains(ped))
            {
                _talked.Add(ped);
                int line = UnityEngine.Random.Range(1, 4);
                Say($"{Names.Of(h.id)}: {Loc.T($"hero.{h.id.Replace("hero.", "")}.talk.{line}")}");
                return;
            }
            _talked.Remove(ped);
            if (select) OpenSelect(Array.IndexOf(pedestals, ped));
        }

        void EnterPortal()
        {
            GameSession.OpenHeroSelect = false;
            GameSession.SelectedHeroId = _selected;
            GameSession.SaveProfile();
            SceneManager.LoadScene(GameSession.RunScene);
        }

        // ── полигон сплавов ──
        void SetupStand()
        {
            if (!stand) return;
            var order = new List<string>();
            if (_db) foreach (var w in _db.weapons) if (w) order.Add(w.id);
            _range = FusionRange.Build(Profile, order);
            _rangeIndex = 0;
            if (stand.prev) { stand.prev.PromptText = () => _range.Count > 1 ? "E — <" : ""; stand.prev.OnUse = _ => Step(-1); }
            if (stand.next) { stand.next.PromptText = () => _range.Count > 1 ? "E — >" : ""; stand.next.OnUse = _ => Step(1); }
            if (stand.take)
            {
                stand.take.PromptText = () => _range.Count == 0 ? Loc.T("hub.stand_empty") : Loc.T("hub.prompt_stand", EntryName(_range[_rangeIndex]));
                stand.take.OnUse = _ => TakeFromStand();
            }
            ShowStand();
        }

        void Step(int d)
        {
            if (_range.Count == 0) return;
            _rangeIndex = (_rangeIndex + d + _range.Count) % _range.Count;
            ShowStand();
        }

        void TakeFromStand()
        {
            if (_range.Count == 0 || !weaponPickupPrefab) return;
            var w = FusionRange.Make(_range[_rangeIndex], id => _db && _db.Weapon(id) ? WeaponFactory.Create(_db.Weapon(id)) : null, _fusion);
            if (w == null) return;
            var at = stand.dropPoint ? stand.dropPoint.position : stand.transform.position + Vector3.down;
            var drop = Instantiate(weaponPickupPrefab, at, Quaternion.identity);
            drop.Init(w);
        }

        void ShowStand()
        {
            if (!stand) return;
            if (_range.Count == 0) { stand.Show(Loc.T("hub.stand_empty"), null); return; }
            var e = _range[_rangeIndex];
            var def = _db ? _db.Weapon(e.IsHybrid ? e.ParentA : e.WeaponId) : null;
            stand.Show($"{EntryName(e)}\n{_rangeIndex + 1}/{_range.Count}", def ? def.sprite : null);
        }

        static string EntryName(in RangeEntry e)
        {
            if (!e.IsHybrid) return Names.Of(e.WeaponId);
            var dom = e.Jackpot ? "★" : e.Dominance == Dominance.Middle ? "=" : e.Dominance == Dominance.A ? "A" : "B";
            return $"{Names.Of(e.ParentA)} + {Names.Of(e.ParentB)} [{dom}]";
        }

        // ── UI ──
        void Refresh()
        {
            var p = Profile;
            if (crystalsText) crystalsText.text = Loc.T("hub.crystals", p.Crystals);
            if (statsText) statsText.text = Loc.T("hub.stats", p.RunsStarted, p.Victories, p.BestFloor, p.FusionsMade, p.FusionJournal.Count);
            foreach (var ped in pedestals)
            {
                if (!ped || !ped.Hero) continue;
                bool unlocked = MetaService.IsUnlocked(p, ped.Hero.id);
                ped.Show(unlocked, ped.Hero.id == _selected, unlocked ? Names.Of(ped.Hero.id) : Loc.T("hub.price", ped.Hero.unlockPrice).Trim(' ', '—'));
            }
            ShowStand();
        }

        void Say(string t) { if (hud && hud.isActiveAndEnabled) hud.Announce(t); }
    }
}
