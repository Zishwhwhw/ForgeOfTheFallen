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
    /// Убежище — пещера-оазис (GDD §9.1, §4.3): герой ходит по залу; герои на пьедесталах — подошёл → E (выбор / открытие за кристаллы,
    /// неоткрытые — силуэтом с ценой); полигон сплавов — манекены + стенд с увиденным оружием и гибридами из дневника; портал в Замок.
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
            SpawnHero(heroSpawn ? heroSpawn.position : Vector3.zero);

            foreach (var ped in pedestals)
            {
                if (!ped) continue;
                var pd = ped;
                pd.Point.PromptText = () => PedestalPrompt(pd);
                pd.Point.OnUse = _ => OnPedestal(pd);
            }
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
            if (cameraFollow) { cameraFollow.SetTarget(_hero); cameraFollow.Snap(); }
            if (hud) hud.Bind(_hero);
            if (_armed) _hero.Arm(); else _hero.Disarm();
        }

        /// <summary>Оружие в руках только после выбора героя у постамента (решение владельца 14.12).</summary>
        bool _armed;

        string PedestalPrompt(HeroPedestalView ped)
        {
            var h = ped.Hero; if (!h) return "";
            var name = Names.Of(h.id);
            if (!MetaService.IsUnlocked(Profile, h.id)) return Loc.T("hub.prompt_unlock", name, h.unlockPrice);
            return h.id == _selected && _armed ? Loc.T("hub.prompt_selected", name) : Loc.T("hub.prompt_select", name);
        }

        void OnPedestal(HeroPedestalView ped)
        {
            var h = ped.Hero; if (!h) return;
            var p = Profile;
            if (!MetaService.IsUnlocked(p, h.id))
            {
                if (!MetaService.TryUnlock(p, h.id, h.unlockPrice)) { Say(Loc.T("hub.need_crystals", h.unlockPrice)); return; }
                GameSession.SaveProfile();
                Say(Loc.T("hub.unlocked", Names.Of(h.id)));
            }
            bool wasArmed = _armed;
            _armed = true;
            if (_selected != h.id)
            {
                _selected = h.id;
                p.LastHeroId = h.id;
                GameSession.SaveProfile();
                SpawnHero(_hero ? _hero.transform.position : ped.transform.position);
            }
            else if (!wasArmed && _hero) _hero.Arm();
            Refresh();
        }

        void EnterPortal()
        {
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
            if (stand.prev) { stand.prev.PromptText = () => _range.Count > 1 ? "E — ◀" : ""; stand.prev.OnUse = _ => Step(-1); }
            if (stand.next) { stand.next.PromptText = () => _range.Count > 1 ? "E — ▶" : ""; stand.next.OnUse = _ => Step(1); }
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

        void Say(string t) { if (hud) hud.Announce(t); }
    }
}
