using System.Collections.Generic;
using FotF.State;
using FotF.View.Boss;
using FotF.View.Run;
using FotF.View.World;
using FotF.View.World.Hazards;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace FotF.EditorTools.Build
{
    public static partial class SliceBuilder
    {
        public const float WallThickness = 0.5f, DoorGap = 3f;
        static readonly List<RoomView> BuiltRooms = new List<RoomView>();
        public static RoomView[] AllRoomTemplates => BuiltRooms.ToArray();

        /// <summary>Гнездо двери, собранное оболочкой комнаты.</summary>
        public sealed class SocketParts
        {
            public DoorSides side; public Transform anchor; public DoorView door; public GameObject wall;
        }

        /// <summary>
        /// Пол + стены по периметру с проёмом DoorGap по центру каждой стороны. В проёме — глухая стена (wall) и дверь (door):
        /// RoomView включает одно из двух. anchor — точка на внешнем краю проёма, к ней стыкуется коридор.
        /// </summary>
        public static List<SocketParts> RoomShell(Transform parent, Vector2 dims, Color floorColor)
        {
            Tiled(Rect("Floor", parent, Vector2.zero, dims, floorColor, -100), FloorTile, Color.Lerp(Color.white, floorColor, 0.35f));
            float w = dims.x, h = dims.y, t = WallThickness;
            var walls = Go("Walls", parent).transform;
            var result = new List<SocketParts>();
            foreach (var side in new[] { DoorSides.North, DoorSides.East, DoorSides.South, DoorSides.West })
            {
                bool horizontal = side == DoorSides.North || side == DoorSides.South;
                float len = horizontal ? w : h, sign = side == DoorSides.North || side == DoorSides.East ? 1f : -1f;
                float off = (horizontal ? h : w) * 0.5f + t * 0.5f;
                float seg = (len - DoorGap) * 0.5f + t;                         // +t: закрываем углы
                float segCenter = DoorGap * 0.5f + seg * 0.5f;
                Vector2 Along(float a) => horizontal ? new Vector2(a, sign * off) : new Vector2(sign * off, a);
                Vector2 Size(float l) => horizontal ? new Vector2(l, t) : new Vector2(t, l);
                Wall("Wall_" + side + "_A", walls, Along(-segCenter), Size(seg));
                Wall("Wall_" + side + "_B", walls, Along(segCenter), Size(seg));

                var filler = Wall("Gap_" + side, walls, Along(0), Size(DoorGap)).gameObject;
                var door = Go("Door_" + side, parent, Along(0));
                var blocker = door.AddComponent<BoxCollider2D>(); blocker.size = Size(DoorGap); door.layer = Walls;
                var locked = Rect("Locked", door.transform, Vector2.zero, Size(DoorGap), DoorColor, -45, Walls);
                var dv = door.AddComponent<DoorView>();
                UiKit.Set(dv, "blocker", blocker); UiKit.Set(dv, "lockedVisual", locked);
                var anchor = Go("Anchor_" + side, parent, horizontal ? new Vector2(0, sign * (h * 0.5f + t)) : new Vector2(sign * (w * 0.5f + t), 0)).transform;
                result.Add(new SocketParts { side = side, anchor = anchor, door = dv, wall = filler });
            }
            return result;
        }

        static GameObject NewRoom(string name, RoomType[] types, RoomSize size, Vector2 dims, out List<SocketParts> sockets, out RoomView view)
        {
            var go = Go(name, null);
            sockets = RoomShell(go.transform, dims, FloorColor);
            Trigger(go, dims - Vector2.one * 0.5f);
            view = go.AddComponent<RoomView>();
            var so = new SerializedObject(view);
            var tp = so.FindProperty("types"); tp.arraySize = types.Length;
            for (int i = 0; i < types.Length; i++) tp.GetArrayElementAtIndex(i).intValue = (int)types[i];
            so.FindProperty("size").intValue = (int)size;
            var sp = so.FindProperty("sockets"); sp.arraySize = sockets.Count;
            for (int i = 0; i < sockets.Count; i++)
            {
                var e = sp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("side").intValue = (int)sockets[i].side;
                e.FindPropertyRelative("anchor").objectReferenceValue = sockets[i].anchor;
                e.FindPropertyRelative("door").objectReferenceValue = sockets[i].door;
                e.FindPropertyRelative("wall").objectReferenceValue = sockets[i].wall;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // точки
            var points = Go("SpawnPoints", go.transform).transform;
            var spawns = new List<Object>();
            float sx = dims.x * 0.5f - 2.5f, sy = dims.y * 0.5f - 2.5f;
            foreach (var p in new[] { new Vector2(-sx, sy), new Vector2(sx, sy), new Vector2(-sx, -sy), new Vector2(sx, -sy), new Vector2(0, sy), new Vector2(0, -sy) })
                spawns.Add(Go("Spawn", points, p).transform);
            UiKit.SetArray(view, "spawnPoints", spawns.ToArray());
            UiKit.Set(view, "chestPoint", Go("ChestPoint", go.transform, new Vector2(0, 1.5f)).transform);
            UiKit.Set(view, "portalPoint", Go("PortalPoint", go.transform, new Vector2(0, -1.5f)).transform);

            // модификаторы: индекс = RoomModifier (None, Darkness, LowBulletGravity, LavaFloor, DoubleElites)
            var mods = Go("Modifiers", go.transform).transform;
            var dark = Rect("Darkness", mods, Vector2.zero, dims, new Color(0, 0, 0, 0.55f), 60).gameObject;
            dark.SetActive(false);
            var lava = Go("LavaFloor", mods);
            var lavaPrefab = LoadPrefab("World/hazard_lava");
            foreach (var p in new[] { new Vector2(-dims.x * 0.25f, 0), new Vector2(dims.x * 0.25f, 0), new Vector2(0, dims.y * 0.25f) })
                ((GameObject)PrefabUtility.InstantiatePrefab(lavaPrefab, lava.transform)).transform.localPosition = p;
            lava.SetActive(false);
            UiKit.SetArray(view, "modifierVisuals", null, dark, null, lava, null);
            return go;
        }

        static void SaveRoom(GameObject go, string name)
        {
            var prefab = Save(go, "Rooms/" + name);
            BuiltRooms.Add(prefab.GetComponent<RoomView>());
        }

        static readonly Vector2 Small = new Vector2(12, 10), Medium = new Vector2(16, 12), Large = new Vector2(20, 16), Long = new Vector2(24, 10);

        static void BuildRooms()
        {
            BuiltRooms.Clear();
            SaveRoom(NewRoom("room_start", new[] { RoomType.Start }, RoomSize.Medium, Medium, out _, out _), "room_start");

            var cs = NewRoom("room_combat_small", new[] { RoomType.Combat }, RoomSize.Small, Small, out _, out _);
            SaveRoom(cs, "room_combat_small");
            var cm = NewRoom("room_combat_medium", new[] { RoomType.Combat }, RoomSize.Medium, Medium, out _, out _);
            Place("World/prop_cover", cm.transform, new Vector2(-3, 1)); Place("World/prop_barrel", cm.transform, new Vector2(3, -1));
            SaveRoom(cm, "room_combat_medium");
            var cl = NewRoom("room_combat_large", new[] { RoomType.Combat }, RoomSize.Large, Large, out _, out _);
            Place("World/prop_cover", cl.transform, new Vector2(-4, 3)); Place("World/prop_cover", cl.transform, new Vector2(4, -3));
            Place("World/prop_barrel", cl.transform, new Vector2(5, 4)); Place("World/hazard_spikes", cl.transform, new Vector2(0, -4));
            SaveRoom(cl, "room_combat_large");
            var clg = NewRoom("room_combat_long", new[] { RoomType.Combat }, RoomSize.Long, Long, out _, out _);
            Place("World/prop_cover", clg.transform, new Vector2(-6, 0)); Place("World/prop_cover", clg.transform, new Vector2(6, 0));
            SaveRoom(clg, "room_combat_long");

            SaveRoom(NewRoom("room_elite", new[] { RoomType.Elite }, RoomSize.Medium, Medium, out _, out _), "room_elite");
            SaveRoom(NewRoom("room_miniboss", new[] { RoomType.MiniBoss }, RoomSize.Large, Large, out _, out _), "room_miniboss");
            SaveRoom(NewRoom("room_treasure", new[] { RoomType.Treasure }, RoomSize.Small, Small, out _, out _), "room_treasure");
            SaveRoom(NewRoom("room_secret", new[] { RoomType.Secret }, RoomSize.Small, Small, out _, out _), "room_secret");

            var forge = NewRoom("room_forge", new[] { RoomType.Forge }, RoomSize.Medium, Medium, out _, out _);
            Place("Interactables/prop_forge", forge.transform, new Vector2(0, 2));
            SaveRoom(forge, "room_forge");

            SaveRoom(MerchantRoom(), "room_merchant");

            var fountain = NewRoom("room_fountain", new[] { RoomType.Fountain }, RoomSize.Small, Small, out _, out _);
            var fv = Go("Fountain", fountain.transform, new Vector2(0, 1)).AddComponent<FountainView>();
            var water = Art(Sprite("Water", fv.transform, CircleSprite, Vector2.zero, new Color(0.17f, 0.6f, 0.96f), 2f, 0), ArtSprite("Props/prop_fountain"));
            UiKit.Set(fv, "water", water);
            fv.fullHeal = ServicePoint("FullHeal", fv.transform, new Vector2(-1.5f, -2f), new Color(0.9f, 0.3f, 0.4f));
            fv.maxHp = ServicePoint("MaxHp", fv.transform, new Vector2(1.5f, -2f), new Color(0.95f, 0.75f, 0.3f));
            SaveRoom(fountain, "room_fountain");

            var shrine = NewRoom("room_shrine", new[] { RoomType.Shrine }, RoomSize.Small, Small, out _, out _);
            var sv = Go("Shrine", shrine.transform, new Vector2(0, 1)).AddComponent<ShrineView>();
            Art(Rect("Pillar", sv.transform, new Vector2(0, 0.8f), new Vector2(1.2f, 1.6f), new Color(0.45f, 0.3f, 0.6f), 0), ArtSprite("Props/prop_shrine"));
            sv.altar = ServicePoint("Altar", sv.transform, new Vector2(0, -1f), new Color(0.6f, 0.4f, 0.9f));
            SaveRoom(shrine, "room_shrine");

            var cage = NewRoom("room_helper_cage", new[] { RoomType.HelperCage }, RoomSize.Small, Small, out _, out _);
            var cg = Go("Cage", cage.transform, new Vector2(0, 0.5f));
            Trigger(cg, new Vector2(1.6f, 1.6f));
            var closed = Art(Rect("Closed", cg.transform, Vector2.zero, new Vector2(1.4f, 1.6f), new Color(0.55f, 0.55f, 0.6f), 0), ArtSprite("Props/prop_cage")).gameObject;
            var opened = Rect("Opened", cg.transform, new Vector2(0, -0.6f), new Vector2(1.4f, 0.3f), new Color(0.35f, 0.35f, 0.4f), 0).gameObject;
            opened.SetActive(false);
            var cv = cg.AddComponent<HelperCageView>();
            UiKit.Set(cv, "helperPrefab", LoadPrefab<FotF.View.Allies.HelperView>("World/helper"));
            UiKit.Set(cv, "closedVisual", closed); UiKit.Set(cv, "openedVisual", opened);
            SaveRoom(cage, "room_helper_cage");

            var landmark = NewRoom("room_landmark", new[] { RoomType.Landmark }, RoomSize.Large, Large, out _, out var lv);
            Rect("Throne", landmark.transform, new Vector2(0, 5.5f), new Vector2(2.5f, 2f), new Color(0.75f, 0.55f, 0.2f), -10);
            Rect("Carpet", landmark.transform, new Vector2(0, -1), new Vector2(3, 11), new Color(0.55f, 0.15f, 0.2f), -90);
            var lspawns = Go("EliteSpawns", landmark.transform).transform;
            UiKit.SetArray(lv, "spawnPoints", Go("Spawn", lspawns, new Vector2(-4, 3)).transform, Go("Spawn", lspawns, new Vector2(4, 3)).transform);
            UiKit.Set(lv, "chestPoint", Go("RewardPoint", landmark.transform, new Vector2(0, 3.5f)).transform);
            SaveRoom(landmark, "room_landmark");

            BuildBossArena();
        }

        static GameObject MerchantRoom()
        {
            var room = NewRoom("room_merchant", new[] { RoomType.Merchant }, RoomSize.Medium, Medium, out _, out _);
            var m = Go("Merchant", room.transform, new Vector2(0, 3), Enemy);
            var body = Rect("Body", m.transform, new Vector2(0, 0.7f), new Vector2(1f, 1.4f), new Color(0.35f, 0.7f, 0.45f), 0, Enemy);
            var merchantArt = AssetDatabase.LoadAssetAtPath<FotF.View.Animation.SpriteAnimationSet>(Root + "/Art/Sprites/NPC/Merchant/anim_merchant.asset");
            if (merchantArt && merchantArt.clips.Length > 0 && merchantArt.clips[0].side.Length > 0)
            {   // торговец PixelLab: анимация покоя, опора у ног
                Art(body, merchantArt.clips[0].side[0]);
                body.transform.localPosition = Vector3.zero;
                UiKit.Set(body.gameObject.AddComponent<FotF.View.Animation.DirectionalSpriteAnimator>(), "animationSet", merchantArt);
            }
            var stall = ArtSprite("Props/prop_merchant_stall");
            if (stall) Sprite("Stall", room.transform, stall, new Vector2(-5.5f, 3.2f), Color.white, 1f, 0);
            var col = m.AddComponent<BoxCollider2D>(); col.size = new Vector2(1f, 1.4f); col.offset = new Vector2(0, 0.7f);
            var speech = WorldText("Speech", m.transform, new Vector2(0, 2.2f), "", 2.5f);
            Rect("Counter", room.transform, new Vector2(0, 1.6f), new Vector2(10, 0.8f), new Color(0.45f, 0.3f, 0.2f), -20);
            var mv = m.AddComponent<MerchantView>();
            UiKit.Set(mv, "body", body); UiKit.Set(mv, "speech", speech);
            var slots = new List<ServicePointView>();
            for (int i = 0; i < 7; i++) slots.Add(ServicePoint("Slot" + i, room.transform, new Vector2(-4.5f + i * 1.5f, -0.5f), new Color(0.8f, 0.8f, 0.85f)));
            mv.slots = slots.ToArray();
            mv.sellCounter = ServicePoint("SellCounter", room.transform, new Vector2(5.5f, 3f), new Color(0.95f, 0.75f, 0.3f));
            YSort(m);
            return room;
        }

        /// <summary>Точка взаимодействия (E): триггер, иконка, подпись.</summary>
        public static ServicePointView ServicePoint(string name, Transform parent, Vector2 pos, Color color)
        {
            var go = Go(name, parent, pos);
            Trigger(go, new Vector2(1.1f, 1.1f));
            Rect("Base", go.transform, new Vector2(0, -0.35f), new Vector2(1f, 0.3f), color * 0.6f, -20);
            var icon = Sprite("Icon", go.transform, BoxSprite, new Vector2(0, 0.15f), color, 0.6f, 5);
            var label = WorldText("Label", go.transform, new Vector2(0, 0.9f), "", 2f);
            var sp = go.AddComponent<ServicePointView>();
            UiKit.Set(sp, "label", label); UiKit.Set(sp, "icon", icon);
            return sp;
        }

        static GameObject Place(string prefab, Transform parent, Vector2 pos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(prefab), parent);
            go.transform.localPosition = pos;
            return go;
        }

        static void BuildBossArena()
        {
            var dims = new Vector2(26, 20);
            var go = Go("boss_arena", null);
            var sockets = RoomShell(go.transform, dims, new Color32(0x3e, 0x27, 0x31, 0xff));
            foreach (var s in sockets) { s.door.gameObject.SetActive(false); s.wall.SetActive(true); }   // арена закрыта со всех сторон
            Trigger(go, dims - Vector2.one);
            var boss = Place("Boss/boss_golem", go.transform, new Vector2(0, 3));
            var view = go.AddComponent<BossArenaView>();
            UiKit.Set(view, "heroEntry", Go("HeroEntry", go.transform, new Vector2(0, -7)).transform);
            UiKit.Set(view, "boss", boss.GetComponent<BossGolemController>());
            UiKit.Set(view, "rewardPoint", Go("RewardPoint", go.transform, new Vector2(0, -2)).transform);
            Save(go, "Rooms/boss_arena");
        }
    }
}
