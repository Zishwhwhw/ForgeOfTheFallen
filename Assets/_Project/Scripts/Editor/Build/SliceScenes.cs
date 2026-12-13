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
            var sockets = RoomShell(room, new Vector2(30, 18), new Color(0.55f, 0.42f, 0.32f));
            foreach (var s in sockets) { s.door.gameObject.SetActive(false); s.wall.SetActive(true); }
            bool tiled = RefugeTiles(room);
            if (tiled)
            {   // пещера рисуется плитками: пол и стены-рамка замка скрыты, коллайдеры стен остаются
                room.Find("Floor").gameObject.SetActive(false);
                foreach (var sr in room.Find("Walls").GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = false;
            }
            RefugeDecor(room);

            // постаменты героев — у костра, ближе к центру лагеря (концепт: герои сидят вокруг огня)
            var peds = new List<Object>();
            foreach (var (id, pos) in new[] { ("hero_knight", new Vector2(-2.5f, 4.6f)), ("hero_mage", new Vector2(1f, 4.6f)) })
            {
                var sp = ServicePoint("Pedestal_" + id, room, pos, new Color(0.75f, 0.55f, 0.2f));
                var pedestalArt = ArtSprite("Refuge/r2_pedestal");
                if (pedestalArt)
                {
                    var pb = sp.transform.Find("Base").GetComponent<SpriteRenderer>(); Art(pb, pedestalArt); pb.transform.localPosition = new Vector3(0, -0.35f);
                    sp.transform.Find("Icon").GetComponent<SpriteRenderer>().enabled = false;        // фигура героя вместо иконки
                }
                var figArt = id == "hero_mage" ? Root + "/Art/Sprites/Heroes/Mage/hero_mage_idle_south.png" : Root + "/Art/Sprites/Heroes/Knight/hero_knight_idle_south.png";
                if (!AssetDatabase.LoadAssetAtPath<Sprite>(figArt)) figArt = Root + "/Art/Sprites/Heroes/Knight/hero_knight_idle_south.png";
                var fig = Sprite("Figure", sp.transform, FirstSprite(figArt), new Vector2(0, 0.35f), Color.white, 1f, 6);
                var mark = Rect("Selected", sp.transform, new Vector2(0, -0.75f), new Vector2(1.2f, 0.12f), new Color(0.97f, 0.46f, 0.13f), 7).gameObject;
                var pv = sp.gameObject.AddComponent<HeroPedestalView>();
                UiKit.Set(pv, "hero", Load<HeroDefinition>(Root + "/Data/Heroes/" + id + ".asset"));
                UiKit.Set(pv, "figure", fig);
                UiKit.Set(pv, "label", sp.transform.Find("Label").GetComponent<TextMeshPro>());
                UiKit.Set(pv, "selectedMark", mark);
                peds.Add(pv);
            }

            // стенд сплавов (GDD §9.1: увиденное оружие и гибриды из дневника) — стойка у мастерской
            var standGo = Go("FusionStand", room, new Vector2(6.5f, 2.2f));
            var board = Rect("Board", standGo.transform, new Vector2(0, 1.2f), new Vector2(4.5f, 1.8f), new Color(0.3f, 0.22f, 0.18f), -10);
            var boardArt = ArtSprite("Refuge/r2_weapon_rack");
            if (boardArt) Art(board, boardArt, 1.5f);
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
            stand.dropPoint = Go("DropPoint", standGo.transform, new Vector2(0, -2.5f)).transform;
            UiKit.Set(stand, "label", WorldText("Label", standGo.transform, new Vector2(0, 2.8f), "", 2.5f));
            UiKit.Set(stand, "preview", Sprite("Preview", standGo.transform, null, new Vector2(0, 1.2f), Color.white, 1.5f, 5));

            // полигон: манекены за верёвочной оградой (концепт: справа внизу)
            foreach (var x in new[] { 7f, 10f }) Place("Interactables/prop_training_dummy", room, new Vector2(x, -4.2f));
            // портал — каменная арка внизу по центру, к нему спускаются ступени
            var portalGo = Place("World/portal", room, new Vector2(-2f, -6.3f));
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
            var spawn = Go("HeroSpawn", room, new Vector2(-2f, -3.2f)).transform;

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
            SaveScene("Refuge");
        }

        /// <summary>
        /// Карта пещеры по концепту 02_refuge_cave_oasis: сетка углов 31×19 (клетка = 1 юнит = плитка 32 px).
        /// '#' земля, '~' озеро, ' ' пропасть. Озеро и пропасть не сходятся в одной клетке — у каждого свой Wang-тайлсет с общей землёй.
        /// Строки сверху вниз; угол (i, j) — мир (-15 + i, 9 - строка).
        /// </summary>
        static readonly string[] RefugeMap =
        {
            "                               ",
            "   ########################    ",
            "   ########################    ",
            "  ############################ ",
            "  ############################ ",
            " ############################# ",
            " ############################# ",
            " ############################# ",
            " ############################# ",
            " ############################# ",
            " ###~~~~~~~~################## ",
            " ##~~~~~~~~~~################# ",
            " ##~~~~~~~~~~################  ",
            " ##~~~~~~~~~~################  ",
            " ##~~~~~~~~~~#############     ",
            " ####~~~~~~###############     ",
            "    ################           ",
            "    ################           ",
            "                               ",
        };

        /// <summary>Плитки Art/Tiles/Refuge/&lt;набор&gt;/&lt;набор&gt;_&lt;NW NE SW SE&gt;.png (L — низ, U — земля) → Tilemap + коллайдеры воды и пропасти.</summary>
        static bool RefugeTiles(Transform room)
        {
            const string dir = Root + "/Art/Tiles/Refuge";
            if (!AssetDatabase.IsValidFolder(dir + "/refuge_lake") || !AssetDatabase.IsValidFolder(dir + "/refuge_chasm")) return false;
            int W = RefugeMap[0].Length - 1, H = RefugeMap.Length - 1;
            char V(int i, int j) => RefugeMap[H - j][i];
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
                    if (c.Count(x => x != '#') >= 2)
                    {   // по воде и над пропастью не ходят
                        var bc = blockers.gameObject.AddComponent<BoxCollider2D>();
                        bc.offset = new Vector2(-W * 0.5f + i + 0.5f, -H * 0.5f + j + 0.5f); bc.size = Vector2.one * 0.9f;
                    }
                }
            return true;
        }

        /// <summary>
        /// Обстановка по концепту: лагерь с палатками и костром слева сверху, озеро с причалом слева снизу,
        /// печь Франкена и мастерская справа сверху, полигон за оградой справа снизу, арка портала внизу по центру.
        /// Арт — Art/Sprites/Refuge/r2_* (Tools/art/gen_props.py → place_props.py); нет арта — предмет не ставится.
        /// </summary>
        static void RefugeDecor(Transform room)
        {
            var global = GameObject.Find("Light_Global")?.GetComponent<Light2D>();
            if (global) { global.intensity = 0.42f; global.color = new Color(0.8f, 0.66f, 0.72f); }
            var decor = Go("Decor", room).transform;

            void Light(Vector2 pos, float radius, float intensity, Color color, bool flicker)
            {
                var l = Go("Light", decor, pos).AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point; l.pointLightOuterRadius = radius; l.intensity = intensity; l.color = color;
                if (flicker) l.gameObject.AddComponent<LightFlicker>();
            }

            void Prop(string art, Vector2 pos, bool solid, float scale = 1f, bool flipX = false)
            {
                var sprite = ArtSprite("Refuge/" + art);
                if (!sprite) return;
                var go = Go(art, decor, pos, solid ? Walls : 0);
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.flipX = flipX;
                go.transform.localScale = Vector3.one * scale;
                if (solid)
                {   // коллайдер — только у основания: за верхом можно пройти (y-сортировка)
                    var c = go.AddComponent<BoxCollider2D>();
                    c.size = new Vector2(sprite.bounds.size.x * 0.7f, sprite.bounds.size.y * 0.3f);
                    c.offset = new Vector2(0, -sprite.bounds.size.y * 0.3f);
                }
                YSort(go);
            }

            var fire = new Color(0.97f, 0.55f, 0.2f);
            // лагерь спасённых
            Prop("r2_tent", new Vector2(-11f, 6.3f), true, 1.3f);
            Prop("r2_tent", new Vector2(-7f, 6.8f), true, 1.3f, true);
            Prop("r2_crates", new Vector2(-12.8f, 3.8f), true);
            Prop("r2_campfire", new Vector2(-6.5f, 2.8f), true, 1.2f);
            Light(new Vector2(-6.5f, 3.1f), 7.5f, 1.2f, fire, true);
            Prop("r2_log_bench", new Vector2(-8.4f, 2.6f), false);
            Prop("r2_log_bench", new Vector2(-4.6f, 2.6f), false, 1f, true);
            Prop("r2_log_bench", new Vector2(-6.5f, 1.2f), false);
            // озеро
            Prop("r2_dock", new Vector2(-4.2f, -3.6f), false, 1.2f);
            Light(new Vector2(-8f, -2.5f), 6f, 0.6f, new Color(0.17f, 0.8f, 0.96f), false);
            // печь Франкена и мастерская (декор: печь Сердца — функция версии 1.0, GDD §9.2)
            Prop("r2_forge_furnace", new Vector2(8.5f, 6.4f), true, 1.6f);
            Light(new Vector2(8.5f, 5.6f), 6f, 1.3f, fire, true);
            Prop("r2_workshop", new Vector2(12.6f, 3.2f), true, 1.4f);
            Light(new Vector2(12.2f, 2.6f), 3f, 0.7f, fire, true);
            // полигон
            foreach (var x in new[] { 5f, 6.6f, 8.2f, 9.8f, 11.4f }) Prop("r2_fence", new Vector2(x, -2.3f), false);
            Prop("r2_banner", new Vector2(4.2f, -3.4f), false);
            Prop("r2_banner", new Vector2(12.2f, -3.4f), false, 1f, true);
            // портал: знамёна по бокам, фонари на столбах вдоль пути
            Prop("r2_banner", new Vector2(-4.3f, -6.4f), false);
            Prop("r2_banner", new Vector2(0.3f, -6.4f), false, 1f, true);
            Light(new Vector2(-2f, -6f), 4.5f, 1f, new Color(0.71f, 0.31f, 0.86f), false);
            foreach (var p in new[] { new Vector2(-4.2f, 4.8f), new Vector2(3f, 4.8f), new Vector2(0.8f, -1f), new Vector2(-3.5f, 0.3f), new Vector2(4.5f, 4.2f) })
            {
                Prop("r2_lantern_post", p, false);
                Light(p + new Vector2(0.2f, 0.6f), 3.2f, 0.8f, fire, true);
            }
            // скалы, сталагмиты, грибы — по краям пещеры
            foreach (var p in new[] { new Vector2(-13.3f, 1.2f), new Vector2(13.5f, -2.6f), new Vector2(3.5f, -6.8f), new Vector2(-1.5f, 7.6f), new Vector2(11.5f, 7.4f) })
                Prop("r2_stalagmite", p, true);
            foreach (var p in new[] { new Vector2(-9.5f, 7.6f), new Vector2(5f, 7.3f), new Vector2(13.4f, -0.5f), new Vector2(-12.6f, -6.5f) })
                Prop("r2_rocks", p, true);
            foreach (var p in new[] { new Vector2(-13.2f, -1.2f), new Vector2(-2.6f, -1.8f), new Vector2(-10.8f, 4.4f), new Vector2(2.4f, -7.4f), new Vector2(13.2f, 1.2f), new Vector2(-6.2f, -7.3f) })
                Prop("r2_mushrooms", p, false);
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
