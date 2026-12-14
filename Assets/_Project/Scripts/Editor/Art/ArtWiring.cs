using System.Collections.Generic;
using System.IO;
using System.Linq;
using FotF.Data;
using FotF.View.Animation;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace FotF.EditorTools.Art
{
    /// <summary>
    /// Подключение сгенерированного арта (Tools/art/pack_chars.py кладёт ленты кадров в Art/Sprites):
    /// нарезка лент на кадры с опорой у ног, наборы анимаций anim_&lt;id&gt;.asset, спрайты оружия в WeaponDefinition.
    /// Префабы потом пересобирает «FotF → Собрать → Срез» — он берёт anim_&lt;id&gt;, если набор есть.
    /// </summary>
    public static class ArtWiring
    {
        const string Sprites = "Assets/_Project/Art/Sprites";
        static readonly string[] Clips = { "idle", "walk", "run", "windup", "attack", "death", "dash" };
        static readonly Dictionary<string, (float fps, bool loop)> ClipTiming = new Dictionary<string, (float, bool)>
        {
            ["idle"] = (8f, true), ["walk"] = (10f, true), ["run"] = (12f, true), ["windup"] = (10f, false),
            ["attack"] = (12f, false), ["death"] = (12f, false), ["dash"] = (14f, false),
        };

        /// <summary>Для batchmode: подключить арт → пересобрать срез → снимок витрины.</summary>
        public static void BatchRebuild()
        {
            WireAll();
            FotF.EditorTools.Build.SliceBuilder.BuildAll();
            ArtPreview.Render();
        }

        [MenuItem("FotF/Арт/Подключить сгенерированный арт")]
        public static void WireAll()
        {
            int sets = 0, weapons = 0;
            foreach (var kind in new[] { "Enemies", "Bosses", "NPC" })
            {
                var root = Path.Combine(Sprites, kind).Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(root)) continue;
                foreach (var dir in AssetDatabase.GetSubFolders(root))
                    if (BuildSideSet(dir)) sets++;
            }
            if (AssetDatabase.IsValidFolder(Sprites + "/Heroes/Mage") && BuildHeroSet(Sprites + "/Heroes/Mage", "hero_mage", "anim_mage")) sets++;
            weapons = WireWeapons();
            WireItems();
            int fx = WireFx();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Art] эффектов подключено: {fx}");
            Debug.Log($"[Art] наборов анимаций: {sets}, оружия подключено: {weapons}");
        }

        /// <summary>Набор вбок (враг/босс/NPC): ленты *_&lt;clip&gt;_side.png → clips, вниз/вверх — те же кадры (Art Bible §5: бок + зеркало).</summary>
        static bool BuildSideSet(string dir)
        {
            var strips = Directory.GetFiles(dir, "*_side.png").Select(p => p.Replace('\\', '/')).ToArray();
            if (strips.Length == 0 || dir.EndsWith("/Skeleton")) return false;   // скелет S2 собран раньше вручную
            var prefix = CommonPrefix(strips.Select(Path.GetFileNameWithoutExtension));
            var id = prefix.Substring(prefix.IndexOf('_') + 1).TrimEnd('_');
            var clips = new List<SpriteAnimationSet.Clip>();
            foreach (var name in Clips)
            {
                var path = $"{dir}/{prefix}{name}_side.png";
                if (!File.Exists(path)) continue;
                var frames = SliceStrip(path);
                var (fps, loop) = ClipTiming[name];
                clips.Add(new SpriteAnimationSet.Clip { name = name, fps = fps, loop = loop, side = frames, down = frames, up = frames });
            }
            if (clips.Count == 0) return false;
            SaveSet($"{dir}/anim_{id}.asset", clips);
            return true;
        }

        /// <summary>Герой: ленты hero_&lt;x&gt;_&lt;clip&gt;_&lt;east|south|north&gt;.png, как у Рыцаря.</summary>
        static bool BuildHeroSet(string dir, string prefix, string asset)
        {
            var clips = new List<SpriteAnimationSet.Clip>();
            foreach (var name in Clips)
            {
                string P(string d) => $"{dir}/{prefix}_{name}_{d}.png";
                if (!File.Exists(P("east"))) continue;
                var side = SliceStrip(P("east"));
                var down = File.Exists(P("south")) ? SliceStrip(P("south")) : side;
                var up = File.Exists(P("north")) ? SliceStrip(P("north")) : side;
                var (fps, loop) = ClipTiming[name];
                clips.Add(new SpriteAnimationSet.Clip { name = name, fps = fps, loop = loop, side = side, down = down, up = up });
            }
            if (clips.Count == 0) return false;
            SaveSet($"{dir}/{asset}.asset", clips);
            return true;
        }

        static void SaveSet(string path, List<SpriteAnimationSet.Clip> clips)
        {
            var set = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(path);
            if (!set) { set = ScriptableObject.CreateInstance<SpriteAnimationSet>(); AssetDatabase.CreateAsset(set, path); }
            set.clips = clips.ToArray();
            EditorUtility.SetDirty(set);
        }

        /// <summary>Лента квадратных кадров → спрайты; опора — середина по X, по Y — нижняя непрозрачная строка ленты (ноги).</summary>
        public static Sprite[] SliceStrip(string path)
        {
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));
            int h = tex.height, n = Mathf.Max(1, tex.width / h);
            var px = tex.GetPixels32();
            int feet = h;
            for (int y = 0; y < h && feet == h; y++)
                for (int x = 0; x < tex.width; x++) if (px[y * tex.width + x].a > 0) { feet = y; break; }
            if (feet == h) feet = 0;
            Object.DestroyImmediate(tex);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.spriteImportMode = SpriteImportMode.Multiple;
            var factory = new SpriteDataProviderFactories(); factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(importer); dp.InitSpriteEditorDataProvider();
            var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            var baseName = Path.GetFileNameWithoutExtension(path);
            var rects = new List<SpriteRect>();
            for (int i = 0; i < n; i++)
            {
                var name = $"{baseName}_{i:00}";
                rects.Add(new SpriteRect
                {
                    name = name, rect = new Rect(i * h, 0, h, h), alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, (float)feet / h),
                    spriteID = old.TryGetValue(name, out var id) ? id : GUID.Generate(),
                });
            }
            dp.SetSpriteRects(rects.ToArray());
            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            dp.Apply();
            importer.SaveAndReimport();
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            return rects.Select(r => sprites[r.name]).ToArray();
        }

        /// <summary>
        /// Хват (Art Bible §5.1): угол, куда смотрит остриё/ствол на картинке, и точки в пикселях от левого верхнего угла —
        /// ведущая рука (она же опора спрайта), вторая рука, дуло. Размечено по спрайтам (Logs/weapons_grip.png).
        /// </summary>
        static readonly Dictionary<string, (float fwd, Vector2 grip, Vector2 second, Vector2 muzzle)> Grips = new Dictionary<string, (float, Vector2, Vector2, Vector2)>
        {
            ["weapon_eternal_sword"] = (225f, new Vector2(22, 10), default, new Vector2(5, 27)),
            ["weapon_duelist_sabre"] = (45f, new Vector2(11, 22), default, new Vector2(25, 4)),
            ["weapon_sledgehammer"] = (45f, new Vector2(11, 37), new Vector2(17, 31), new Vector2(32, 17)),
            ["weapon_golem_fist"] = (45f, new Vector2(11, 37), new Vector2(16, 32), new Vector2(25, 22)),
            ["weapon_nailgun"] = (0f, new Vector2(9, 15), default, new Vector2(27, 6)),
            ["weapon_sawed_off"] = (45f, new Vector2(11, 23), new Vector2(20, 12), new Vector2(25, 5)),
            ["weapon_rattler"] = (45f, new Vector2(19, 35), new Vector2(29, 29), new Vector2(37, 10)),
            ["weapon_repeating_crossbow"] = (45f, new Vector2(9, 23), new Vector2(19, 15), new Vector2(28, 5)),
            ["weapon_hunting_bow"] = (315f, new Vector2(18, 16), new Vector2(13, 15), new Vector2(19, 17)),
            ["weapon_ember_staff"] = (45f, new Vector2(8, 22), default, new Vector2(20, 10)),
            ["weapon_frost_staff"] = (45f, new Vector2(10, 22), default, new Vector2(21, 8)),
            ["weapon_spark_staff"] = (45f, new Vector2(10, 22), default, new Vector2(25, 6)),
            ["weapon_storm_staff"] = (45f, new Vector2(9, 22), default, new Vector2(23, 8)),
        };

        /// <summary>Оружие: weapon_&lt;id&gt;.png → WeaponDefinition.sprite, угол, точки хвата; опора спрайта — в ведущей руке.</summary>
        static int WireWeapons()
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets/_Project/Data/Weapons" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var file = def.id.Replace("weapon.", "weapon_");
                var path = $"{Sprites}/Weapons/{file}.png";
                if (!File.Exists(path)) continue;
                var tex = new Texture2D(2, 2); tex.LoadImage(File.ReadAllBytes(path));
                var bounds = OpaqueBounds(tex); int w = tex.width, hh = tex.height; Object.DestroyImmediate(tex);
                if (!Grips.TryGetValue(file, out var g))
                {   // новое оружие без разметки: рукоять внизу-слева, хват — четверть диагонали видимой части
                    var auto = new Vector2(bounds.xMin + bounds.width * 0.25f, bounds.yMin + bounds.height * 0.25f);
                    g = (45f, new Vector2(Mathf.Round(auto.x), Mathf.Round(hh - auto.y)), default, new Vector2(bounds.xMax - 2, hh - bounds.yMax + 2));
                    Debug.LogWarning($"[Art] {file}: точки хвата не размечены, взяты автоматически — проверь Logs/weapons_grip.png");
                }
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spriteMode = (int)SpriteImportMode.Single;
                importer.SetTextureSettings(settings);
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePivot = new Vector2((g.grip.x + 0.5f) / w, 1f - (g.grip.y + 0.5f) / hh);   // центр пикселя рукояти
                importer.SaveAndReimport();
                def.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                def.spriteForwardAngle = g.fwd;
                def.gripPixel = g.grip; def.secondGripPixel = g.second; def.muzzlePixel = g.muzzle;
                EditorUtility.SetDirty(def);
                count++;
            }
            return count;
        }

        /// <summary>Иконки предметов (ItemPickupView): Art/Sprites/Pickups/*.png → ConsumableDefinition.icon.</summary>
        // ---------- Эффекты (PixelLab /vfx → Tools/art/place_vfx.py) ----------

        /// <summary>Лента эффекта → поле FxLibrary. Вид снаряда для семейств без стихии — WeaponFamily → файл.</summary>
        static readonly (string file, string slot)[] FxSlots =
        {
            ("fx_explosion", "explosion"), ("fx_hit_spark", "hitSpark"), ("fx_wall_hit", "wallHit"), ("fx_muzzle_flash", "muzzleFlash"),
            ("fx_death_puff", "deathPuff"), ("fx_dash_dust", "dashDust"), ("fx_heal", "heal"), ("fx_pickup_sparkle", "pickupSparkle"),
            ("fx_fire_bolt", "fireBolt"), ("fx_frost_shard", "frostShard"), ("fx_spark_bolt", "sparkBolt"), ("fx_storm_orb", "stormOrb"),
            ("fx_enemy_bolt", "enemyBolt"), ("fx_fire_hit", "fireHit"), ("fx_frost_hit", "frostHit"), ("fx_shock_hit", "shockHit"),
            ("fx_arrow", null), ("fx_pellet", null),
        };

        [System.Serializable] class FxJobSize { public int w, h; }
        [System.Serializable] class FxJobAnchor { public float x, y; }
        [System.Serializable] class FxJob { public FxJobSize canvas; public int fps; public bool loop; public FxJobAnchor anchor; }

        static int WireFx()
        {
            const string dataDir = "Assets/_Project/Data/FX";
            if (!AssetDatabase.IsValidFolder(dataDir)) AssetDatabase.CreateFolder("Assets/_Project/Data", "FX");
            var lib = AssetDatabase.LoadAssetAtPath<FxLibrary>(dataDir + "/fx_library.asset");
            if (!lib) { lib = ScriptableObject.CreateInstance<FxLibrary>(); AssetDatabase.CreateAsset(lib, dataDir + "/fx_library.asset"); }
            var so = new SerializedObject(lib);
            var anims = new Dictionary<string, FxAnimation>();
            foreach (var (file, slot) in FxSlots)
            {
                var png = $"{Sprites}/VFX/{file}.png";
                var jobPath = Path.Combine(Application.dataPath, "..", "ArtSource", "raw", "pixellab", "vfx_v1", file, "job.json");
                if (!File.Exists(png) || !File.Exists(jobPath)) continue;
                var job = JsonUtility.FromJson<FxJob>(File.ReadAllText(jobPath));
                int W = (job.canvas.w + 7) / 8 * 8, H = (job.canvas.h + 7) / 8 * 8;
                float ax = job.anchor != null ? job.anchor.x : job.canvas.w * 0.5f, ay = job.anchor != null ? job.anchor.y : job.canvas.h * 0.5f;
                var pivot = new Vector2((ax + (W - job.canvas.w) / 2) / W, 1f - (ay + (H - job.canvas.h) / 2) / H);
                if (file == "fx_muzzle_flash") pivot.x = 0f;                     // вспышка растёт от дула вперёд, а не вокруг него
                var frames = SliceFx(png, W, H, pivot);
                var path = $"{dataDir}/{file}.asset";
                var anim = AssetDatabase.LoadAssetAtPath<FxAnimation>(path);
                if (!anim) { anim = ScriptableObject.CreateInstance<FxAnimation>(); AssetDatabase.CreateAsset(anim, path); }
                anim.id = file; anim.frames = frames; anim.fps = Mathf.Max(1, job.fps); anim.loop = job.loop;
                EditorUtility.SetDirty(anim);
                anims[file] = anim;
                if (slot != null) so.FindProperty(slot).objectReferenceValue = anim;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(lib);
            foreach (var guid in AssetDatabase.FindAssets("t:GameDatabase"))
            {
                var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(AssetDatabase.GUIDToAssetPath(guid));
                db.fx = lib; EditorUtility.SetDirty(db);
                foreach (var w in db.weapons)
                {
                    if (!w) continue;
                    string look = w.family == WeaponFamily.Bow || w.family == WeaponFamily.Crossbow ? "fx_arrow"
                                : w.family == WeaponFamily.Shotgun ? "fx_pellet" : null;
                    w.projectileLook = look != null && anims.TryGetValue(look, out var a) ? a : null;
                    EditorUtility.SetDirty(w);
                }
            }
            return anims.Count;
        }

        /// <summary>Горизонтальная лента кадров W×H → спрайты с общей опорой (якорь эффекта).</summary>
        static Sprite[] SliceFx(string path, int w, int h, Vector2 pivot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.spriteImportMode = SpriteImportMode.Multiple;
            var tex = new Texture2D(2, 2); tex.LoadImage(File.ReadAllBytes(path));
            int n = Mathf.Max(1, tex.width / w); Object.DestroyImmediate(tex);
            var factory = new SpriteDataProviderFactories(); factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(importer); dp.InitSpriteEditorDataProvider();
            var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            var baseName = Path.GetFileNameWithoutExtension(path);
            var rects = new List<SpriteRect>();
            for (int i = 0; i < n; i++)
            {
                var name = $"{baseName}_{i:00}";
                rects.Add(new SpriteRect { name = name, rect = new Rect(i * w, 0, w, h), alignment = SpriteAlignment.Custom, pivot = pivot,
                                           spriteID = old.TryGetValue(name, out var id) ? id : GUID.Generate() });
            }
            dp.SetSpriteRects(rects.ToArray());
            dp.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            dp.Apply();
            importer.SaveAndReimport();
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            return rects.Select(r => sprites[r.name]).ToArray();
        }

        static void WireItems()
        {
            var map = new Dictionary<string, string>
            {
                ["item_bomb"] = "pickup_bomb", ["item_chest_heart"] = "pickup_heart", ["item_spare_heart"] = "pickup_heart",
                ["item_potion_hp_small"] = "pickup_potion", ["item_potion_hp_big"] = "pickup_potion",
                ["item_potion_mana"] = "pickup_potion_mana", ["item_potion_mixed"] = "pickup_potion_mixed",
            };
            foreach (var kv in map)
            {
                var def = AssetDatabase.LoadAssetAtPath<ConsumableDefinition>($"Assets/_Project/Data/Items/{kv.Key}.asset");
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{Sprites}/Pickups/{kv.Value}.png");
                if (!def || !icon) continue;
                def.icon = icon; EditorUtility.SetDirty(def);
            }
        }

        static RectInt OpaqueBounds(Texture2D t)
        {
            var px = t.GetPixels32(); int x0 = t.width, y0 = t.height, x1 = -1, y1 = -1;
            for (int y = 0; y < t.height; y++)
                for (int x = 0; x < t.width; x++)
                    if (px[y * t.width + x].a > 0) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
            return x1 < 0 ? new RectInt(0, 0, t.width, t.height) : new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        static string CommonPrefix(IEnumerable<string> names)
        {
            // enemy_rat_idle_side → enemy_rat_ : отрезаем «<clip>_side»
            var any = names.First();
            foreach (var c in Clips)
            {
                var tail = "_" + c + "_side";
                if (any.EndsWith(tail)) return any.Substring(0, any.Length - tail.Length + 1);
            }
            return any.Substring(0, any.LastIndexOf('_', any.LastIndexOf('_') - 1) + 1);
        }
    }
}
