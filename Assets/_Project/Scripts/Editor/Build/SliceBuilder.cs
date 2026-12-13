using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FotF.EditorTools.Build
{
    /// <summary>
    /// FotF → Собрать → Срез (ASSEMBLY_CHECKLIST п.1, 4, 5): слои EnemyFlying/Cover и матрица, префабы врагов/босса/комнат/сервисов/FX,
    /// сцены Refuge, Prologue, Run и Build Settings. Серая коробка: белые спрайты с оттенком, раскладка минимальная —
    /// дальше всё правится в Inspector. Повторный запуск пересобирает сгенерированные префабы и сцены.
    /// </summary>
    public static partial class SliceBuilder
    {
        public const string Root = "Assets/_Project";
        public const string PrefabRoot = Root + "/Prefabs";
        public const string GreyboxSpriteDir = Root + "/Art/Sprites/Greybox";
        public const int Walls = 8, Hero = 9, Enemy = 10, Projectile = 11;
        public static int EnemyFlying => LayerMask.NameToLayer("EnemyFlying");
        public static int Cover => LayerMask.NameToLayer("Cover");
        public static LayerMask Mask(params int[] layers) { int m = 0; foreach (var l in layers) if (l >= 0) m |= 1 << l; return m; }
        public static LayerMask EnemyMask => Mask(Enemy, EnemyFlying, Cover);
        public static LayerMask HittableMask => Mask(Enemy, EnemyFlying, Projectile, Cover);
        public static LayerMask WallMask => Mask(Walls);
        public static LayerMask SightMask => Mask(Walls, Cover);

        // Цвета серой коробки (оттенки поверх белых спрайтов).
        public static readonly Color FloorColor = new Color32(0x3a, 0x44, 0x66, 0xff);
        public static readonly Color FloorAltColor = new Color32(0x26, 0x2b, 0x44, 0xff);
        public static readonly Color WallColor = new Color32(0x5a, 0x69, 0x88, 0xff);
        public static readonly Color DoorColor = new Color32(0xbe, 0x4a, 0x2f, 0xff);
        public static readonly Color TelegraphColor = new Color(1f, 0f, 0.27f, 0.4f);

        [MenuItem("FotF/Собрать/Срез: слои, префабы, сцены Refuge, Prologue, Run")]
        public static void BuildAll()
        {
            if (!AssetDatabase.LoadAssetAtPath<FotF.Data.GameDatabase>(Data.BalanceImporter.DatabasePath))
            { Debug.LogError("[Build] нет game_database — сначала FotF → Данные → Импорт баланса"); return; }
            EnsureLayers();
            EnsureGreyboxSprites();
            BuildPrefabs();
            BuildRooms();
            BuildScenes();
            UiBuilder.UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Build] срез собран");
        }

        // ---------- п.1 слои и физика ----------
        public static void EnsureLayers()
        {
            var tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var so = new SerializedObject(tagManager);
            var layers = so.FindProperty("layers");
            AddLayer(layers, "EnemyFlying", 12);
            AddLayer(layers, "Cover", 13);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(tagManager);

            int fly = EnemyFlying, cover = Cover;
            for (int i = 0; i < 32; i++) Physics2D.IgnoreLayerCollision(fly, i, Physics2D.GetIgnoreLayerCollision(Enemy, i));
            Physics2D.IgnoreLayerCollision(fly, fly, Physics2D.GetIgnoreLayerCollision(Enemy, Enemy));
            for (int i = 0; i < 32; i++) Physics2D.IgnoreLayerCollision(cover, i, Physics2D.GetIgnoreLayerCollision(Walls, i));
            Physics2D.IgnoreLayerCollision(fly, cover, true);           // летуны пролетают над укрытиями
            var physics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset");
            if (physics.Length > 0) AssetDatabase.SaveAssetIfDirty(physics[0]);
        }

        static void AddLayer(SerializedProperty layers, string name, int preferred)
        {
            for (int i = 8; i < 32; i++) if (layers.GetArrayElementAtIndex(i).stringValue == name) return;
            if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(preferred).stringValue)) { layers.GetArrayElementAtIndex(preferred).stringValue = name; return; }
            for (int i = 8; i < 32; i++)
                if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) { layers.GetArrayElementAtIndex(i).stringValue = name; return; }
            Debug.LogError("[Build] нет свободного слоя для " + name);
        }

        // ---------- белые спрайты серой коробки ----------
        public static Sprite BoxSprite => LoadSprite("gb_box");
        public static Sprite CircleSprite => LoadSprite("gb_circle");
        public static Sprite RingSprite => LoadSprite("gb_ring");
        public static Sprite LineSprite => LoadSprite("gb_line");
        static Sprite LoadSprite(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(GreyboxSpriteDir + "/" + n + ".png");

        static void EnsureGreyboxSprites()
        {
            Directory.CreateDirectory(GreyboxSpriteDir);
            WriteSprite("gb_box", (x, y) => true, new Vector2(0.5f, 0.5f));
            WriteSprite("gb_circle", (x, y) => Dist(x, y) <= 15.5f, new Vector2(0.5f, 0.5f));
            WriteSprite("gb_ring", (x, y) => { var d = Dist(x, y); return d <= 15.5f && d >= 13f; }, new Vector2(0.5f, 0.5f));
            WriteSprite("gb_line", (x, y) => true, new Vector2(0f, 0.5f));
        }

        static float Dist(int x, int y) => Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16, 16));

        static void WriteSprite(string name, System.Func<int, int, bool> filled, Vector2 pivot)
        {
            var path = GreyboxSpriteDir + "/" + name + ".png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) tex.SetPixel(x, y, filled(x, y) ? Color.white : new Color(1, 1, 1, 0));
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            bool dirty = settings.spriteMeshType != SpriteMeshType.FullRect || settings.spriteAlignment != (int)SpriteAlignment.Custom || settings.spritePivot != pivot;
            if (!dirty) return;
            settings.spriteMeshType = SpriteMeshType.FullRect;           // Sliced/Tiled-размер без масштаба трансформа
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }

        // ---------- кирпичики ----------
        public static GameObject Go(string name, Transform parent, Vector2 pos = default, int layer = 0)
        {
            var go = new GameObject(name) { layer = layer };
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go;
        }

        /// <summary>Прямоугольник size (юниты) белым спрайтом с оттенком, без масштаба трансформа.</summary>
        public static SpriteRenderer Rect(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int order = 0, int layer = 0)
        {
            var go = Go(name, parent, pos, layer);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BoxSprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public static Sprite FloorTile => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Sprites/Env/env_castle_floor.png");
        public static Sprite WallTile => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Sprites/Env/env_castle_wall.png");

        /// <summary>Прямоугольник → плитка тайлсета замка R3 (Tiled), если плитка есть; иначе остаётся серая коробка.</summary>
        public static SpriteRenderer Tiled(SpriteRenderer sr, Sprite tile, Color tint)
        {
            if (!tile || !sr) return sr;
            var size = sr.size;
            sr.sprite = tile; sr.drawMode = SpriteDrawMode.Tiled; sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size; sr.color = tint;
            return sr;
        }

        /// <summary>Спрайт сгенерированного арта: Art/Sprites/&lt;rel&gt;.png или null (тогда остаётся серая коробка).</summary>
        public static Sprite ArtSprite(string rel) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Sprites/" + rel + ".png");

        /// <summary>Заменить серую заглушку на арт в натуральную величину (пиксель-в-пиксель, PPU 32), без оттенка.</summary>
        public static SpriteRenderer Art(SpriteRenderer sr, Sprite art, float scale = 1f)
        {
            if (!art || !sr) return sr;
            sr.drawMode = SpriteDrawMode.Simple; sr.sprite = art; sr.color = Color.white;
            sr.transform.localScale = Vector3.one * scale;
            return sr;
        }

        public static SpriteRenderer Sprite(string name, Transform parent, Sprite sprite, Vector2 pos, Color color, float scale = 1f, int order = 0, int layer = 0)
        {
            var go = Go(name, parent, pos, layer);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.color = color; sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Стена: видимый прямоугольник + BoxCollider2D на слое Walls.</summary>
        public static BoxCollider2D Wall(string name, Transform parent, Vector2 pos, Vector2 size, int layer = Walls)
        {
            var sr = Tiled(Rect(name, parent, pos, size, WallColor, -50, layer), WallTile, Color.white);
            var c = sr.gameObject.AddComponent<BoxCollider2D>();
            c.size = size;
            return c;
        }

        public static BoxCollider2D Trigger(GameObject go, Vector2 size, Vector2 offset = default)
        {
            var c = go.AddComponent<BoxCollider2D>();
            c.isTrigger = true; c.size = size; c.offset = offset;
            return c;
        }

        public static TextMeshPro WorldText(string name, Transform parent, Vector2 pos, string text, float size = 3f, int order = 50)
        {
            var go = Go(name, parent, pos);
            var t = go.AddComponent<TextMeshPro>();
            if (UiKit.Font) t.font = UiKit.Font;
            t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.color = UiKit.TextColor;
            t.rectTransform.sizeDelta = new Vector2(8, 2);
            t.sortingOrder = order;
            return t;
        }

        public static Material FlashMaterial => AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/Materials/mat_flash_white.mat");

        public static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!a) Debug.LogError("[Build] нет ассета " + path);
            return a;
        }

        public static GameObject LoadPrefab(string relPath) => Load<GameObject>(PrefabRoot + "/" + relPath + ".prefab");
        public static T LoadPrefab<T>(string relPath) where T : Component { var go = LoadPrefab(relPath); return go ? go.GetComponent<T>() : null; }

        public static GameObject Save(GameObject root, string relPath) => UiBuilder.SavePrefab(root, PrefabRoot + "/" + relPath + ".prefab");

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        public static SortingGroup YSort(GameObject go) => go.GetComponent<SortingGroup>() ? go.GetComponent<SortingGroup>() : go.AddComponent<SortingGroup>();
    }
}
