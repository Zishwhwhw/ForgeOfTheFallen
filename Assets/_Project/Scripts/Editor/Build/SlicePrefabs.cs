using System.Linq;
using System.Collections.Generic;
using FotF.Data;
using FotF.View.Allies;
using FotF.View.Animation;
using FotF.View.Audio;
using FotF.View.Boss;
using FotF.View.Combat;
using FotF.View.Enemies;
using FotF.View.Heroes;
using FotF.View.Pickups;
using FotF.View.Run;
using FotF.View.World;
using FotF.View.World.Hazards;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FotF.EditorTools.Build
{
    public static partial class SliceBuilder
    {
        /// <summary>Вид врага в серой коробке: оттенок скелетного спрайта, масштаб, стреляет ли, есть ли луч лечения.</summary>
        struct EnemyLook
        {
            public Color tint; public float scale; public bool ranged, beam;
            public EnemyLook(Color t, float s, bool r = false, bool b = false) { tint = t; scale = s; ranged = r; beam = b; }
        }

        static readonly Dictionary<string, EnemyLook> Looks = new Dictionary<string, EnemyLook>
        {
            ["skeleton_swordsman"] = new EnemyLook(Color.white, 1f),
            ["skeleton_archer"] = new EnemyLook(new Color(0.75f, 0.95f, 0.6f), 1f, true),
            ["skeleton_shieldbearer"] = new EnemyLook(new Color(0.6f, 0.75f, 1f), 1.15f),
            ["rat"] = new EnemyLook(new Color(0.75f, 0.5f, 0.35f), 0.6f),
            ["bat"] = new EnemyLook(new Color(0.7f, 0.45f, 0.9f), 0.6f),
            ["slime"] = new EnemyLook(new Color(0.4f, 0.95f, 0.45f), 0.85f),
            ["cultist"] = new EnemyLook(new Color(0.95f, 0.35f, 0.35f), 1f, true, true),
            ["mimic"] = new EnemyLook(new Color(0.95f, 0.75f, 0.3f), 1f),
            ["gargoyle"] = new EnemyLook(new Color(0.6f, 0.6f, 0.7f), 1.1f, true),
            ["chimera_rat_bat"] = new EnemyLook(new Color(0.8f, 0.45f, 0.7f), 0.8f),
            ["chimera_shield_gargoyle"] = new EnemyLook(new Color(0.5f, 0.65f, 0.8f), 1.2f, true),
            ["chimera_archer_cultist"] = new EnemyLook(new Color(0.9f, 0.55f, 0.4f), 1f, true, true),
            ["captain_of_the_guard"] = new EnemyLook(new Color(1f, 0.9f, 0.4f), 1.3f),
        };

        static readonly List<EnemyController> BuiltEnemies = new List<EnemyController>();
        public static EnemyController[] AllEnemyPrefabs => BuiltEnemies.ToArray();

        static void BuildPrefabs()
        {
            BuildEnemyArrow();
            BuildFx();
            BuildDecorPrefabs();
            BuildPickups();
            BuildHazardsAndCover();
            BuildPortalAndCorridor();
            BuildHelper();
            BuildEnemies();
            BuildBoss();
            BuildHeroes();
            BuildAudio();
            BuildHud();
        }

        // ---------- снаряды ----------
        static void BuildEnemyArrow()
        {
            const string nail = PrefabRoot + "/Projectiles/proj_nail.prefab", arrow = PrefabRoot + "/Projectiles/proj_enemy_arrow.prefab";
            EditPrefab(nail, go => { UiKit.SetMask(go.GetComponent<ProjectileView>(), "wallMask", WallMask); UiKit.Set(go.GetComponent<ProjectileView>(), "art", go.GetComponent<SpriteRenderer>()); });
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(arrow)) AssetDatabase.CopyAsset(nail, arrow);
            EditPrefab(arrow, go =>
            {
                go.GetComponent<SpriteRenderer>().color = new Color(1f, 0.35f, 0.35f);
                UiKit.SetMask(go.GetComponent<ProjectileView>(), "wallMask", SightMask);
            });
        }

        // ---------- FX ----------
        static void BuildFx()
        {
            var explosion = Go("fx_explosion", null);
            var circle = Sprite("Circle", explosion.transform, CircleSprite, Vector2.zero, new Color(0.97f, 0.46f, 0.13f, 0.7f), 1f, 40);
            UiKit.Set(explosion.AddComponent<ExplosionFxView>(), "circle", circle);
            Save(explosion, "FX/fx_explosion");

            // носитель покадровых эффектов (FxAnimation из PixelLab /vfx): искры, вспышки, облачка, взрыв
            var fxSprite = Go("fx_sprite", null);
            var fxSr = fxSprite.AddComponent<SpriteRenderer>(); fxSr.sortingOrder = 30;
            UiKit.Set(fxSprite.AddComponent<SpriteFxView>(), "sprite", fxSr);
            Save(fxSprite, "FX/fx_sprite");

            var chain = Go("fx_chain", null);
            var line = chain.AddComponent<LineRenderer>();
            line.widthMultiplier = 0.08f; line.positionCount = 2; line.useWorldSpace = true;
            line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            line.startColor = line.endColor = new Color(0.17f, 0.91f, 0.96f);
            line.sortingOrder = 45;
            chain.AddComponent<ChainFxView>();
            Save(chain, "FX/fx_chain");

            var wave = Go("fx_shockwave", null);
            var ring = Sprite("Ring", wave.transform, RingSprite, Vector2.zero, new Color(0.97f, 0.46f, 0.13f, 0.9f), 1f, 40);
            UiKit.Set(wave.AddComponent<ShockwaveView>(), "ring", ring);
            Save(wave, "FX/fx_shockwave");

            var sphere = Go("fx_storm_sphere", null);
            Sprite("Body", sphere.transform, CircleSprite, Vector2.zero, new Color(0.17f, 0.91f, 0.96f, 0.6f), 1.2f, 40);
            var light = Go("Light", sphere.transform).AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point; light.pointLightOuterRadius = 3f; light.intensity = 1f; light.color = new Color(0.17f, 0.91f, 0.96f);
            sphere.AddComponent<StormSphereView>();
            Save(sphere, "FX/fx_storm_sphere");

        }

        // ---------- пикапы, бомба ----------
        static void BuildPickups()
        {
            var gold = Go("pickup_gold", null);
            Art(Sprite("Body", gold.transform, CircleSprite, Vector2.zero, new Color(1f, 0.85f, 0.2f), 0.3f, 20), ArtSprite("Pickups/pickup_gold"), 0.5f);
            gold.AddComponent<GoldPickupView>();
            Save(gold, "Pickups/pickup_gold");

            var mana = Go("pickup_mana_orb", null);
            Art(Sprite("Body", mana.transform, CircleSprite, Vector2.zero, new Color(0.17f, 0.6f, 0.96f), 0.25f, 20), ArtSprite("Pickups/pickup_mana"), 0.5f);
            mana.AddComponent<ManaOrbView>();
            Save(mana, "Pickups/pickup_mana_orb");

            var item = Go("pickup_item", null);
            var icon = Sprite("Icon", item.transform, BoxSprite, new Vector2(0, 0.2f), new Color(0.9f, 0.3f, 0.4f), 0.45f, 20);
            if (ArtSprite("Pickups/pickup_potion")) { icon.color = Color.white; icon.transform.localScale = Vector3.one * 0.6f; }   // иконки предметов — арт
            UiKit.Set(item.AddComponent<ItemPickupView>(), "icon", icon);
            Save(item, "Pickups/pickup_item");

            var bomb = Go("bomb", null);
            var bombArt = ArtSprite("Pickups/pickup_bomb");
            Art(Sprite("Body", bomb.transform, CircleSprite, Vector2.zero, new Color(0.15f, 0.15f, 0.2f), 0.45f, 20), bombArt, 0.6f);
            if (!bombArt) Sprite("Fuse", bomb.transform, CircleSprite, new Vector2(0.12f, 0.22f), new Color(0.97f, 0.46f, 0.13f), 0.12f, 21);
            UiKit.Set(bomb.AddComponent<BombView>(), "bomb", Load<ConsumableDefinition>(Root + "/Data/Items/item_bomb.asset"));
            Save(bomb, "Combat/bomb");
        }

        // ---------- лава, шипы, укрытия ----------
        static void BuildHazardsAndCover()
        {
            foreach (var (name, kind, color) in new[] { ("hazard_lava", HazardZoneView.Kind.Lava, new Color(0.97f, 0.46f, 0.13f)), ("hazard_spikes", HazardZoneView.Kind.Spikes, new Color(0.75f, 0.75f, 0.8f)) })
            {
                var go = Go(name, null);
                Trigger(go, new Vector2(2, 2));
                var visual = Tiled(Rect("Visual", go.transform, Vector2.zero, new Vector2(2, 2), color, -40), ArtSprite("Env/" + name), Color.white);
                var view = go.AddComponent<HazardZoneView>();
                UiKit.SetValue(view, "kind", (int)kind);
                UiKit.Set(view, "visual", visual);
                Save(go, "World/" + name);
            }

            foreach (var (name, size, color) in new[] { ("prop_cover", new Vector2(1.5f, 1f), new Color(0.55f, 0.45f, 0.35f)), ("prop_barrel", new Vector2(0.8f, 0.8f), new Color(0.6f, 0.35f, 0.2f)) })
            {
                var go = Go(name, null, default, Cover);
                var body = Art(Rect("Body", go.transform, Vector2.zero, size, color, 0, Cover), ArtSprite("Props/" + name));
                var box = go.AddComponent<BoxCollider2D>(); box.size = size;
                var debris = Rect("Debris", go.transform, Vector2.zero, size * 0.8f, color * 0.6f, -30, Cover);
                debris.gameObject.SetActive(false);
                var view = go.AddComponent<DestructibleView>();
                UiKit.Set(view, "body", body);
                UiKit.Set(view, "blocker", box);
                UiKit.Set(view, "debris", debris.gameObject);
                UiKit.Set(view, "flashMaterial", FlashMaterial);
                YSort(go);
                Save(go, "World/" + name);
            }
        }

        // ---------- портал, коридор ----------
        static void BuildPortalAndCorridor()
        {
            var portal = Go("portal", null);
            Art(Sprite("Ring", portal.transform, RingSprite, Vector2.zero, new Color(0.17f, 0.91f, 0.96f), 1.6f, 10), ArtSprite("Props/prop_portal"));
            Sprite("Core", portal.transform, CircleSprite, Vector2.zero, new Color(0.17f, 0.91f, 0.96f, 0.35f), 1.3f, 9);
            var pl = Go("Light", portal.transform).AddComponent<Light2D>();
            pl.lightType = Light2D.LightType.Point; pl.pointLightOuterRadius = 3f; pl.color = new Color(0.17f, 0.91f, 0.96f);
            portal.AddComponent<CircleCollider2D>().isTrigger = true;
            portal.AddComponent<PortalView>();
            Save(portal, "World/portal");

            const float width = 3f;
            var corridor = Go("corridor", null);
            var floor = Tiled(Rect("Floor", corridor.transform, Vector2.zero, new Vector2(4, width), FloorAltColor, -100), FloorTile, new Color(0.8f, 0.8f, 0.85f));
            floor.drawMode = SpriteDrawMode.Tiled;
            var left = Go("WallLeft", corridor.transform, new Vector2(0, width * 0.5f + 0.25f), Walls).AddComponent<BoxCollider2D>();
            var right = Go("WallRight", corridor.transform, new Vector2(0, -width * 0.5f - 0.25f), Walls).AddComponent<BoxCollider2D>();
            var secret = Go("SecretWall", corridor.transform, default, Walls);
            var sc = secret.AddComponent<BoxCollider2D>(); sc.size = new Vector2(0.8f, width);
            var sw = Rect("Crack", secret.transform, Vector2.zero, new Vector2(0.8f, width), new Color(0.45f, 0.5f, 0.6f), -45, Walls);
            var opened = Rect("Opened", secret.transform, Vector2.zero, new Vector2(0.8f, width), new Color(0.2f, 0.2f, 0.25f, 0.6f), -45, Walls);
            opened.gameObject.SetActive(false);
            var swv = secret.AddComponent<SecretWallView>();
            UiKit.Set(swv, "wallCollider", sc); UiKit.Set(swv, "wallSprite", sw); UiKit.Set(swv, "openedVisual", opened.gameObject);
            secret.SetActive(false);
            var cv = corridor.AddComponent<CorridorView>();
            UiKit.Set(cv, "floor", floor); UiKit.Set(cv, "wallLeft", left); UiKit.Set(cv, "wallRight", right); UiKit.Set(cv, "secretWall", swv);
            UiKit.SetValue(cv, "width", width);
            Save(corridor, "World/corridor");
        }

        // ---------- спутник ----------
        static void BuildHelper()
        {
            var go = Go("helper", null);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0;
            var body = Sprite("Body", go.transform, CircleSprite, new Vector2(0, 0.3f), new Color(0.4f, 0.9f, 1f), 0.5f, 5);
            var view = go.AddComponent<HelperView>();
            UiKit.Set(view, "projectilePrefab", LoadPrefab<ProjectileView>("Projectiles/proj_nail"));
            UiKit.Set(view, "body", body);
            YSort(go);
            Save(go, "World/helper");
        }

        // ---------- враги ----------
        static void BuildEnemies()
        {
            BuiltEnemies.Clear();
            const string skeleton = PrefabRoot + "/Enemies/enemy_skeleton_swordsman.prefab";
            foreach (var kv in Looks)
            {
                var id = kv.Key; var look = kv.Value;
                var path = PrefabRoot + "/Enemies/enemy_" + id + ".prefab";
                if (path != skeleton && !AssetDatabase.LoadAssetAtPath<GameObject>(path)) AssetDatabase.CopyAsset(skeleton, path);
                var def = Load<EnemyDefinition>(Root + "/Data/Enemies/enemy_" + id + ".asset");
                EditPrefab(path, go => SetupEnemy(go, def, look));
                BuiltEnemies.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<EnemyController>());
            }
        }

        static void SetupEnemy(GameObject go, EnemyDefinition def, EnemyLook look)
        {
            go.layer = Enemy;
            var body = go.transform.Find("Body");
            var sr = body.GetComponent<SpriteRenderer>();
            var art = ArtSet("Enemies", def ? def.id.Replace("enemy.", "") : go.name.Replace("enemy_", ""));
            if (art)
            {   // сгенерированный арт (FotF → Арт → Подключить): свой спрайт в натуральную величину, без оттенка
                body.localScale = Vector3.one;
                sr.color = Color.white;
                UiKit.Set(body.GetComponent<DirectionalSpriteAnimator>(), "animationSet", art);
                if (art.clips.Length > 0 && art.clips[0].side.Length > 0) sr.sprite = art.clips[0].side[0];
            }
            else
            {   // серая коробка: спрайт скелета с оттенком
                body.localScale = Vector3.one * look.scale;
                sr.color = look.tint;
            }
            if (go.TryGetComponent<CircleCollider2D>(out var col)) col.radius = 0.3f * look.scale;
            var rb = go.GetComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            var old = go.transform.Find("Telegraph");
            if (old) Object.DestroyImmediate(old.gameObject);
            var telegraph = BuildTelegraph(go.transform, new Vector2(0, 0.3f * look.scale));

            var oldBeam = go.transform.Find("Beam");
            if (oldBeam) Object.DestroyImmediate(oldBeam.gameObject);
            LineRenderer beam = null;
            if (look.beam)
            {
                beam = Go("Beam", go.transform, default, Enemy).AddComponent<LineRenderer>();
                beam.widthMultiplier = 0.12f; beam.useWorldSpace = true; beam.positionCount = 2; beam.enabled = false;
                beam.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                beam.startColor = beam.endColor = new Color(0.4f, 1f, 0.5f, 0.8f);
                beam.sortingOrder = 30;
            }

            var death = go.GetComponent<EnemyDeathView>() ? go.GetComponent<EnemyDeathView>() : go.AddComponent<EnemyDeathView>();
            UiKit.Set(death, "visual", body);
            UiKit.Set(death, "sprite", sr);
            UiKit.Set(death, "flashMaterial", FlashMaterial);
            UiKit.SetArray(death, "hideOnDeath", telegraph.gameObject);

            var ec = go.GetComponent<EnemyController>();
            UiKit.Set(ec, "definition", def);
            UiKit.Set(ec, "body", body.GetComponent<DirectionalSpriteAnimator>());
            UiKit.Set(ec, "flash", body.GetComponent<SpriteFlash>());
            UiKit.Set(ec, "telegraph", telegraph);
            UiKit.Set(ec, "projectilePrefab", look.ranged ? LoadPrefab<ProjectileView>("Projectiles/proj_enemy_arrow") : null);
            UiKit.Set(ec, "beam", beam);
            UiKit.Set(ec, "bodyCollider", col);
            UiKit.Set(ec, "death", death);
            UiKit.Set(ec, "damageNumberPrefab", LoadPrefab<DamageNumberView>("UI/fx_damage_number"));
            UiKit.SetMask(ec, "sightBlockers", SightMask);
            UiKit.SetValue(ec, "contactRadius", 0.6f * look.scale);
            YSort(go);
        }

        /// <summary>Телеграф (#ff0044): круг, кольцо, веер (смотрит вправо), линия (от врага). Масштаб задаёт TelegraphView.</summary>
        static TelegraphView BuildTelegraph(Transform parent, Vector2 pos)
        {
            var t = Go("Telegraph", parent, pos, parent.gameObject.layer);
            var arc = Load<Sprite>(Root + "/Art/Sprites/VFX/vfx_telegraph_arc.png");
            var circle = Sprite("Circle", t.transform, CircleSprite, Vector2.zero, TelegraphColor, 1f, -1, t.layer);
            var ring = Sprite("Ring", t.transform, RingSprite, Vector2.zero, TelegraphColor, 1f, -1, t.layer);
            var fan = Sprite("Fan", t.transform, arc, Vector2.zero, TelegraphColor, 1f, -1, t.layer);
            var line = Sprite("Line", t.transform, LineSprite, Vector2.zero, TelegraphColor, 1f, -1, t.layer);
            foreach (var r in new[] { circle, ring, fan, line }) r.enabled = false;
            var view = t.AddComponent<TelegraphView>();
            UiKit.Set(view, "circle", circle); UiKit.Set(view, "ring", ring); UiKit.Set(view, "fan", fan); UiKit.Set(view, "line", line);
            return view;
        }

        /// <summary>Набор анимаций сгенерированного арта: Art/Sprites/&lt;kind&gt;/&lt;FolderId&gt;/anim_&lt;id&gt;.asset (Tools/art/pack_chars.py + ArtWiring).</summary>
        static SpriteAnimationSet ArtSet(string kind, string id)
        {
            var folder = string.Concat(id.Split('_').Select(p => p.Length > 0 ? char.ToUpperInvariant(p[0]) + p.Substring(1) : p));
            return AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>($"{Root}/Art/Sprites/{kind}/{folder}/anim_{id}.asset");
        }

        // ---------- босс ----------
        static void BuildBoss()
        {
            var skeletonAnim = Load<SpriteAnimationSet>(Root + "/Art/Sprites/Enemies/Skeleton/anim_skeleton.asset");
            var minionArt = ArtSet("Bosses", "shield_minion");
            var golemArt = ArtSet("Bosses", "golem");

            var minion = minionArt
                ? BossBody("boss_shield_minion", minionArt, Color.white, 1f, 0.35f, out var mBody, out var mCol)
                : BossBody("boss_shield_minion", skeletonAnim, new Color(0.7f, 0.75f, 0.9f), 1.1f, 0.35f, out mBody, out mCol);
            var mt = BuildTelegraph(minion.transform, new Vector2(0, 0.35f));
            var mc = minion.AddComponent<ShieldMinionController>();
            UiKit.Set(mc, "body", mBody.GetComponent<DirectionalSpriteAnimator>());
            UiKit.Set(mc, "flash", mBody.GetComponent<SpriteFlash>());
            UiKit.Set(mc, "telegraph", mt);
            UiKit.Set(mc, "bodyCollider", mCol);
            var minionPrefab = Save(minion, "Boss/boss_shield_minion");

            var golem = golemArt
                ? BossBody("boss_golem", golemArt, Color.white, 1f, 1f, out var gBody, out var gCol)
                : BossBody("boss_golem", skeletonAnim, new Color(0.65f, 0.6f, 0.55f), 2.6f, 1f, out gBody, out gCol);
            golem.GetComponent<Rigidbody2D>().mass = 20f;
            var gt = BuildTelegraph(golem.transform, new Vector2(0, 0.8f));
            var gc = golem.AddComponent<BossGolemController>();
            UiKit.Set(gc, "definition", Load<BossDefinition>(Root + "/Data/Bosses/boss_armor_golem.asset"));
            UiKit.Set(gc, "body", gBody.GetComponent<DirectionalSpriteAnimator>());
            UiKit.Set(gc, "flash", gBody.GetComponent<SpriteFlash>());
            UiKit.Set(gc, "telegraph", gt);
            UiKit.Set(gc, "projectilePrefab", LoadPrefab<ProjectileView>("Projectiles/proj_enemy_arrow"));
            UiKit.Set(gc, "shockwavePrefab", LoadPrefab<ShockwaveView>("FX/fx_shockwave"));
            UiKit.Set(gc, "minionPrefab", minionPrefab.GetComponent<ShieldMinionController>());
            UiKit.Set(gc, "bodyCollider", gCol);
            UiKit.Set(gc, "damageNumberPrefab", LoadPrefab<DamageNumberView>("UI/fx_damage_number"));
            Save(golem, "Boss/boss_golem");
        }

        static GameObject BossBody(string name, SpriteAnimationSet anim, Color tint, float scale, float radius, out GameObject body, out CircleCollider2D col)
        {
            var go = Go(name, null, default, Enemy);
            var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 0; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            col = go.AddComponent<CircleCollider2D>(); col.radius = radius;
            body = Go("Body", go.transform, default, Enemy);
            body.transform.localScale = Vector3.one * scale;
            var sr = body.AddComponent<SpriteRenderer>(); sr.color = tint;
            var animator = body.AddComponent<DirectionalSpriteAnimator>();
            UiKit.Set(animator, "animationSet", anim);
            var flash = body.AddComponent<SpriteFlash>();
            UiKit.Set(flash, "target", sr); UiKit.Set(flash, "flashMaterial", FlashMaterial);
            YSort(go);
            return go;
        }

        // ---------- герои ----------
        static void BuildHeroes()
        {
            const string knight = PrefabRoot + "/Heroes/hero_knight.prefab", mage = PrefabRoot + "/Heroes/hero_mage.prefab";
            EditPrefab(knight, SetupHeroCommon);
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(mage)) AssetDatabase.CopyAsset(knight, mage);
            EditPrefab(mage, go =>
            {
                SetupHeroCommon(go);
                var hc = go.GetComponent<HeroController>();
                UiKit.Set(hc, "hero", Load<HeroDefinition>(Root + "/Data/Heroes/hero_mage.asset"));
                UiKit.Set(hc, "secondWeapon", null);
                var body = go.transform.Find("Body");
                var mageArt = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(Root + "/Art/Sprites/Heroes/Mage/anim_mage.asset");
                if (mageArt)
                {
                    UiKit.Set(body.GetComponent<DirectionalSpriteAnimator>(), "animationSet", mageArt);
                    body.GetComponent<SpriteRenderer>().color = Color.white;
                }
                else body.GetComponent<SpriteRenderer>().color = new Color(0.6f, 0.7f, 1f);   // заглушка: спрайта Мага нет
            });
        }

        static void SetupHeroCommon(GameObject go)
        {
            var hc = go.GetComponent<HeroController>();
            UiKit.Set(hc, "bombPrefab", LoadPrefab<BombView>("Combat/bomb"));
            var weapon = go.GetComponentInChildren<WeaponView>(true);
            UiKit.SetMask(weapon, "hittableMask", HittableMask);
            // перчатки на рукояти (Art Bible §5.1): у каждого героя свои, 4×4 px
            var who = go.name.Contains("mage") ? "Mage" : "Knight";
            var glove = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/Sprites/Heroes/{who}/hero_{who.ToLower()}_glove.png");
            foreach (var (name, field) in new[] { ("HandMain", "mainHand"), ("HandSecond", "secondHand") })
            {
                var t = weapon.transform.Find(name);
                if (!t) t = Go(name, weapon.transform, default, go.layer).transform;
                var sr = t.GetComponent<SpriteRenderer>() ? t.GetComponent<SpriteRenderer>() : t.gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = glove; sr.enabled = false;
                UiKit.Set(weapon, field, sr);
            }
            var old = go.transform.Find("HeroLight");
            if (old) Object.DestroyImmediate(old.gameObject);
            var light = Go("HeroLight", go.transform, new Vector2(0, 0.5f), go.layer).AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point; light.pointLightOuterRadius = 6f; light.pointLightInnerRadius = 1f;
            light.intensity = 0.9f; light.color = new Color(1f, 0.85f, 0.65f);
            var hl = go.GetComponent<HeroLightView>() ? go.GetComponent<HeroLightView>() : go.AddComponent<HeroLightView>();
            UiKit.Set(hl, "heroLight", light);
        }

        // ---------- звук ----------
        static void BuildAudio()
        {
            const string bankPath = Root + "/Data/Audio/sound_bank.asset";
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(bankPath);
            if (!bank)
            {
                System.IO.Directory.CreateDirectory(Root + "/Data/Audio");
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, bankPath);
            }
            var go = Go("audio_director", null);
            var layers = new Object[4];
            for (int i = 0; i < 4; i++) { var s = Go("Music" + i, go.transform).AddComponent<AudioSource>(); s.loop = true; s.playOnAwake = false; layers[i] = s; }
            var sfx = Go("Sfx", go.transform).AddComponent<AudioSource>(); sfx.playOnAwake = false;
            var ad = go.AddComponent<AudioDirector>();
            UiKit.Set(ad, "bank", bank);
            UiKit.SetArray(ad, "layers", layers);
            UiKit.Set(ad, "sfxSource", sfx);
            Save(go, "Audio/audio_director");
        }

        // ---------- общее ----------
        /// <summary>Открыть префаб, изменить, сохранить (вложенные префабы не ломаются).</summary>
        public static void EditPrefab(string path, System.Action<GameObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { edit(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
