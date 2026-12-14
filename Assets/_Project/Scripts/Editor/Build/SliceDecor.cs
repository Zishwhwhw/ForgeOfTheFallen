using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FotF.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using URect = UnityEngine.Rect;

namespace FotF.EditorTools.Build
{
    /// <summary>
    /// Декор (решение 14.12, бесплатный путь). Каждый предмет — префаб Prefabs/Decor (опора внизу, y-сортировка, коллайдер у основания):
    /// их можно таскать руками из Project. Главные предметы — ручная композиция (префаб, сборщик её не перетирает),
    /// остальное досыпает рассыпатель по набору правил DecorRuleSet (Data/Decor): берег, вода, пол, дорожки, мелочи у якорей.
    /// </summary>
    public static partial class SliceBuilder
    {
        static readonly string[] DecorArtDirs = { Root + "/Art/Sprites/Refuge", Root + "/Art/Sprites/Dungeon" };
        const string DecorRulesDir = Root + "/Data/Decor";
        public const string AutoDecorName = "Decor_Auto";

        /// <summary>Твёрдые: коллайдер у основания (героя не пускают).</summary>
        static readonly HashSet<string> SolidDecor = new HashSet<string>
        {
            "l3_campfire", "l3_tent", "l3_tent_b", "l3_jukebox", "l3_sofa", "l3_crate_table", "l3_notice_board", "l3_altar",
            "l3_firewood", "l3_crates_sacks", "l3_barrels", "l3_pot_stand", "l3_crystals", "r2_crates", "r2_rocks", "r2_stalagmite",
            "r2_tent", "r2_campfire", "r2_forge_furnace", "r2_workshop", "r2_portal_arch", "r2_weapon_rack", "d_water_rock", "d_water_rock_b",
            "dg_brazier", "dg_brazier_b", "dg_torch_stand", "dg_torch_stand_b", "dg_rubble", "dg_rubble_b", "dg_rubble_c", "dg_pillar_broken", "dg_pillar_broken_b",
            "dg_crates", "dg_crates_b", "dg_pots", "dg_pots_b", "dg_statue", "dg_statue_b", "dg_banner", "dg_banner_b", "dg_weapon_rack", "dg_weapon_rack_b",
            "dg_throne", "dg_merchant_table",
        };

        /// <summary>Источники света: радиус, яркость, цвет, высота огня над опорой (юниты). Свет мерцает.</summary>
        static readonly Dictionary<string, (float radius, float intensity, Color color, float y)> LitDecor = new Dictionary<string, (float, float, Color, float)>
        {
            ["dg_brazier"] = (5f, 1.1f, new Color(1f, 0.55f, 0.22f), 0.9f),
            ["dg_brazier_b"] = (5f, 1.1f, new Color(1f, 0.55f, 0.22f), 0.9f),
            ["dg_torch_stand"] = (4.5f, 1f, new Color(1f, 0.6f, 0.25f), 1.3f),
            ["dg_torch_stand_b"] = (4.5f, 1f, new Color(1f, 0.6f, 0.25f), 1.3f),
            ["dg_candles"] = (2.2f, 0.7f, new Color(1f, 0.75f, 0.4f), 0.4f),
            ["dg_candles_b"] = (2.2f, 0.7f, new Color(1f, 0.75f, 0.4f), 0.4f),
            ["dg_skull_pile"] = (1.8f, 0.6f, new Color(1f, 0.75f, 0.4f), 0.6f),
            ["d_lantern_floor"] = (2.4f, 0.8f, new Color(1f, 0.72f, 0.35f), 0.4f),
        };

        /// <summary>Плоские: лежат на полу под всем (без сортировки по глубине).</summary>
        static readonly HashSet<string> FlatDecor = new HashSet<string>
        {
            "l3_rug", "l3_bridge", "l3_bedroll", "d_lily", "d_lily_b", "d_pebbles", "d_bones", "d_bones_b",
            "d_shore_rocks", "d_shore_rocks_b", "r2_dock",
            "dg_puddle", "dg_puddle_b", "dg_moss", "dg_moss_b", "dg_cracks", "dg_cracks_b", "dg_cracks_c", "dg_cobweb", "dg_cobweb_b", "dg_grate", "dg_chains", "dg_chains_b",
        };

