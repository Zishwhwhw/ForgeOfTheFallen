using System.Collections.Generic;
using System.IO;
using System.Linq;
using FotF.Data;
using FotF.State;
using FotF.View.Audio;
using FotF.View.Cameras;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using FotF.View.Pickups;
using FotF.View.Run;
using FotF.View.UI;
using FotF.View.UI.Menu;
using FotF.View.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FotF.EditorTools.Build
{
    public static partial class SliceBuilder
    {
        // ---------- HUD (HeroHudView) ----------
        static void BuildHud()
        {
            var root = new GameObject("ui_hud", typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            UiBuilder.AddCanvas(root, 10);
            var hud = root.AddComponent<HeroHudView>();
            var white = Load<Sprite>(Root + "/Art/UI/ui_white.png");

            Image Bar(string name, Vector2 pos, Color color, out TextMeshProUGUI text)
            {
                var bg = UiKit.Rect(name, root.transform);
                bg.anchorMin = bg.anchorMax = bg.pivot = Vector2.zero;
                bg.anchoredPosition = pos; bg.sizeDelta = new Vector2(360, 28);
                var bgi = bg.gameObject.AddComponent<Image>(); bgi.sprite = white; bgi.color = new Color(0, 0, 0, 0.6f);
                var fill = UiKit.Rect("Fill", bg); UiKit.Stretch(fill);
                var fi = fill.gameObject.AddComponent<Image>(); fi.sprite = white; fi.color = color;
                fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Horizontal; fi.fillAmount = 1f;
                text = UiKit.Text("Text", bg, null, 22, TextAlignmentOptions.Center); UiKit.Stretch((RectTransform)text.transform);
                return fi;
            }

            TextMeshProUGUI Label(string name, Vector2 anchor, Vector2 pos, float size, TextAlignmentOptions align, Vector2? box = null)
            {
                var t = UiKit.Text(name, root.transform, null, size, align);
                var rt = (RectTransform)t.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
                rt.anchoredPosition = pos; rt.sizeDelta = box ?? new Vector2(700, 40);
                t.textWrappingMode = TextWrappingModes.Normal;
                return t;
            }

            var hp = Bar("Hp", new Vector2(24, 24 + 3 * 34), new Color(0.89f, 0.23f, 0.27f), out var hpText);
            var armor = Bar("Armor", new Vector2(24, 24 + 2 * 34), new Color(0.55f, 0.6f, 0.7f), out var armorText);
            var mana = Bar("Mana", new Vector2(24, 24 + 1 * 34), new Color(0.17f, 0.6f, 0.96f), out var manaText);
            var BL = Vector2.zero;
            var weapon = Label("Weapon", BL, new Vector2(24, 24 + 4 * 34 + 8), 24, TextAlignmentOptions.BottomLeft, new Vector2(900, 34));
            var dash = Label("Dash", BL, new Vector2(24, 24), 22, TextAlignmentOptions.BottomLeft, new Vector2(360, 30));
            var skill = Label("Skill", BL, new Vector2(400, 24 + 34), 22, TextAlignmentOptions.BottomLeft, new Vector2(400, 30));
            var ult = Label("Ultimate", BL, new Vector2(400, 24), 22, TextAlignmentOptions.BottomLeft, new Vector2(400, 30));
            var TL = new Vector2(0, 1);
            var gold = Label("Gold", TL, new Vector2(24, -24), 26, TextAlignmentOptions.TopLeft);
            var bombs = Label("Bombs", TL, new Vector2(24, -60), 24, TextAlignmentOptions.TopLeft);
            var status = Label("Status", TL, new Vector2(24, -96), 22, TextAlignmentOptions.TopLeft);
            var build = Label("Build", TL, new Vector2(24, -132), 20, TextAlignmentOptions.TopLeft, new Vector2(620, 200));
            var TC = new Vector2(0.5f, 1);
            var floor = Label("Floor", TC, new Vector2(0, -20), 28, TextAlignmentOptions.Top);
            var announce = Label("Announce", TC, new Vector2(0, -110), 40, TextAlignmentOptions.Top, new Vector2(1400, 60));
            var prompt = Label("Prompt", new Vector2(0.5f, 0), new Vector2(0, 150), 30, TextAlignmentOptions.Bottom, new Vector2(1200, 90));
            var death = Label("Death", new Vector2(0.5f, 0.5f), Vector2.zero, 56, TextAlignmentOptions.Center, new Vector2(1400, 120));

            UiKit.Set(hud, "hpFill", hp); UiKit.Set(hud, "armorFill", armor); UiKit.Set(hud, "manaFill", mana);
            UiKit.Set(hud, "hpText", hpText); UiKit.Set(hud, "armorText", armorText); UiKit.Set(hud, "manaText", manaText);
            UiKit.Set(hud, "weaponText", weapon); UiKit.Set(hud, "dashText", dash);
            UiKit.Set(hud, "goldText", gold); UiKit.Set(hud, "promptText", prompt); UiKit.Set(hud, "announceText", announce); UiKit.Set(hud, "deathText", death);
            UiKit.Set(hud, "bombsText", bombs); UiKit.Set(hud, "statusText", status); UiKit.Set(hud, "buildText", build); UiKit.Set(hud, "floorText", floor);
            UiKit.Set(hud, "skillText", skill); UiKit.Set(hud, "ultimateText", ult);
            Save(root, "UI/ui_hud");
        }

        // ---------- общая основа сцены ----------
        sealed class SceneBase
        {
            public CombatContext combat; public AimCameraFollow camera; public HeroHudView hud; public PauseMenuView pause; public Canvas canvas;
        }

        static SceneBase NewScene(string music)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var b = new SceneBase();
            var cam = UiBuilder.AddCamera();
            cam.orthographicSize = 5.625f;
            cam.backgroundColor = new Color(0.094f, 0.078f, 0.145f);
            var ppc = cam.gameObject.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 32; ppc.refResolutionX = 640; ppc.refResolutionY = 360;
            b.camera = cam.gameObject.AddComponent<AimCameraFollow>();

            var global = new GameObject("Light_Global").AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global; global.intensity = 0.45f; global.color = new Color(0.62f, 0.68f, 0.95f);

            UiBuilder.AddEventSystem();
            new GameObject("HitStop").AddComponent<HitStop>();

            var cc = new GameObject("CombatContext").AddComponent<CombatContext>();
            UiKit.Set(cc, "database", Load<GameDatabase>(Data.BalanceImporter.DatabasePath));
            UiKit.Set(cc, "damageNumberPrefab", LoadPrefab<DamageNumberView>("UI/fx_damage_number"));
            UiKit.Set(cc, "explosionPrefab", LoadPrefab<ExplosionFxView>("FX/fx_explosion"));
            UiKit.Set(cc, "fxPrefab", LoadPrefab<SpriteFxView>("FX/fx_sprite"));
            UiKit.Set(cc, "chainPrefab", LoadPrefab<ChainFxView>("FX/fx_chain"));
            UiKit.Set(cc, "stormSpherePrefab", LoadPrefab<StormSphereView>("FX/fx_storm_sphere"));
            UiKit.Set(cc, "goldPrefab", LoadPrefab<GoldPickupView>("Pickups/pickup_gold"));
            UiKit.Set(cc, "manaOrbPrefab", LoadPrefab<ManaOrbView>("Pickups/pickup_mana_orb"));
            UiKit.SetArray(cc, "enemyPrefabs", EnemyPrefabsFromDisk());
            UiKit.SetMask(cc, "enemyMask", EnemyMask);
            UiKit.SetMask(cc, "wallMask", WallMask);
            b.combat = cc;

            var audio = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab("Audio/audio_director"));
            var ad = audio.GetComponent<AudioDirector>();
            UiKit.SetString(ad, "startMusic", music);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ad);

            b.hud = ((GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab("UI/ui_hud"))).GetComponent<HeroHudView>();
            b.pause = ((GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab("UI/ui_pause_menu"))).GetComponent<PauseMenuView>();

            var canvas = new GameObject("SceneUI", typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            UiBuilder.AddCanvas(canvas, 20);
            b.canvas = canvas.GetComponent<Canvas>();
            return b;
        }

        static Object[] EnemyPrefabsFromDisk()
        {
            var list = new List<Object>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab enemy_", new[] { PrefabRoot + "/Enemies" }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go && go.TryGetComponent<EnemyController>(out var ec)) list.Add(ec);
            }
            return list.ToArray();
        }

        static void SaveScene(string name)
        {
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, UiBuilder.SceneDir + "/" + name + ".unity");
        }

        static TextMeshProUGUI CanvasText(Canvas canvas, string name, Vector2 anchor, Vector2 pos, float size, TextAlignmentOptions align, Vector2 box, string locKey = null)
        {
            var t = UiKit.Text(name, canvas.transform, locKey, size, align);
            var rt = (RectTransform)t.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        static Sprite FirstSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();

        static void BuildScenes()
        {
            BuildRunScene();
            BuildRefugeScene();
            BuildPrologueScene();
        }

        // ---------- Run ----------
        static void BuildRunScene()
        {
            var b = NewScene("castle");
            var heroes = new GameObject("Heroes").transform;

            var builderGo = new GameObject("RunBuilder");
            var floorRoot = new GameObject("Floor").transform; floorRoot.SetParent(builderGo.transform, false);
            var rb = builderGo.AddComponent<RunBuilder>();
            UiKit.SetArray(rb, "templates", RoomTemplatesFromDisk());
            UiKit.Set(rb, "corridorPrefab", LoadPrefab<CorridorView>("World/corridor"));
            UiKit.Set(rb, "bossArenaPrefab", LoadPrefab<BossArenaView>("Rooms/boss_arena"));
            UiKit.Set(rb, "root", floorRoot);

            // мини-карта
            var cellPrefab = BuildMinimapCell();
            var mm = UiKit.Rect("Minimap", b.canvas.transform);
            mm.anchorMin = mm.anchorMax = mm.pivot = new Vector2(1, 1);
            mm.anchoredPosition = new Vector2(-24, -24); mm.sizeDelta = new Vector2(260, 260);
            mm.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.35f);
            var grid = UiKit.Rect("Grid", mm); UiKit.Stretch(grid);
            var mv = mm.gameObject.AddComponent<MinimapView>();
            UiKit.Set(mv, "grid", grid); UiKit.Set(mv, "cellPrefab", cellPrefab);

            // выбор пассивки
            var pc = UiKit.Rect("PassiveChoice", b.canvas.transform); UiKit.Stretch(pc);
            var pcv = pc.gameObject.AddComponent<PassiveChoiceView>();
            var pcPanel = UiKit.Rect("Panel", pc); UiKit.Stretch(pcPanel);
            pcPanel.gameObject.AddComponent<Image>().color = UiKit.DimColor;
            var pcBox = UiKit.Column("Box", pcPanel, new Vector2(1500, 620), UiKit.PanelColor, 20);
            var header = UiKit.Text("Header", pcBox, null, 40, TextAlignmentOptions.Center);
            var row = UiKit.Row("Options", pcBox, 420);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            var so = new SerializedObject(pcv);
            var opts = so.FindProperty("options"); opts.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var btn = UiKit.Button("Option" + i, row, null, out var title, 420);
                UiKit.Layout(btn.gameObject, width: 440);
                var tr = (RectTransform)title.transform; tr.anchorMin = new Vector2(0, 1); tr.anchorMax = Vector2.one; tr.pivot = new Vector2(0.5f, 1);
                tr.sizeDelta = new Vector2(-30, 60); tr.anchoredPosition = new Vector2(0, -110);
                var icon = UiKit.Rect("Icon", btn.transform); icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 1);
                icon.anchoredPosition = new Vector2(0, -20); icon.sizeDelta = new Vector2(80, 80);
                var iconImg = icon.gameObject.AddComponent<Image>(); iconImg.color = new Color(1, 1, 1, 0.2f);
                var desc = UiKit.Text("Description", btn.transform, null, 26, TextAlignmentOptions.Top);
                desc.textWrappingMode = TextWrappingModes.Normal;
                var dr = (RectTransform)desc.transform; dr.anchorMin = Vector2.zero; dr.anchorMax = new Vector2(1, 1);
                dr.offsetMin = new Vector2(20, 20); dr.offsetMax = new Vector2(-20, -180);
                var e = opts.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("button").objectReferenceValue = btn;
                e.FindPropertyRelative("title").objectReferenceValue = title;
                e.FindPropertyRelative("description").objectReferenceValue = desc;
                e.FindPropertyRelative("icon").objectReferenceValue = iconImg;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var skip = UiKit.Button("Skip", pcBox, "run.skip");
            UiKit.Set(pcv, "panel", pcPanel.gameObject); UiKit.Set(pcv, "header", header); UiKit.Set(pcv, "skipButton", skip);
            pcPanel.gameObject.SetActive(false);

            // итоги
            var sum = UiKit.Rect("RunSummary", b.canvas.transform); UiKit.Stretch(sum);
            var sumv = sum.gameObject.AddComponent<RunSummaryView>();
            var sumPanel = UiKit.Rect("Panel", sum); UiKit.Stretch(sumPanel);
            sumPanel.gameObject.AddComponent<Image>().color = UiKit.DimColor;
            var sumBox = UiKit.Column("Box", sumPanel, new Vector2(900, 640), UiKit.PanelColor, 20);
            var sTitle = UiKit.Text("Title", sumBox, null, 52, TextAlignmentOptions.Center);
            var sBody = UiKit.Text("Body", sumBox, null, 28, TextAlignmentOptions.TopLeft);
            sBody.textWrappingMode = TextWrappingModes.Normal;
            UiKit.Layout(sBody.gameObject, height: 400);
            var toHub = UiKit.Button("ToHub", sumBox, "summary.to_hub");
            UiKit.Set(sumv, "panel", sumPanel.gameObject); UiKit.Set(sumv, "title", sTitle); UiKit.Set(sumv, "body", sBody); UiKit.Set(sumv, "toHubButton", toHub);
            sumPanel.gameObject.SetActive(false);

            var dir = new GameObject("RunDirector").AddComponent<RunDirector>();
            UiKit.Set(dir, "combat", b.combat);
            UiKit.Set(dir, "builder", rb);
            UiKit.SetArray(dir, "heroPrefabs", LoadPrefab<HeroController>("Heroes/hero_knight"), LoadPrefab<HeroController>("Heroes/hero_mage"));
            UiKit.Set(dir, "heroParent", heroes);
            UiKit.Set(dir, "cameraFollow", b.camera);
            UiKit.Set(dir, "hud", b.hud);
            UiKit.Set(dir, "minimap", mv);
            UiKit.Set(dir, "passiveChoice", pcv);
            UiKit.Set(dir, "summary", sumv);
            UiKit.Set(dir, "pause", b.pause);
            UiKit.Set(dir, "chestPrefab", LoadPrefab<ChestView>("Interactables/prop_chest"));
            UiKit.Set(dir, "portalPrefab", LoadPrefab<PortalView>("World/portal"));
            UiKit.Set(dir, "weaponPickupPrefab", LoadPrefab<WeaponPickupView>("Interactables/pickup_weapon"));
            UiKit.Set(dir, "itemPickupPrefab", LoadPrefab<ItemPickupView>("Pickups/pickup_item"));
            SaveScene("Run");
        }

        static Object[] RoomTemplatesFromDisk()
        {
            var list = new List<Object>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab room_", new[] { PrefabRoot + "/Rooms" }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go && go.TryGetComponent<RoomView>(out var rv)) list.Add(rv);
            }
            return list.ToArray();
        }

        static Image BuildMinimapCell()
        {
            var cell = new GameObject("ui_minimap_cell", typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            ((RectTransform)cell.transform).sizeDelta = new Vector2(16, 16);
            cell.AddComponent<Image>().sprite = Load<Sprite>(Root + "/Art/UI/ui_white.png");
            return Save(cell, "UI/ui_minimap_cell").GetComponent<Image>();
        }

        // ---------- Refuge ----------
        static void BuildRefugeScene()
        {
            var b = NewScene("refuge");
            var room = new GameObject("Refuge").transform;
            var sockets = RoomShell(room, new Vector2(40, 26), new Color(0.55f, 0.42f, 0.32f));
            foreach (var s in sockets) { s.door.gameObject.SetActive(false); s.wall.SetActive(true); }
            bool tiled = RefugeTiles(room);
            if (tiled)
            {   // пещера рисуется плитками: пол и стены-рамка замка скрыты, коллайдеры стен остаются
                room.Find("Floor").gameObject.SetActive(false);
                foreach (var sr in room.Find("Walls").GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = false;
            }
            RefugeDecor(room);

            // места героев у костра (GDD §4.3): герой сидит на бревне, пока не выбран; рядом его манекен для живой примерки
            var peds = new List<Object>();
            foreach (var (id, pos, dummy) in new[] { ("hero_knight", Lobby(382, 232), Lobby(378, 380)),
                                                     ("hero_mage", Lobby(522, 230), Lobby(526, 380)) })
            {
                var sp = ServicePoint("Seat_" + id, room, pos, new Color(0.75f, 0.55f, 0.2f));
                sp.transform.Find("Base").GetComponent<SpriteRenderer>().enabled = false;               // сидит на бревне, постамента нет
                sp.transform.Find("Icon").GetComponent<SpriteRenderer>().enabled = false;
                var figArt = id == "hero_mage" ? Root + "/Art/Sprites/Heroes/Mage/hero_mage_idle_south.png" : Root + "/Art/Sprites/Heroes/Knight/hero_knight_idle_south.png";
                if (!AssetDatabase.LoadAssetAtPath<Sprite>(figArt)) figArt = Root + "/Art/Sprites/Heroes/Knight/hero_knight_idle_south.png";
                var fig = Sprite("Figure", sp.transform, FirstSprite(figArt), new Vector2(0, 0f), Color.white, 1f, 6);
                var mark = Rect("Selected", sp.transform, new Vector2(0, -0.75f), new Vector2(1.2f, 0.12f), new Color(0.97f, 0.46f, 0.13f), 7).gameObject;
                mark.SetActive(false);
                var target = Place("Interactables/prop_training_dummy", room, dummy);
                target.name = "DemoDummy_" + id;
                var pv = sp.gameObject.AddComponent<HeroPedestalView>();
                UiKit.Set(pv, "hero", Load<HeroDefinition>(Root + "/Data/Heroes/" + id + ".asset"));
                UiKit.Set(pv, "figure", fig);
                UiKit.Set(pv, "label", sp.transform.Find("Label").GetComponent<TextMeshPro>());
                UiKit.Set(pv, "selectedMark", mark);
                UiKit.Set(pv, "demoTarget", target.transform);
                peds.Add(pv);
            }

            // стенд сплавов (GDD §9.1: увиденное оружие и гибриды из дневника) — стойка у мастерской
            var standGo = Go("FusionStand", room, Lobby(452, 395));       // до острова кузни (шаг 2) — внизу лобби, между манекенами
            var board = Rect("Board", standGo.transform, new Vector2(0, 1.2f), new Vector2(4.5f, 1.8f), new Color(0.3f, 0.22f, 0.18f), -10);
            var boardArt = ArtSprite("Refuge/r2_weapon_rack");
            if (boardArt) Art(board, boardArt, 1.1f);
            var stand = standGo.AddComponent<FusionStandView>();
            stand.prev = ServicePoint("Prev", standGo.transform, new Vector2(-1.6f, -0.8f), new Color(0.6f, 0.6f, 0.7f));
            stand.take = ServicePoint("Take", standGo.transform, new Vector2(0, -0.8f), new Color(0.97f, 0.46f, 0.13f));
            stand.next = ServicePoint("Next", standGo.transform, new Vector2(1.6f, -0.8f), new Color(0.6f, 0.6f, 0.7f));
            var podium = ArtSprite("Refuge/r2_pedestal");
            if (podium)
                foreach (var spv in new[] { stand.prev, stand.take, stand.next })
                {   // кнопки стенда — маленькие каменные подставки вместо цветных квадратов
                    var pb = spv.transform.Find("Base").GetComponent<SpriteRenderer>(); Art(pb, podium, 0.55f); pb.transform.localPosition = new Vector3(0, -0.2f);
                    spv.transform.Find("Icon").GetComponent<SpriteRenderer>().enabled = false;
                }
            stand.dropPoint = Go("DropPoint", standGo.transform, new Vector2(0, 2.4f)).transform;
            UiKit.Set(stand, "label", WorldText("Label", standGo.transform, new Vector2(0, 2.8f), "", 2.5f));
            UiKit.Set(stand, "preview", Sprite("Preview", standGo.transform, null, new Vector2(0, 1.2f), Color.white, 1.5f, 5));

            // портал — зал над лобби: каменная арка, к ней ведут ступени (полигон — свой остров, шаг 3)
            var portalGo = Place("World/portal", room, new Vector2(0f, 10.2f));
            var arch = ArtSprite("Refuge/r2_portal_arch");
            if (arch)
            {
                foreach (var sr in portalGo.GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = false;
                var a = Go("Arch", portalGo.transform).AddComponent<SpriteRenderer>(); a.sprite = arch; a.sortingOrder = 8;
                a.transform.localScale = Vector3.one * 1.5f;
                var pl = portalGo.GetComponentInChildren<Light2D>(true);
                if (pl) pl.color = new Color(0.71f, 0.31f, 0.53f);
            }
            var portal = portalGo.GetComponent<PortalView>();
            var spawn = Go("HeroSpawn", room, Lobby(452, 130)).transform;

            var crystals = CanvasText(b.canvas, "Crystals", new Vector2(1, 1), new Vector2(-24, -24), 30, TextAlignmentOptions.TopRight, new Vector2(600, 40));
            var stats = CanvasText(b.canvas, "Stats", new Vector2(1, 1), new Vector2(-24, -70), 22, TextAlignmentOptions.TopRight, new Vector2(800, 80));

            var dir = new GameObject("HubDirector").AddComponent<HubDirector>();
            UiKit.Set(dir, "combat", b.combat);
            UiKit.SetArray(dir, "heroPrefabs", LoadPrefab<HeroController>("Heroes/hero_knight"), LoadPrefab<HeroController>("Heroes/hero_mage"));
            UiKit.Set(dir, "heroSpawn", spawn);
            UiKit.Set(dir, "cameraFollow", b.camera);
            UiKit.SetArray(dir, "pedestals", peds.ToArray());
            UiKit.Set(dir, "portal", portal);
            UiKit.Set(dir, "stand", stand);
            UiKit.Set(dir, "weaponPickupPrefab", LoadPrefab<WeaponPickupView>("Interactables/pickup_weapon"));
            UiKit.Set(dir, "hud", b.hud);
            UiKit.Set(dir, "crystalsText", crystals);
            UiKit.Set(dir, "statsText", stats);
            UiKit.Set(dir, "select", HeroSelectPanel(b.canvas));
            UiKit.Set(dir, "pause", b.pause);
            ScatterRefuge();
            SaveScene("Refuge");
        }

        /// <summary>Панель выбора героя (GDD §4.3): слева — имя, лор, полосы, оружие, умения, звёзды; снизу — ◀ Выбрать ▶ и подсказка.</summary>
        static HeroSelectView HeroSelectPanel(Canvas canvas)
        {
            var root = UiKit.Rect("HeroSelect", canvas.transform); UiKit.Stretch(root);
            var view = root.gameObject.AddComponent<HeroSelectView>();
            var panel = UiKit.Rect("Panel", root); UiKit.Stretch(panel);

            var card = UiKit.Column("Card", panel, new Vector2(640, 860), UiKit.PanelColor, 10);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0, 0.5f); card.anchoredPosition = new Vector2(40, 30);
            var name = UiKit.Text("Name", card, null, 56, TextAlignmentOptions.Center); UiKit.Layout(name.gameObject, height: 70);
            name.color = new Color(0.97f, 0.46f, 0.13f);
            var lore = UiKit.Text("Lore", card, null, 24, TextAlignmentOptions.TopLeft);
            lore.textWrappingMode = TextWrappingModes.Normal; lore.fontStyle = FontStyles.Italic; UiKit.Layout(lore.gameObject, height: 120);

            RectTransform Bar(string key, Color c, out TextMeshProUGUI value)
            {
                var row = UiKit.Row("Bar_" + key, card, 40);
                var label = UiKit.Text("Label", row, "select." + key, 26); UiKit.Layout(label.gameObject, width: 170);
                var bg = UiKit.Rect("Back", row); bg.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.08f, 0.12f, 1f);
                UiKit.Layout(bg.gameObject, width: 300, height: 26, flexW: 1);
                var fill = UiKit.Rect("Fill", bg); UiKit.Stretch(fill); fill.gameObject.AddComponent<Image>().color = c;
                value = UiKit.Text("Value", row, null, 26, TextAlignmentOptions.MidlineRight); UiKit.Layout(value.gameObject, width: 70);
                return fill;
            }
            var hp = Bar("hp", new Color(0.89f, 0.23f, 0.27f), out var hpV);
            var ar = Bar("armor", new Color(0.55f, 0.61f, 0.71f), out var arV);
            var mn = Bar("mana", new Color(0.0f, 0.6f, 0.86f), out var mnV);

            var wRow = UiKit.Row("Weapon", card, 72);
            var icon = UiKit.Rect("Icon", wRow).gameObject.AddComponent<Image>(); UiKit.Layout(icon.gameObject, width: 72, height: 72);
            var wName = UiKit.Text("Name", wRow, null, 28); UiKit.Layout(wName.gameObject, flexW: 1);

            TextMeshProUGUI Line(string n)
            {
                var t = UiKit.Text(n, card, null, 24, TextAlignmentOptions.TopLeft);
                t.textWrappingMode = TextWrappingModes.Normal; UiKit.Layout(t.gameObject, height: 64);
                return t;
            }
            var dash = Line("Dash"); var skill = Line("Skill"); var ult = Line("Ult");
            var stars = UiKit.Text("Stars", card, null, 28, TextAlignmentOptions.Center); UiKit.Layout(stars.gameObject, height: 44);
            stars.color = new Color(1f, 0.8f, 0.27f);

            var bar = UiKit.Rect("Buttons", panel);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0); bar.anchoredPosition = new Vector2(0, 70); bar.sizeDelta = new Vector2(760, 80);
            var h = bar.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 20; h.childControlWidth = h.childControlHeight = true; h.childForceExpandHeight = true;
            var prev = UiKit.Button("Prev", bar, null, out var prevL, 80); prevL.text = "<"; UiKit.Layout(prev.gameObject, width: 120);
            var choose = UiKit.Button("Choose", bar, null, out var chooseL, 80); UiKit.Layout(choose.gameObject, width: 440, flexW: 1);
            var next = UiKit.Button("Next", bar, null, out var nextL, 80); nextL.text = ">"; UiKit.Layout(next.gameObject, width: 120);
            var hint = UiKit.Text("Hint", panel, null, 24, TextAlignmentOptions.Center);
            var hr = (RectTransform)hint.transform; hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(0.5f, 0); hr.anchoredPosition = new Vector2(0, 24); hr.sizeDelta = new Vector2(900, 36);

            UiKit.Set(view, "panel", panel.gameObject);
            UiKit.Set(view, "heroName", name); UiKit.Set(view, "lore", lore);
            UiKit.Set(view, "hpFill", hp); UiKit.Set(view, "armorFill", ar); UiKit.Set(view, "manaFill", mn);
            UiKit.Set(view, "hpValue", hpV); UiKit.Set(view, "armorValue", arV); UiKit.Set(view, "manaValue", mnV);
            UiKit.Set(view, "weaponIcon", icon); UiKit.Set(view, "weaponName", wName);
            UiKit.Set(view, "dash", dash); UiKit.Set(view, "skill", skill); UiKit.Set(view, "ult", ult);
            UiKit.Set(view, "stars", stars); UiKit.Set(view, "hint", hint);
            UiKit.Set(view, "prev", prev); UiKit.Set(view, "next", next); UiKit.Set(view, "choose", choose); UiKit.Set(view, "chooseLabel", chooseL);
            panel.gameObject.SetActive(false);
            return view;
        }

        /// <summary>
        /// Карта пещеры «Кольцо» (GDD §9.2.1): сетка углов 41×27 (клетка = 1 юнит = плитка 32 px). Остров лобби в центре озера,
        /// сверху — зал портала, по бокам — мостики к будущим островам. '#' земля, 'r' береговой край пещеры (земля, не проходим),
        /// '~' озеро, ' ' пропасть. Озеро и пропасть не сходятся в одной клетке — у каждого свой Wang-тайлсет с общей землёй.
        /// Строки сверху вниз; угол (i, j) — мир (-15 + i, 9 - строка).
        /// </summary>
        static readonly string[] RefugeMap =
        {
            "                                         ",
            " rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr ",
            " r~~~~~~~~~~~~#############~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~#############~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~#############~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~#############~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~~~~~#####~~~~~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~~~~~#####~~~~~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~~###############~~~~~~~~~r ",
            " r~~~~~~~~~####################~~~~~~~~r ",
            " r~~~~~~~~######################~~~~~~~r ",
            " r~~~~~~~#######################~~~~~~~r ",
            " r~~~~~~~#######################~~~~~~~r ",
            " r~~~~~~#########################~~~~~~r ",
            " r~~~~~~#########################~~~~~~r ",
            " r~~~~~~~#######################~~~~~~~r ",
            " r~~~~~~~#######################~~~~~~~r ",
            " r~~~~~~~~#####################~~~~~~~~r ",
            " r~~~~~~~~#####################~~~~~~~~r ",
            " r~~~~~~~~~~~#################~~~~~~~~~r ",
            " r~~~~~~~~~~~~~~#########~~~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~r ",
            " r~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~r ",
            " rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr ",
            "                                         ",
        };

        /// <summary>Мостики над водой (мир): здесь коллайдеры воды не ставятся.</summary>
        static readonly Rect[] RefugeBridges = { new Rect(-18.5f, -1.4f, 7f, 2.2f), new Rect(11.5f, -1.4f, 7f, 2.2f) };

        /// <summary>
        /// Подложка — концепт лобби ArtSource/concepts/refuge_ring/lobby.webp (962×506): пиксель концепта → мир.
        /// 30 px концепта = 1 юнит; костёр (452, 265) — начало координат. Форма острова в RefugeMap снята с цветов того же концепта.
        /// </summary>
        static Vector2 Lobby(float px, float py) => new Vector2((px - 452f) / 30f, (265f - py) / 30f);

        /// <summary>Плитки Art/Tiles/Refuge/&lt;набор&gt;/&lt;набор&gt;_&lt;NW NE SW SE&gt;.png (L — низ, U — земля) → Tilemap + коллайдеры воды и пропасти.</summary>
        static bool RefugeTiles(Transform room)
        {
            const string dir = Root + "/Art/Tiles/Refuge";
            if (!AssetDatabase.IsValidFolder(dir + "/refuge_lake") || !AssetDatabase.IsValidFolder(dir + "/refuge_chasm")) return false;
            int W = RefugeMap[0].Length - 1, H = RefugeMap.Length - 1;
            char V(int i, int j) => RefugeMap[H - j][i] == 'r' ? '#' : RefugeMap[H - j][i];
            bool Rim(int i, int j) => RefugeMap[H - j][i] == 'r';
            // утёс (тайлсет пропасти, transition): стена обрыва занимает клетку под краем — угол пропасти прямо под землёй = 'T'
            char C(int i, int j) => V(i, j) == ' ' && j < H && V(i, j + 1) == '#' ? 'T' : V(i, j);
            var codes = new Dictionary<string, HashSet<string>>();
            foreach (var set in new[] { "refuge_lake", "refuge_chasm" })
                codes[set] = new HashSet<string>(Directory.GetFiles($"{dir}/{set}", "*.png").Select(f => Path.GetFileNameWithoutExtension(f).Substring(set.Length + 1)));
            string Nearest(string set, string code)
            {   // нет точной плитки — ближайшая по числу совпавших углов (T считается и стеной, и низом)
                if (codes[set].Contains(code)) return code;
                return codes[set].OrderBy(k => Enumerable.Range(0, 4).Count(n => k[n] != code[n] && !(k[n] == 'L' && code[n] == 'T') && !(k[n] == 'T' && code[n] == 'L'))).First();
            }

            var grid = Go("Ground", room, new Vector2(-W * 0.5f, -H * 0.5f)).AddComponent<UnityEngine.Grid>();
            var tm = Go("Tiles", grid.transform).AddComponent<UnityEngine.Tilemaps.Tilemap>();
            var tr = tm.gameObject.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>(); tr.sortingOrder = -100;
            var blockers = Go("Blockers", room, default, Walls).transform;

            var cache = new Dictionary<string, UnityEngine.Tilemaps.Tile>();
            UnityEngine.Tilemaps.Tile TileFor(string set, string code)
            {
                var key = set + "_" + code;
                if (cache.TryGetValue(key, out var t)) return t;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{dir}/{set}/{key}.png");
                if (!sprite) { Debug.LogWarning("[Build] нет плитки " + key); return null; }
                var path = $"{dir}/{set}/{key}.asset";
                t = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(path);
                if (!t) { t = ScriptableObject.CreateInstance<UnityEngine.Tilemaps.Tile>(); AssetDatabase.CreateAsset(t, path); }
                t.sprite = sprite; t.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; EditorUtility.SetDirty(t);
                return cache[key] = t;
            }

            for (int i = 0; i < W; i++)
                for (int j = 0; j < H; j++)
                {
                    char[] c = { C(i, j + 1), C(i + 1, j + 1), C(i, j), C(i + 1, j) };      // NW NE SW SE
                    bool water = System.Array.IndexOf(c, '~') >= 0;
                    string set = water ? "refuge_lake" : "refuge_chasm";
                    string code = new string(c.Select(x => x == '#' ? 'U' : x == 'T' && !water ? 'T' : 'L').ToArray());
                    var tile = TileFor(set, Nearest(set, code));
                    if (tile) tm.SetTile(new Vector3Int(i, j, 0), tile);
                    var center = new Vector2(-W * 0.5f + i + 0.5f, -H * 0.5f + j + 0.5f);
                    bool rim = Rim(i, j) || Rim(i + 1, j) || Rim(i, j + 1) || Rim(i + 1, j + 1);
                    bool bridge = RefugeBridges.Any(r => r.Contains(center));
                    if ((c.Count(x => x != '#') >= 2 || rim) && !bridge)
                    {   // по воде, над пропастью и по краю пещеры не ходят; по мостикам — можно
                        var bc = blockers.gameObject.AddComponent<BoxCollider2D>();
                        bc.offset = new Vector2(-W * 0.5f + i + 0.5f, -H * 0.5f + j + 0.5f); bc.size = Vector2.one * 0.9f;
                    }
                }
            return true;
        }

        /// <summary>
        /// Остров лобби по концепту ArtSource/concepts/refuge_ring/lobby.webp (GDD §9.2.1, максимализм): костёр в центре, палатки и
        /// автомат слева сверху, доска объявлений справа, диван слева снизу, алтарь справа снизу, лестница к залу портала, мостики по бокам.
        /// Арт — Art/Sprites/Refuge/l3_* и r2_* (Tools/art/gen_props.py → place_props.py); нет арта — предмет не ставится.
        /// </summary>
        public const string LobbyCompositionPath = PrefabRoot + "/World/refuge_lobby_composition.prefab";

        static void RefugeDecor(Transform room)
        {
            var global = GameObject.Find("Light_Global")?.GetComponent<Light2D>();
            if (global) { global.intensity = 0.42f; global.color = new Color(0.8f, 0.66f, 0.72f); }

            // ручная композиция: собрана один раз по концепту и сохранена префабом — дальше её правят руками (двойной клик по префабу),
            // сборщик её не перетирает. Сбросить: FotF → Декор → Сбросить композицию лобби.
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(LobbyCompositionPath);
            if (saved) { PrefabUtility.InstantiatePrefab(saved, room); return; }
            var decor = Go("LobbyComposition", room).transform;

            void Light(Vector2 pos, float radius, float intensity, Color color, bool flicker)
            {
                var l = Go("Light", decor, pos).AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point; l.pointLightOuterRadius = radius; l.intensity = intensity; l.color = color;
                if (flicker) l.gameObject.AddComponent<LightFlicker>();
            }

            // Предмет — экземпляр префаба Prefabs/Decor основанием в точку pos (опора внизу, y-сортировка, коллайдер у основания).
            void Prop(string art, Vector2 pos, bool solid, float scale = 1f, bool flipX = false, bool flat = false)
                => PlaceDecor(art, decor, pos, scale, flipX);

            // Предмет по подложке: (px, py) — точка опоры на концепте, wpx — ширина на концепте; масштаб — чтобы совпала ширина.
            void C(string art, float px, float py, float wpx, bool solid, bool flipX = false, bool flat = false, float maxScale = 2f)
            {
                var prefab = DecorPrefab(art);
                if (!prefab) return;
                float k = Mathf.Clamp(Mathf.Round(wpx / 30f / Mathf.Max(0.1f, PrefabSize(prefab).x) * 4f) / 4f, 1f, maxScale);
                Prop(art, Lobby(px, py), solid, k, flipX, flat);
            }

            var fire = new Color(0.97f, 0.55f, 0.2f);
            var lamp = new Color(1f, 0.72f, 0.35f);
            // ЛОББИ строго по подложке lobby.webp: (px, py) — точка опоры предмета на концепте, третье число — его ширина там
            // центр — костёр с котлом и четыре бревна (герои сидят на верхних)
            C("l3_campfire", 452, 292, 110, true, false, false, 2.25f);
            Light(Lobby(452, 255), 9f, 1.3f, fire, true);
            C("l3_log_bench", 385, 250, 85, false, false, false, 1.25f); C("l3_log_bench", 522, 248, 85, false, true, false, 1.25f);
            C("l3_log_bench", 390, 338, 90, false, false, false, 1.25f); C("l3_log_bench", 518, 340, 90, false, true, false, 1.25f);
            C("l3_stump", 340, 280, 40, false); C("l3_stump", 575, 272, 40, false);
            C("l3_backpack", 522, 345, 25, false);
            // левый верх: бельё над палаткой, палатка, дрова, рюкзак, спальник; музыкальный автомат
            C("l3_laundry", 195, 125, 150, false);
            C("l3_tent", 218, 208, 135, true);
            C("l3_firewood", 160, 222, 60, true);
            C("l3_backpack", 192, 228, 28, false);
            C("l3_bedroll", 258, 228, 55, false);
            C("l3_crates_sacks", 272, 155, 45, true);
            C("l3_jukebox", 345, 168, 110, true);
            Light(Lobby(345, 110), 3.2f, 0.9f, lamp, true);
            // лестница к залу портала, столбы с фонарями у её подножия
            C("l3_stairs", 452, 92, 90, false);
            C("r2_lantern_post", 405, 95, 25, false); C("r2_lantern_post", 522, 95, 25, false, true);
            Light(Lobby(405, 60), 3.2f, 0.8f, fire, true); Light(Lobby(522, 60), 3.2f, 0.8f, fire, true);
            // правый верх: флажки, палатка, сундук, бочки, рюкзак; доска объявлений
            C("r2_crates", 515, 140, 50, true);
            C("l3_tent", 590, 158, 125, true, true);
            C("l3_barrels", 632, 182, 55, true);
            C("l3_backpack", 582, 180, 25, false, true);
            C("l3_notice_board", 715, 222, 105, true);
            C("r2_lantern_post", 787, 218, 25, false, true);
            Light(Lobby(787, 170), 3.2f, 0.8f, fire, true);
            // левый низ: уголок отдыха — ковёр, диван, столик-ящик, пуф, вёдра
            C("l3_rug", 290, 395, 140, false, false, true);
            C("l3_sofa", 232, 362, 115, true);
            C("l3_crate_table", 268, 398, 70, true);
            C("l3_cushion", 325, 352, 35, false);
            C("l3_pot_stand", 172, 372, 30, true);
            C("l3_pot_stand", 282, 325, 28, true);
            C("r2_lantern_post", 150, 345, 25, false);
            Light(Lobby(150, 300), 3.2f, 0.8f, fire, true);
            // низ слева: припасы — ящик с одеялом, мешки, ящики с инструментами
            C("l3_crates_sacks", 205, 425, 60, true);
            C("l3_crates_sacks", 300, 440, 55, true, true);
            C("l3_toolbox", 345, 428, 40, false);
            // низ справа: бочка, красный ящик с инструментами, ящики
            C("l3_barrels", 555, 420, 45, true);
            C("l3_toolbox", 535, 445, 40, false);
            C("r2_crates", 588, 445, 50, true);
            // правый низ: алтарь (место Мага), книги вокруг
            C("l3_altar", 690, 390, 140, true);
            Light(Lobby(690, 320), 4.5f, 1f, new Color(0.7f, 0.4f, 1f), true);
            C("l3_books", 742, 372, 30, false); C("l3_books", 722, 400, 30, false, true); C("l3_books", 612, 375, 28, false);
            // мостики к будущим островам — по краям, на уровне костра
            foreach (var x in new[] { -12.5f, -14.5f, -16.5f, -18.5f, 12.5f, 14.5f, 16.5f, 18.5f })
                Prop("l3_bridge", new Vector2(x, -1.2f), false, 1f, false, true);
            foreach (var x in new[] { -11.4f, 11.4f }) { Prop("r2_lantern_post", new Vector2(x, 0.9f), false); Light(new Vector2(x, 2f), 3f, 0.7f, fire, true); }
            // зал портала: знамёна, кристаллы
            Prop("r2_banner", new Vector2(-2.8f, 9.2f), false);
            Prop("r2_banner", new Vector2(2.8f, 9.2f), false, 1f, true);
            Light(new Vector2(0f, 10.6f), 5f, 1f, new Color(0.71f, 0.31f, 0.86f), false);
            foreach (var p in new[] { new Vector2(-5.4f, 8.6f), new Vector2(5.4f, 8.8f) }) Prop("l3_crystals", p, true);
            // кристаллы на скалах в углах пещеры (концепт: по краям), свет воды
            foreach (var p in new[] { new Vector2(-17.5f, 10f), new Vector2(17.5f, 10f), new Vector2(-17.5f, -11f), new Vector2(17.5f, -11f), Lobby(70, 145), Lobby(830, 75) })
                Prop("l3_crystals", p, false);
            foreach (var p in new[] { new Vector2(-14f, 6f), new Vector2(14f, -6f), new Vector2(-12f, -9f), new Vector2(13f, 8f) })
                Light(p, 6f, 0.5f, new Color(0.17f, 0.8f, 0.96f), false);
            PrefabUtility.SaveAsPrefabAssetAndConnect(decor.gameObject, LobbyCompositionPath, InteractionMode.AutomatedAction);
        }

        /// <summary>Низ-центр непрозрачного содержимого спрайта относительно пивота (x, y) и его ширина/высота (z, w), в юнитах.</summary>
        static readonly Dictionary<string, Vector4> ContentCache = new Dictionary<string, Vector4>();

        static Vector4 SpriteContent(Sprite sprite)
        {
            var path = AssetDatabase.GetAssetPath(sprite);
            var key = path + sprite.rect + File.GetLastWriteTimeUtc(path).Ticks;
            if (ContentCache.TryGetValue(key, out var cached)) return cached;
            return ContentCache[key] = SpriteContentRead(sprite, path);
        }

        static Vector4 SpriteContentRead(Sprite sprite, string path)
        {
            var tex = new Texture2D(2, 2);
            if (!tex.LoadImage(File.ReadAllBytes(path))) return new Vector4(0, -sprite.bounds.extents.y, sprite.bounds.size.x, sprite.bounds.size.y);
            var r = sprite.rect; int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            for (int y = (int)r.yMin; y < (int)r.yMax; y++)
                for (int x = (int)r.xMin; x < (int)r.xMax; x++)
                    if (tex.GetPixel(x, y).a > 0.5f) { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
            Object.DestroyImmediate(tex);
            if (maxX < 0) return Vector4.zero;
            float ppu = sprite.pixelsPerUnit, px = r.xMin + sprite.pivot.x, py = r.yMin + sprite.pivot.y;
            return new Vector4(((minX + maxX + 1) * 0.5f - px) / ppu, (minY - py) / ppu, (maxX - minX + 1) / ppu, (maxY - minY + 1) / ppu);
        }

        // ---------- Prologue ----------
        static void BuildPrologueScene()
        {
            var b = NewScene("prologue");
            var dims = new Vector2(14, 10);
            const float step = 18f;
            var rooms = new List<Transform>();
            var gates = new List<Object>();
            var corridorPrefab = LoadPrefab("World/corridor");
            Transform prevEast = null;
            for (int i = 0; i < 5; i++)
            {
                var r = Go("Room" + (i + 1), null, new Vector2(i * step, 0)).transform;
                rooms.Add(r);
                var sockets = RoomShell(r, dims, i % 2 == 0 ? FloorColor : FloorAltColor);
                foreach (var s in sockets)
                {
                    bool east = s.side == DoorSides.East && i < 4, west = s.side == DoorSides.West && i > 0;
                    s.wall.SetActive(!east && !west);
                    s.door.gameObject.SetActive(east);           // ворота после комнаты i; с запада — открытый проём
                    if (east) gates.Add(s.door);
                    if (west && prevEast)
                    {
                        var c = (GameObject)PrefabUtility.InstantiatePrefab(corridorPrefab);
                        c.name = "Corridor" + i;
                        c.GetComponent<CorridorView>().Connect(prevEast.position, s.anchor.position, -1);
                    }
                    if (s.side == DoorSides.East) prevEast = s.anchor;
                }
            }

            var spawn = Go("HeroSpawn", rooms[0], new Vector2(-4, 0)).transform;
            Place("Interactables/prop_training_dummy", rooms[1], new Vector2(3, 0));
            for (int k = -2; k <= 2; k++) Place("World/hazard_spikes", rooms[2], new Vector2(0, k * 2f));

            var fight = rooms[3].gameObject;
            Trigger(fight, dims - Vector2.one);
            var points = new List<Object>();
            foreach (var p in new[] { new Vector2(4, 3), new Vector2(4, -3), new Vector2(5, 0) }) points.Add(Go("Spawn", rooms[3], p).transform);
            var rc = fight.AddComponent<RoomController>();
            UiKit.Set(rc, "encounter", Load<EncounterDefinition>(Root + "/Data/Rooms/encounter_greybox.asset"));
            UiKit.SetArray(rc, "enemyPrefabs", LoadPrefab<EnemyController>("Enemies/enemy_skeleton_swordsman"));
            UiKit.SetArray(rc, "spawnPoints", points.ToArray());
            UiKit.SetArray(rc, "doors", gates[2], gates[3]);
            UiKit.Set(rc, "chestPrefab", LoadPrefab<ChestView>("Interactables/prop_chest"));
            UiKit.Set(rc, "chestPoint", Go("ChestPoint", rooms[3], new Vector2(0, 2)).transform);

            var forge = Place("Interactables/prop_forge", rooms[4], new Vector2(0, 1.5f)).GetComponent<ForgeView>();
            var portal = Place("World/portal", rooms[4], new Vector2(4.5f, -2.5f)).GetComponent<PortalView>();

            var hint = CanvasText(b.canvas, "Hint", new Vector2(0.5f, 1), new Vector2(0, -70), 34, TextAlignmentOptions.Top, new Vector2(1500, 60));

            var dir = new GameObject("PrologueDirector").AddComponent<PrologueDirector>();
            UiKit.Set(dir, "combat", b.combat);
            UiKit.Set(dir, "heroPrefab", LoadPrefab<HeroController>("Heroes/hero_knight"));
            UiKit.Set(dir, "heroSpawn", spawn);
            UiKit.Set(dir, "cameraFollow", b.camera);
            UiKit.Set(dir, "hud", b.hud);
            UiKit.Set(dir, "hintText", hint);
            UiKit.SetArray(dir, "gates", gates.ToArray());
            UiKit.Set(dir, "fightRoom", rc);
            UiKit.Set(dir, "forge", forge);
            UiKit.Set(dir, "exitPortal", portal);
            SaveScene("Prologue");
        }
    }
}
