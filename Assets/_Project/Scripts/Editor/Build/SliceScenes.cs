using System.Collections.Generic;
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
            var sockets = RoomShell(room, new Vector2(30, 18), new Color(0.55f, 0.42f, 0.32f));      // пещера: тёплый камень
            foreach (var s in sockets) { s.door.gameObject.SetActive(false); s.wall.SetActive(true); }
            RefugeDecor(room);
            var floorSr = room.Find("Floor")?.GetComponent<SpriteRenderer>();
            if (floorSr && floorSr.sprite == FloorTile) floorSr.color = new Color(0.9f, 0.68f, 0.5f);        // синий камень замка → тёплый камень пещеры

            var peds = new List<Object>();
            foreach (var (id, x) in new[] { ("hero_knight", -7f), ("hero_mage", -3.5f) })
            {
                var sp = ServicePoint("Pedestal_" + id, room, new Vector2(x, 3.5f), new Color(0.75f, 0.55f, 0.2f));
                var pedestalArt = ArtSprite("Refuge/refuge_pedestal");
                if (pedestalArt)
                {
                    var pb = sp.transform.Find("Base").GetComponent<SpriteRenderer>(); Art(pb, pedestalArt); pb.transform.localPosition = new Vector3(0, -0.45f);
                    sp.transform.Find("Icon").GetComponent<SpriteRenderer>().enabled = false;        // фигура героя вместо иконки
                }
                var figArt = id == "hero_mage" ? Root + "/Art/Sprites/Heroes/Mage/hero_mage_idle_south.png" : Root + "/Art/Sprites/Heroes/Knight/hero_knight_idle_south.png";
                if (!AssetDatabase.LoadAssetAtPath<Sprite>(figArt)) figArt = Root + "/Art/Sprites/Heroes/Knight/hero_knight_idle_south.png";
                var fig = Sprite("Figure", sp.transform, FirstSprite(figArt), new Vector2(0, 0.2f), Color.white, 1f, 6);
                var mark = Rect("Selected", sp.transform, new Vector2(0, -0.6f), new Vector2(1.4f, 0.15f), new Color(0.97f, 0.46f, 0.13f), 7).gameObject;
                var pv = sp.gameObject.AddComponent<HeroPedestalView>();
                UiKit.Set(pv, "hero", Load<HeroDefinition>(Root + "/Data/Heroes/" + id + ".asset"));
                UiKit.Set(pv, "figure", fig);
                UiKit.Set(pv, "label", sp.transform.Find("Label").GetComponent<TextMeshPro>());
                UiKit.Set(pv, "selectedMark", mark);
                peds.Add(pv);
            }

            var standGo = Go("FusionStand", room, new Vector2(7, 3.5f));
            var board = Rect("Board", standGo.transform, new Vector2(0, 1.2f), new Vector2(4.5f, 1.8f), new Color(0.3f, 0.22f, 0.18f), -10);
            var boardArt = ArtSprite("Refuge/refuge_board");
            if (boardArt) Art(board, boardArt, 1.6f);
            var stand = standGo.AddComponent<FusionStandView>();
            stand.prev = ServicePoint("Prev", standGo.transform, new Vector2(-1.6f, -0.8f), new Color(0.6f, 0.6f, 0.7f));
            stand.take = ServicePoint("Take", standGo.transform, new Vector2(0, -0.8f), new Color(0.97f, 0.46f, 0.13f));
            stand.next = ServicePoint("Next", standGo.transform, new Vector2(1.6f, -0.8f), new Color(0.6f, 0.6f, 0.7f));
            stand.dropPoint = Go("DropPoint", standGo.transform, new Vector2(0, -2.5f)).transform;
            UiKit.Set(stand, "label", WorldText("Label", standGo.transform, new Vector2(0, 2.6f), "", 2.5f));
            UiKit.Set(stand, "preview", Sprite("Preview", standGo.transform, null, new Vector2(0, 1.2f), Color.white, 1.5f, 5));

            foreach (var x in new[] { 9.5f, 12f }) Place("Interactables/prop_training_dummy", room, new Vector2(x, -4f));
            var portal = Place("World/portal", room, new Vector2(0, 6f)).GetComponent<PortalView>();
            var spawn = Go("HeroSpawn", room, new Vector2(0, -4)).transform;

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
        /// Пещера-оазис у подземного озера (GDD §9): тёплый свет костров среди камня и лома.
        /// Арт — Art/Sprites/Refuge (Tools/art/gen_props.py → place_props.py); без арта декор не ставится, остаётся серая коробка.
        /// </summary>
        static void RefugeDecor(Transform room)
        {
            var global = GameObject.Find("Light_Global")?.GetComponent<Light2D>();
            if (global) { global.intensity = 0.38f; global.color = new Color(0.78f, 0.66f, 0.6f); }
            var decor = Go("Decor", room).transform;

            // озеро: левый нижний угол, непроходимо
            var water = ArtSprite("Refuge/refuge_water");
            if (water)
            {
                var lake = Go("Lake", decor, new Vector2(-10.5f, -5f), Walls);
                Tiled(Rect("Water", lake.transform, Vector2.zero, new Vector2(8f, 6f), Color.white, -95, Walls), water, new Color(0.85f, 0.9f, 1f));
                lake.AddComponent<BoxCollider2D>().size = new Vector2(7.6f, 5.6f);
                var glow = Go("LakeGlow", lake.transform).AddComponent<Light2D>();
                glow.lightType = Light2D.LightType.Point; glow.pointLightOuterRadius = 5f; glow.intensity = 0.5f; glow.color = new Color(0.17f, 0.75f, 0.95f);
            }

            void Prop(string art, Vector2 pos, bool solid, float scale = 1f)
            {
                var sprite = ArtSprite("Refuge/" + art);
                if (!sprite) return;
                var go = Go(art, decor, pos, solid ? Walls : 0);
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sortingOrder = 0;
                go.transform.localScale = Vector3.one * scale;
                if (solid)
                {
                    var c = go.AddComponent<BoxCollider2D>();
                    c.size = new Vector2(sprite.bounds.size.x * 0.7f, sprite.bounds.size.y * 0.35f);
                    c.offset = new Vector2(0, -sprite.bounds.size.y * 0.25f);
                }
                YSort(go);
            }

            void Fire(string art, Vector2 pos, float radius, float intensity)
            {
                Prop(art, pos, art == "refuge_campfire", art == "refuge_campfire" ? 1.3f : 1f);
                if (!ArtSprite("Refuge/" + art)) return;
                var l = Go("Light", decor, pos + new Vector2(0, 0.3f)).AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point; l.pointLightOuterRadius = radius; l.intensity = intensity; l.color = new Color(0.97f, 0.55f, 0.2f);
                l.gameObject.AddComponent<LightFlicker>();
            }

            // главный костёр между героями и стендом — сердце убежища
            Fire("refuge_campfire", new Vector2(0, -0.5f), 7f, 1.1f);
            Fire("refuge_campfire", new Vector2(-11f, 1.5f), 4.5f, 0.9f);
            foreach (var p in new[] { new Vector2(-2.2f, 5.5f), new Vector2(2.2f, 5.5f), new Vector2(4.5f, 1f), new Vector2(-9f, -1.2f) })
                Fire("refuge_lantern", p, 3f, 0.7f);

            // лагерь спасённых: палатки у левой стены
            Prop("refuge_tent", new Vector2(-12f, 5.5f), true, 1.4f);
            Prop("refuge_tent", new Vector2(-8.5f, 6.4f), true, 1.4f);
            // мастерская-свалка: лом у правой стены
            Prop("refuge_scrap_pile", new Vector2(13f, 6f), true);
            Prop("refuge_scrap_pile", new Vector2(13f, 0.5f), true);
            Prop("refuge_scrap_pile", new Vector2(4f, 7f), true, 0.8f);
            // камни и грибы по углам и у берега
            foreach (var p in new[] { new Vector2(-13f, -1.5f), new Vector2(13.2f, -7f), new Vector2(-4.5f, -7.3f), new Vector2(7f, -7.3f), new Vector2(-5.5f, 7.2f) })
                Prop("refuge_rock", p, true);
            foreach (var p in new[] { new Vector2(-6f, -3f), new Vector2(-5.6f, -6.2f), new Vector2(-7.5f, 1.5f), new Vector2(10.5f, -7.5f), new Vector2(-1f, 7.4f) })
                Prop("refuge_mushrooms", p, false);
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