        /// <summary>
        /// Префаб на каждый спрайт Art/Sprites/Refuge. Существующий обновляется на месте (спрайт и опора) — ссылки и ручные правки
        /// коллайдера живут, вложенные в композицию экземпляры не ломаются.
        /// </summary>
        static void BuildDecorPrefabs()
        {
            foreach (var file in DecorArtDirs.Where(AssetDatabase.IsValidFolder).SelectMany(d => Directory.GetFiles(d, "*.png")))
            {
                var spritePath = file.Replace('\\', '/');
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (!sprite) continue;
                var name = Path.GetFileNameWithoutExtension(spritePath);
                if (name.StartsWith("dg_bars") || name.StartsWith("dg_carpet") || name.StartsWith("dg_icon")) continue;   // плитки и иконки, не предметы
                var path = $"{PrefabRoot}/Decor/{name}.prefab";
                var c = SpriteContent(sprite);
                bool flat = FlatDecor.Contains(name);
                if (File.Exists(path))
                {
                    var contents = PrefabUtility.LoadPrefabContents(path);
                    var sr = contents.transform.Find("Art")?.GetComponent<SpriteRenderer>();
                    if (sr) { sr.sprite = sprite; sr.transform.localPosition = new Vector3(-c.x, -c.y, 0); sr.sortingOrder = FlatOrder(name, flat); }
                    if (!contents.transform.Find("Light")) DecorLight(contents.transform, name, c);
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                    PrefabUtility.UnloadPrefabContents(contents);
                    continue;
                }
                bool solid = SolidDecor.Contains(name);
                var root = Go(name, null, default, solid ? Walls : 0);
                var art = Go("Art", root.transform, new Vector2(-c.x, -c.y)).AddComponent<SpriteRenderer>();
                art.sprite = sprite;
                art.sortingOrder = FlatOrder(name, flat);
                if (!flat) root.AddComponent<SortingGroup>();
                if (solid)
                {   // коллайдер — только у основания: за верх можно зайти (y-сортировка)
                    var bc = root.AddComponent<BoxCollider2D>();
                    bc.size = new Vector2(c.z * 0.75f, Mathf.Min(c.w * 0.35f, 1.2f));
                    bc.offset = new Vector2(0, bc.size.y * 0.5f);
                }
                DecorLight(root.transform, name, c);
                Save(root, "Decor/" + name);
            }
        }

        /// <summary>Плоское — под всем (−50); паутина висит поверх стены (−40, стены −50).</summary>
        static int FlatOrder(string name, bool flat) => !flat ? 0 : name.StartsWith("dg_cobweb") ? -40 : -50;

        static void DecorLight(Transform root, string name, Vector4 content)
        {
            if (!LitDecor.TryGetValue(name, out var l)) return;
            var light = Go("Light", root, new Vector2(0, Mathf.Min(l.y, content.w))).AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            light.pointLightOuterRadius = l.radius; light.pointLightInnerRadius = l.radius * 0.15f;
            light.intensity = l.intensity; light.color = l.color;
            light.gameObject.AddComponent<FotF.View.World.LightFlicker>();
        }

        static GameObject DecorPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/Decor/{name}.prefab");

        /// <summary>Префаб декора основанием в точку pos; flip — зеркало по X.</summary>
        static GameObject PlaceDecor(string name, Transform parent, Vector2 pos, float scale = 1f, bool flip = false)
        {
            var prefab = DecorPrefab(name);
            if (!prefab) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(flip ? -scale : scale, scale, 1f);
            return go;
        }

        /// <summary>Ширина и высота видимой части префаба (юниты, масштаб 1).</summary>
        static Vector2 PrefabSize(GameObject prefab)
        {
            var sr = prefab.GetComponentInChildren<SpriteRenderer>();
            if (!sr || !sr.sprite) return new Vector2(0.6f, 0.6f);
            var c = SpriteContent(sr.sprite);
            return new Vector2(c.z, c.w);
        }

        /// <summary>Прямоугольник видимых пикселей спрайта в мире.</summary>
        static URect Footprint(SpriteRenderer sr)
        {
            var c = SpriteContent(sr.sprite);
            float x = sr.flipX ? -c.x : c.x;
            var a = sr.transform.TransformPoint(new Vector3(x - c.z * 0.5f, c.y));
            var b = sr.transform.TransformPoint(new Vector3(x + c.z * 0.5f, c.y + c.w));
            return URect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        static URect Shrink(URect r, float k) => new URect(r.x + r.width * k, r.y + r.height * k, r.width * (1 - 2 * k), r.height * (1 - 2 * k));

        // ---------- поле зоны: где земля, где вода, где стена, как далеко до края ----------

        /// <summary>Клетки 1×1 юнит: тип и расстояние (в клетках) до клетки другого типа; плюс дорожки (ключевые маршруты).</summary>
        public sealed class DecorField
        {
            public const sbyte Blocked = -1, WaterCell = 0, Land = 1;
            public readonly int W, H; readonly Vector2 _origin;
            readonly sbyte[,] _kind;
            readonly int[,] _dist;
            public readonly List<(Vector2 a, Vector2 b)> Paths = new List<(Vector2, Vector2)>();
            public float PathHalfWidth = 0.7f;

            public DecorField(int w, int h, Vector2 origin, Func<int, int, sbyte> kind)
            {
                W = w; H = h; _origin = origin; _kind = new sbyte[w, h]; _dist = new int[w, h];
                var q = new Queue<Vector2Int>();
                for (int i = 0; i < w; i++)
                    for (int j = 0; j < h; j++) { _kind[i, j] = kind(i, j); _dist[i, j] = int.MaxValue; }
                for (int i = 0; i < w; i++)
                    for (int j = 0; j < h; j++)
                        foreach (var n in N(i, j))
                            if (Kind(n.x, n.y) != _kind[i, j]) { _dist[i, j] = 1; q.Enqueue(new Vector2Int(i, j)); break; }
                while (q.Count > 0)
                {
                    var p = q.Dequeue();
                    foreach (var n in N(p.x, p.y))
                        if (In(n.x, n.y) && _kind[n.x, n.y] == _kind[p.x, p.y] && _dist[n.x, n.y] > _dist[p.x, p.y] + 1)
                        { _dist[n.x, n.y] = _dist[p.x, p.y] + 1; q.Enqueue(n); }
                }
            }

            static IEnumerable<Vector2Int> N(int i, int j)
            {
                yield return new Vector2Int(i + 1, j); yield return new Vector2Int(i - 1, j);
                yield return new Vector2Int(i, j + 1); yield return new Vector2Int(i, j - 1);
            }
            bool In(int i, int j) => i >= 0 && j >= 0 && i < W && j < H;
            sbyte Kind(int i, int j) => In(i, j) ? _kind[i, j] : Blocked;
            Vector2Int Cell(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x - _origin.x), Mathf.FloorToInt(p.y - _origin.y));
            public sbyte KindAt(Vector2 p) { var c = Cell(p); return Kind(c.x, c.y); }
            public int DistAt(Vector2 p) { var c = Cell(p); return In(c.x, c.y) ? _dist[c.x, c.y] : 0; }
            public URect Bounds => new URect(_origin, new Vector2(W, H));
            public float PathDist(Vector2 p) => Paths.Count == 0 ? float.MaxValue : Paths.Min(s => DistToSegment(p, s.a, s.b));
            /// <summary>Клетка выше — стена (для WallBase: факелы, знамёна, обломки у стены).</summary>
            public bool WallAbove(Vector2 p) => KindAt(p + Vector2.up) == Blocked;

            public bool Fits(DecorPlace place, Vector2 p)
            {
                sbyte k = KindAt(p); int d = DistAt(p);
                switch (place)
                {
                    case DecorPlace.Floor: case DecorPlace.NearAnchor: return k == Land && d >= 2;
                    case DecorPlace.Shore: return k == Land && d == 1 && !WallAbove(p);
                    case DecorPlace.WaterEdge: return k == WaterCell && d <= 1;
                    case DecorPlace.Water: return k == WaterCell && d >= 2 && d <= 5;
                    case DecorPlace.Path: return k == Land && PathDist(p) < PathHalfWidth;
                    case DecorPlace.WallBase: return k == Land && d == 1 && WallAbove(p);
                    case DecorPlace.Corner: return k == Land && WallAbove(p) && (KindAt(p + Vector2.left) == Blocked || KindAt(p + Vector2.right) == Blocked);
                    default: return false;
                }
            }

            /// <summary>Центры подходящих клеток (для узких полос — берег, низ стены, углы: Poisson туда почти не попадает).</summary>
            public List<Vector2> Cells(DecorPlace place)
            {
                var list = new List<Vector2>();
                for (int i = 0; i < W; i++)
                    for (int j = 0; j < H; j++)
                    {
                        var c = _origin + new Vector2(i + 0.5f, j + 0.5f);
                        if (Fits(place, c)) list.Add(c);
                    }
                return list;
            }

            public int Count(DecorPlace place)
            {
                int n = 0;
                for (int i = 0; i < W; i++)
                    for (int j = 0; j < H; j++)
                        if (Fits(place, _origin + new Vector2(i + 0.5f, j + 0.5f))) n++;
                return n;
            }
        }

        // ---------- рассыпатель ----------

        /// <summary>
        /// Заполнить зону по правилам; детерминированно (seed набора). Всё, что уже видно в сцене (кроме Decor_Auto и плиток),
        /// занимает место; «блокирующие» предметы не встают на дорожки поля. Возвращает число поставленных предметов.
        /// </summary>
        public static int ScatterDecor(DecorRuleSet set, DecorField field, Transform parent, IEnumerable<SpriteRenderer> existing, int seedOffset = 0)
        {
            if (!set) return 0;
            var rng = new System.Random(set.seed + seedOffset);
            var hard = new List<URect>();
            var anchorsByName = new List<(string name, Vector2 pos)>();
            foreach (var sr in existing)
            {
                if (!sr || !sr.sprite || !sr.enabled || !sr.gameObject.activeInHierarchy) continue;
                var r = Footprint(sr);
                if (r.width > 14f || r.height > 14f) continue;                      // пол, фон
                hard.Add(Shrink(r, 0.08f));
                var top = sr.transform.parent ? sr.transform.parent : sr.transform;  // префаб декора: Art — ребёнок корня
                anchorsByName.Add((top.name, top.position));
            }
            var blocking = new List<URect>();
            var soft = new List<Vector2>();
            field.PathHalfWidth = set.pathWidth * 0.5f;

            int placed = 0;
            foreach (var rule in set.rules)
            {
                var prefabs = rule.prefabs.Where(x => x).ToArray();
                if (prefabs.Length == 0) continue;
                var anchors = string.IsNullOrEmpty(rule.anchor) ? new List<Vector2>()
                    : anchorsByName.Where(a => a.name.StartsWith(rule.anchor)).Select(a => a.pos).Distinct().ToList();
                if (rule.place == DecorPlace.NearAnchor && anchors.Count == 0) continue;
                int cells = rule.place == DecorPlace.NearAnchor
                    ? Mathf.RoundToInt(anchors.Count * Mathf.PI * (rule.anchorRange.y * rule.anchorRange.y - rule.anchorRange.x * rule.anchorRange.x))
                    : field.Count(rule.place);
                int target = Mathf.RoundToInt(rule.density * cells / 100f);
                float ox = (float)rng.NextDouble() * 1000f, oy = (float)rng.NextDouble() * 1000f;
                int own = 0;
                var ownPts = new List<Vector2>();
                bool band = rule.place == DecorPlace.Shore || rule.place == DecorPlace.WaterEdge || rule.place == DecorPlace.WallBase
                            || rule.place == DecorPlace.Corner || rule.place == DecorPlace.Path;
                IEnumerable<Vector2> candidates = band ? Shuffle(field.Cells(rule.place).Select(c => rule.place == DecorPlace.Corner ? c
                                                             : c + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() * 0.4f - 0.2f) * 0.6f).ToList(), rng)
                                                       : Poisson(field.Bounds, rule.minDistance, rng);
                foreach (var p in candidates)
                {
                    if (own >= target) break;
                    if (band && ownPts.Any(o => Vector2.Distance(o, p) < rule.minDistance)) continue;
                    if (!field.Fits(rule.place, p)) continue;
                    if (rule.place == DecorPlace.NearAnchor && !anchors.Any(a => { float d = Vector2.Distance(a, p); return d >= rule.anchorRange.x && d <= rule.anchorRange.y; })) continue;
                    if (rule.clusterScale > 0f && Mathf.PerlinNoise(ox + p.x / rule.clusterScale, oy + p.y / rule.clusterScale) < rule.clusterThreshold) continue;
                    var prefab = prefabs[rng.Next(prefabs.Length)];
                    float scale = Mathf.Lerp(rule.scale.x, rule.scale.y, (float)rng.NextDouble());
                    var size = PrefabSize(prefab) * scale;
                    var foot = new URect(p.x - size.x * 0.5f, p.y, size.x, size.y);
                    // опора целиком на своём месте: края основания на том же типе клеток (не свисает в воду, не торчит на берег)
                    var kind = field.KindAt(p);
                    if (field.KindAt(new Vector2(foot.xMin + 0.1f, p.y)) != kind || field.KindAt(new Vector2(foot.xMax - 0.1f, p.y)) != kind) continue;
                    if (rule.blocks && field.PathDist(p) < field.PathHalfWidth + size.x * 0.4f) continue;
                    var core = Shrink(foot, 0.12f);
                    if (hard.Any(h => h.Overlaps(core))) continue;
                    if (blocking.Any(b => b.Overlaps(core))) continue;
                    if (rule.blocks ? soft.Any(s => core.Contains(s)) : soft.Any(s => Vector2.Distance(s, p) < 0.45f)) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                    go.transform.position = p;
                    bool flip = rule.place == DecorPlace.Corner ? field.KindAt(p + Vector2.right) == DecorField.Blocked   // паутина смотрит в свой угол
                                                                : rule.randomFlip && rng.Next(2) == 0;
                    go.transform.localScale = new Vector3(flip ? -scale : scale, scale, 1f);
                    if (rule.blocks) blocking.Add(core); else soft.Add(p);
                    ownPts.Add(p); own++; placed++;
                }
            }
            return placed;
        }

        static List<Vector2> Shuffle(List<Vector2> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
            return list;
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Точки Poisson-диска (Bridson) в прямоугольнике, перемешанные: ровно, но не ближе r друг к другу.</summary>
        static List<Vector2> Poisson(URect area, float r, System.Random rng)
        {
            float cell = r / Mathf.Sqrt(2f);
            int gw = Mathf.Max(1, Mathf.CeilToInt(area.width / cell)), gh = Mathf.Max(1, Mathf.CeilToInt(area.height / cell));
            var grid = new int[gw, gh];
            for (int i = 0; i < gw; i++) for (int j = 0; j < gh; j++) grid[i, j] = -1;
            var pts = new List<Vector2>(); var active = new List<int>();
            Vector2Int G(Vector2 p) => new Vector2Int(Mathf.Clamp((int)((p.x - area.x) / cell), 0, gw - 1), Mathf.Clamp((int)((p.y - area.y) / cell), 0, gh - 1));
            void Add(Vector2 p) { var g = G(p); grid[g.x, g.y] = pts.Count; active.Add(pts.Count); pts.Add(p); }
            Add(new Vector2(area.x + (float)rng.NextDouble() * area.width, area.y + (float)rng.NextDouble() * area.height));
            while (active.Count > 0)
            {
                int ai = rng.Next(active.Count); var c = pts[active[ai]]; bool found = false;
                for (int k = 0; k < 30 && !found; k++)
                {
                    float ang = (float)rng.NextDouble() * Mathf.PI * 2f, d = r * (1f + (float)rng.NextDouble());
                    var p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * d;
                    if (!area.Contains(p)) continue;
                    var g = G(p); bool ok = true;
                    for (int i = Mathf.Max(0, g.x - 2); i <= Mathf.Min(gw - 1, g.x + 2) && ok; i++)
                        for (int j = Mathf.Max(0, g.y - 2); j <= Mathf.Min(gh - 1, g.y + 2) && ok; j++)
                            if (grid[i, j] >= 0 && Vector2.Distance(pts[grid[i, j]], p) < r) ok = false;
                    if (ok) { Add(p); found = true; }
                }
                if (!found) active.RemoveAt(ai);
            }
            for (int i = pts.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (pts[i], pts[j]) = (pts[j], pts[i]); }
            return pts;
        }

        // ---------- наборы правил по умолчанию (создаются один раз; дальше — только Inspector) ----------

        sealed class RuleSpec
        {
            public string name, anchor; public DecorPlace place; public float density, minDist, cluster, threshold = 0.5f, aMin = 1.5f, aMax = 3.5f, sMin = 1f, sMax = 1f;
            public bool blocks; public string[] prefabs;
            public RuleSpec Clustered(float scale, float th) { cluster = scale; threshold = th; return this; }
            public RuleSpec Near(string a, float min, float max) { anchor = a; aMin = min; aMax = max; return this; }
            public RuleSpec Scaled(float min, float max) { sMin = min; sMax = max; return this; }
        }

        static RuleSpec Spec(string name, DecorPlace place, float density, float minDist, bool blocks, params string[] prefabs)
            => new RuleSpec { name = name, place = place, density = density, minDist = minDist, blocks = blocks, prefabs = prefabs };

        static readonly RuleSpec[] RefugeRuleSpecs =
        {
            // вода: камыш и кувшинки у берега, камни с кристаллами подальше
            Spec("Камыш у берега", DecorPlace.WaterEdge, 22f, 1.0f, false, "d_reeds", "d_reeds_b").Clustered(4f, 0.42f),
            Spec("Кувшинки", DecorPlace.WaterEdge, 9f, 1.5f, false, "d_lily", "d_lily_b").Clustered(5f, 0.5f),
            Spec("Камни в озере", DecorPlace.Water, 1.4f, 4f, false, "d_water_rock", "d_water_rock_b", "l3_crystals").Scaled(1f, 1.25f),
            // берег: камешки и трава по кромке
            Spec("Камни по кромке", DecorPlace.Shore, 12f, 1.6f, false, "d_shore_rocks", "d_shore_rocks_b", "d_pebbles").Clustered(3f, 0.42f),
            Spec("Трава у берега", DecorPlace.Shore, 26f, 0.8f, false, "d_grass", "d_grass_b", "d_grass_c", "d_flowers").Clustered(3f, 0.38f),
            // пол: трава кучками, камешки, светящиеся грибы и цветы
            Spec("Трава кучками", DecorPlace.Floor, 12f, 0.7f, false, "d_grass", "d_grass_b", "d_grass_c", "d_grass_glow").Clustered(3.5f, 0.55f),
            Spec("Камешки", DecorPlace.Floor, 4f, 1.8f, false, "d_pebbles"),
            Spec("Грибы и цветы", DecorPlace.Floor, 2.5f, 2.2f, false, "r2_mushrooms", "d_flowers", "d_flowers_b").Clustered(4f, 0.5f),
            // быт у якорей ручной композиции
            Spec("Припасы у палаток", DecorPlace.NearAnchor, 6f, 1.3f, true, "d_sack", "d_sack_b", "d_bucket").Near("l3_tent", 2.0f, 3.2f),
            Spec("Быт у костра", DecorPlace.NearAnchor, 3f, 1.4f, false, "d_bucket", "d_lantern_floor").Near("l3_campfire", 2.6f, 3.6f),
            Spec("Свечи у алтаря", DecorPlace.NearAnchor, 6f, 1.1f, false, "d_lantern_floor", "l3_books").Near("l3_altar", 2.0f, 3.0f),
        };

        /// <summary>Набор правил: создаётся по таблице, если ассета нет; пустые ячейки префабов заполняются по именам таблицы.</summary>
        static DecorRuleSet RuleSet(string id, int seed, float pathWidth, RuleSpec[] specs)
        {
            var path = $"{DecorRulesDir}/{id}.asset";
            var set = AssetDatabase.LoadAssetAtPath<DecorRuleSet>(path);
            if (!set)
            {
                if (!AssetDatabase.IsValidFolder(DecorRulesDir)) AssetDatabase.CreateFolder(Root + "/Data", "Decor");
                set = ScriptableObject.CreateInstance<DecorRuleSet>();
                set.seed = seed; set.pathWidth = pathWidth;
                set.rules = specs.Select(s => new DecorRule
                {
                    name = s.name, place = s.place, density = s.density, minDistance = s.minDist, blocks = s.blocks, anchor = s.anchor,
                    anchorRange = new Vector2(s.aMin, s.aMax), clusterScale = s.cluster, clusterThreshold = s.threshold,
                    scale = new Vector2(s.sMin, s.sMax), randomFlip = true, prefabs = new GameObject[0],
                }).ToArray();
                AssetDatabase.CreateAsset(set, path);
            }
            foreach (var rule in set.rules)
            {
                var spec = specs.FirstOrDefault(s => s.name == rule.name);
                if (spec == null || (rule.prefabs.Length > 0 && rule.prefabs.All(p => p))) continue;
                rule.prefabs = spec.prefabs.Select(DecorPrefab).Where(p => p).ToArray();
            }
            EditorUtility.SetDirty(set);
            return set;
        }

        // ---------- убежище ----------

        /// <summary>Поле убежища из RefugeMap: земля, озеро; край пещеры, пропасть, переходные клетки и мостики — нельзя.</summary>
        static DecorField RefugeField()
        {
            int W = RefugeMap[0].Length - 1, H = RefugeMap.Length - 1;
            char V(int i, int j) => RefugeMap[H - j][i];
            var origin = new Vector2(-W * 0.5f, -H * 0.5f);
            var field = new DecorField(W, H, origin, (i, j) =>
            {
                var c = new[] { V(i, j + 1), V(i + 1, j + 1), V(i, j), V(i + 1, j) };
                var center = origin + new Vector2(i + 0.5f, j + 0.5f);
                if (c.Contains('r') || c.Contains(' ') || RefugeBridges.Any(r => r.Contains(center))) return DecorField.Blocked;
                if (c.All(x => x == '#')) return DecorField.Land;
                return c.Count(x => x == '~') >= 2 ? DecorField.WaterCell : DecorField.Blocked;   // клетка с одним углом воды — переход
            });
            // главные маршруты: спавн ↔ портал, спавн ↔ мостики, кольцо вокруг костра к местам героев, манекенам и стенду
            Vector2 spawn = Lobby(452, 130), portal = new Vector2(0, 10.2f), l = new Vector2(-4f, 2.6f), r = new Vector2(4f, 2.6f);
            Vector2 ll = new Vector2(-4.2f, -3f), rr = new Vector2(4.2f, -3f), bottom = new Vector2(0, -5.4f);
            field.Paths.AddRange(new[]
            {
                (portal, spawn), (spawn, l), (spawn, r), (l, new Vector2(-11.5f, -0.3f)), (r, new Vector2(11.5f, -0.3f)),
                (l, ll), (r, rr), (ll, bottom), (rr, bottom),
            });
            return field;
        }

        /// <summary>Досыпать декор в открытую сцену убежища: старый Decor_Auto удаляется, новый — по decor_refuge.</summary>
        static int ScatterRefuge()
        {
            var old = GameObject.Find(AutoDecorName);
            if (old) Object.DestroyImmediate(old);
            var existing = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var auto = new GameObject(AutoDecorName).transform;
            var set = RuleSet("decor_refuge", 7, 1.4f, RefugeRuleSpecs);
            int n = ScatterDecor(set, RefugeField(), auto, existing);
            AssetDatabase.SaveAssetIfDirty(set);
            Debug.Log($"[Decor] убежище: досыпано {n} предметов");
            return n;
        }

        // ---------- подземелье ----------

        static readonly RuleSpec[] DungeonRuleSpecs =
        {
            // у северной стены (лицом к камере): огонь, знамёна, статуи, стойки, ящики — всё твёрдое, проходы к дверям свободны
            Spec("Огонь у северной стены", DecorPlace.WallBase, 14f, 4.5f, true, "dg_brazier", "dg_brazier_b", "dg_torch_stand", "dg_torch_stand_b"),
            Spec("Убранство у северной стены", DecorPlace.WallBase, 22f, 2.2f, true, "dg_banner", "dg_banner_b", "dg_statue", "dg_statue_b",
                 "dg_weapon_rack", "dg_weapon_rack_b", "dg_crates", "dg_crates_b", "dg_pots", "dg_pots_b", "dg_pillar_broken", "dg_pillar_broken_b"),
            Spec("Паутина по углам", DecorPlace.Corner, 100f, 3f, false, "dg_cobweb", "dg_cobweb_b"),
            // у боковых и южной стены: хлам (твёрдый) и мелочь (проходимая)
            Spec("Хлам у стен", DecorPlace.Shore, 7f, 2.6f, true, "dg_rubble", "dg_rubble_b", "dg_rubble_c", "dg_crates", "dg_pots_b", "dg_pillar_broken"),
            Spec("Кости и свечи у стен", DecorPlace.Shore, 7f, 2.2f, false, "dg_skull_pile", "dg_candles", "dg_candles_b", "d_bones", "d_bones_b", "dg_chains", "dg_chains_b"),
            // пол: только плоское — середина комнаты остаётся для боя
            Spec("Пол: трещины, мох", DecorPlace.Floor, 2.6f, 3f, false, "dg_cracks", "dg_cracks_c", "dg_moss", "dg_moss_b", "d_pebbles").Clustered(4f, 0.35f),
        };

        /// <summary>Поле комнаты: пол dims, по краю — стена (кольцо Blocked). Дорожки — от центра к проёмам дверей и к точкам комнаты.</summary>
        static DecorField RoomField(Vector2 dims, IEnumerable<Vector2> keepClear, int faceRows)
        {
            int W = Mathf.RoundToInt(dims.x) + 2, H = Mathf.RoundToInt(dims.y) + 2;
            // кольцо стены + ряды кладки северной стены (вид 3/4) — нельзя
            var field = new DecorField(W, H, new Vector2(-W * 0.5f, -H * 0.5f), (i, j) => i == 0 || j == 0 || i == W - 1 || j >= H - 1 - faceRows ? DecorField.Blocked : DecorField.Land);
            float hx = dims.x * 0.5f, hy = dims.y * 0.5f;
            foreach (var door in new[] { new Vector2(0, hy), new Vector2(0, -hy), new Vector2(hx, 0), new Vector2(-hx, 0) })
            {
                field.Paths.Add((Vector2.zero, door));
                var side = new Vector2(Mathf.Abs(door.y) > 0 ? DoorGap * 0.5f : 0f, Mathf.Abs(door.x) > 0 ? DoorGap * 0.5f : 0f);   // проём шириной DoorGap
                field.Paths.Add((door - side, door + side));
            }
            foreach (var p in keepClear) field.Paths.Add((p, p));
            return field;
        }

        /// <summary>Досыпать декор в комнату-префаб (до сохранения): Decor_Auto — ребёнок комнаты, сид — от имени комнаты.</summary>
        static void ScatterRoom(GameObject room, Vector2 dims)
        {
            var set = RuleSet("decor_dungeon", 11, 1.8f, DungeonRuleSpecs);
            var old = room.transform.Find(AutoDecorName);
            if (old) Object.DestroyImmediate(old.gameObject);
            var auto = Go(AutoDecorName, room.transform).transform;
            bool Skip(Transform t)
            {
                for (; t && t != room.transform; t = t.parent)
                    if (t.name == "Walls" || t.name == "Modifiers" || t.name == "Floor" || t.name.StartsWith("Door_")) return true;
                return false;
            }
            var existing = room.GetComponentsInChildren<SpriteRenderer>().Where(sr => !Skip(sr.transform)).ToArray();
            var keep = room.GetComponentsInChildren<Transform>().Where(t => t.name == "Spawn" || t.name.EndsWith("Point") || t.name == "HeroEntry")
                           .Select(t => (Vector2)t.position).ToList();
            int seed = room.name.Aggregate(17, (h, ch) => h * 31 + ch);
            int face = room.transform.Find("Walls/Face_A") ? Mathf.RoundToInt(WallFace) : 0;
            int n = ScatterDecor(set, RoomField(dims, keep, face), auto, existing, seed);
            AssetDatabase.SaveAssetIfDirty(set);
            Debug.Log($"[Decor] {room.name}: {n} предметов");
        }

        [MenuItem("FotF/Декор/Пересыпать убежище (правила Data/Decor/decor_refuge)")]
        public static void RescatterRefuge()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(UiBuilder.SceneDir + "/Refuge.unity", OpenSceneMode.Single);
            ScatterRefuge();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("FotF/Декор/Сбросить композицию лобби (заново по концепту)")]
        public static void ResetLobbyComposition()
        {
            if (!EditorUtility.DisplayDialog("Композиция лобби", "Удалить ручную композицию лобби и собрать её заново по концепту? Ручные правки пропадут.", "Сбросить", "Отмена")) return;
            AssetDatabase.DeleteAsset(LobbyCompositionPath);
            BuildAll();
        }
    }
}
