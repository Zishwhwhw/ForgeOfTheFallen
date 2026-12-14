using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using FotF.View.Animation;
using FotF.View.Boss;
using FotF.View.Combat;
using FotF.View.Heroes;
using FotF.View.Enemies;
using FotF.View.Run;
using FotF.View.UI;
using FotF.View.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FotF.Tests.PlayMode
{
    /// <summary>
    /// Дымовой забег без ввода: убежище → забег (все этажи, каждая комната) → Голем → итоги → убежище.
    /// Врагов «убивает» тест (Die через отражение), пассивки выбирает первой кнопкой. Ошибки в Console валят тест (LogAssert).
    /// Кадры — Logs/play/NN_*.png. Профиль игрока сохраняется до теста и возвращается после.
    /// Запуск: Unity -batchmode -runTests -testPlatform PlayMode (без -nographics, иначе кадров не будет).
    /// </summary>
    public class SmokeRunTests
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        string _profile, _backup;
        int _shot;

        [SetUp]
        public void SetUp()
        {
            _profile = Path.Combine(Application.persistentDataPath, "profile.json");
            _backup = _profile + ".smoke_backup";
            if (File.Exists(_profile)) File.Copy(_profile, _backup, true);
            Directory.CreateDirectory("Logs/play");
            foreach (var f in Directory.GetFiles("Logs/play", "*.png")) File.Delete(f);
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_backup)) { File.Copy(_backup, _profile, true); File.Delete(_backup); }
            else if (File.Exists(_profile)) File.Delete(_profile);
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Hub_Run_Boss_Hub()
        {
            // ── убежище ──
            SceneManager.LoadScene(GameSession.HubScene);
            yield return Wait(1.5f);
            Assert.IsNotNull(Object.FindAnyObjectByType<HubDirector>(), "в убежище нет HubDirector");
            Shot("hub");
            ShotWide("hub_wide", Vector3.zero, 9.5f);
            yield return CheckAnimates("герой в убежище");

            // выбор героя (GDD §4.3): панель открыта, примерка — герой встал с оружием и бьёт манекен; листание; «Выбрать»
            var hub = Object.FindAnyObjectByType<HubDirector>();
            var selectView = Object.FindAnyObjectByType<HeroSelectView>();
            Assert.IsTrue(selectView && selectView.IsOpen, "«Играть» должно открывать выбор героя");
            var demo = Object.FindAnyObjectByType<HeroController>();
            Assert.IsNotNull(demo, "нет героя на примерке");
            Assert.IsFalse(demo.State.ActiveWeapon.IsEmpty, "на примерке герой без оружия");
            yield return Wait(1.6f);
            yield return ShotScreen("select_knight");
            Invoke(hub, "Browse", 1);
            yield return Wait(1.6f);
            yield return ShotScreen("select_mage");
            Invoke(hub, "Browse", 0);
            yield return Wait(0.5f);
            Invoke(hub, "ChooseBrowsed");
            yield return Wait(0.5f);
            Assert.IsFalse(selectView.IsOpen, "после выбора панель не закрылась");
            var hubHero = Object.FindObjectsByType<HeroController>(FindObjectsSortMode.None).Single();
            Assert.IsFalse(hubHero.InputLocked, "выбранным героем нельзя управлять");
            Assert.IsFalse(hubHero.State.ActiveWeapon.IsEmpty, "выбранный герой без оружия");
            Shot("hub_chosen");
            yield return GripSheet(hubHero);

            // ── забег ──
            GameSession.SelectedHeroId = "hero.knight";
            SceneManager.LoadScene(GameSession.RunScene);
            yield return Wait(1.5f);
            var dir = Object.FindAnyObjectByType<RunDirector>();
            Assert.IsNotNull(dir, "в забеге нет RunDirector");
            Assert.IsNotNull(dir.Hero, "герой не создан");
            Shot("run_start");
            yield return CheckAnimates("герой в забеге");

            var builder = (RunBuilder)typeof(RunDirector).GetField("builder", Any).GetValue(dir);
            bool enemyShot = false;
            for (int floor = 0; floor < 8 && dir.Run.State.Stage != FotF.State.RunStage.Boss; floor++)
            {
                foreach (var room in builder.Rooms.Values.ToArray())
                {
                    if (!room) continue;
                    dir.Hero.transform.position = room.transform.position;
                    yield return Wait(0.8f);
                    if (EnemyController.Active.Count > 0 && !enemyShot)
                    {
                        enemyShot = true;
                        Shot("enemies");
                        yield return CheckEnemiesAnimate();
                    }
                    for (int guard = 0; guard < 12 && (room.Fighting || EnemyController.Active.Count > 0); guard++)
                    {
                        foreach (var e in EnemyController.Active.ToArray()) if (e) Invoke(e, "Die");
                        yield return Wait(0.6f);
                    }
                    Assert.IsFalse(room.Fighting, $"комната {room.name} не зачистилась");
                }
                Shot($"floor{floor + 1}_cleared");
                Invoke(dir, "OnFloorPortal");
                yield return PickPassive();
                yield return Wait(1f);
            }
            Assert.AreEqual(FotF.State.RunStage.Boss, dir.Run.State.Stage, "до босса не дошли");

            // ── босс ──
            var arena = builder.Arena;
            Assert.IsNotNull(arena, "арена босса не собрана");
            dir.Hero.transform.position = arena.transform.position;
            yield return Wait(2f);
            Shot("boss");
            Invoke(arena.Boss, "Die");
            yield return Wait(1f);
            yield return PickPassive();
            yield return Wait(1f);
            Shot("boss_defeated");
            Invoke(dir, "Finish", true);
            yield return Wait(1f);
            var summary = Object.FindAnyObjectByType<RunSummaryView>();
            if (summary) Shot("summary");

            SceneManager.LoadScene(GameSession.HubScene);
            yield return Wait(1.5f);
            Assert.IsNotNull(Object.FindAnyObjectByType<HubDirector>(), "не вернулись в убежище");
            Shot("hub_after");
            Debug.Log($"[Smoke] пройдено: кадров {_shot}, Logs/play");
        }

        static void Invoke(object target, string method, params object[] args)
        {
            var m = target.GetType().GetMethods(Any).FirstOrDefault(x => x.Name == method && x.GetParameters().Length == args.Length);
            Assert.IsNotNull(m, $"{target.GetType().Name}.{method} не найден");
            m.Invoke(target, args);
        }

        /// <summary>Ожидание; герой забега всё это время на полном здоровье — тест проверяет проход, а не выживание (иначе случайная смерть).</summary>
        static IEnumerator Wait(float s)
        {
            float end = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < end)
            {
                var d = Object.FindAnyObjectByType<RunDirector>();
                if (d && d.Hero != null) { var st = d.Hero.State; st.Hp = st.MaxHp; st.Armor = st.MaxArmor; }
                yield return null;
            }
        }

        static IEnumerator PickPassive()
        {
            for (int i = 0; i < 20; i++)
            {
                var view = Object.FindAnyObjectByType<PassiveChoiceView>();
                if (view && view.Visible)
                {
                    var b = view.GetComponentsInChildren<Button>(false).FirstOrDefault(x => x.interactable);
                    Assert.IsNotNull(b, "в выборе пассивки нет кнопок");
                    b.onClick.Invoke();
                    yield break;
                }
                yield return null;
            }
        }

        IEnumerator CheckAnimates(string what)
        {
            var hero = Object.FindAnyObjectByType<FotF.View.Heroes.HeroController>();
            if (!hero) yield break;
            var sr = hero.GetComponentInChildren<DirectionalSpriteAnimator>().GetComponent<SpriteRenderer>();
            var seen = new System.Collections.Generic.HashSet<Sprite>();
            for (float t = 0; t < 1.2f; t += 0.1f) { seen.Add(sr.sprite); yield return Wait(0.1f); }
            Assert.Greater(seen.Count, 1, $"{what}: анимация не идёт (один кадр {sr.sprite?.name})");
            Assert.IsFalse(seen.Any(s => s && s.name.StartsWith("gb_")), $"{what}: серая заглушка вместо арта");
        }

        IEnumerator CheckEnemiesAnimate()
        {
            var srs = EnemyController.Active.Where(e => e).Select(e => e.GetComponentInChildren<DirectionalSpriteAnimator>()).Where(a => a)
                .Select(a => a.GetComponent<SpriteRenderer>()).ToArray();
            Assert.IsNotEmpty(srs, "у врагов нет аниматора");
            var first = srs.Select(s => s.sprite).ToArray();
            yield return Wait(0.6f);
            Assert.IsTrue(srs.Where((s, i) => s && s.sprite != first[i]).Any(), "анимации врагов стоят");
        }

        /// <summary>Общий план: камера временно отводится на центр и орторазмер size.</summary>
        /// <summary>
        /// Лист хвата (Art Bible §5.1): каждое оружие из каталога в руках героя — вниз, вправо, влево, вверх; покой и середина атаки.
        /// Logs/play/grip_sheet.png — для глазной проверки рукоятей, перчаток и слоёв.
        /// </summary>
        IEnumerator GripSheet(HeroController hero)
        {
            var cam = Camera.main;
            if (!cam || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            var view = hero.GetComponentInChildren<WeaponView>();
            var body = hero.GetComponentInChildren<DirectionalSpriteAnimator>();
            var defs = view.Catalog.weapons.Where(w => w && w.sprite).ToArray();
            hero.enabled = false;
            var follow = cam.GetComponents<MonoBehaviour>().Where(m => m && m.enabled && (m.GetType().Name.Contains("Follow") || m.GetType().Name.Contains("PixelPerfect"))).ToArray();
            foreach (var f in follow) f.enabled = false;
            var dirs = new[] { Vector2.down, Vector2.right, Vector2.left, Vector2.up };
            const int tile = 160;
            var sheet = new Texture2D(tile * dirs.Length * 2, tile * defs.Length, TextureFormat.RGB24, false);
            var poseField = typeof(WeaponView).GetField("_poseTime", BindingFlags.NonPublic | BindingFlags.Instance);
            float ortho = cam.orthographicSize; var camPos = cam.transform.position;
            cam.orthographicSize = 1.1f;
            cam.transform.position = new Vector3(hero.transform.position.x, hero.transform.position.y + 0.6f, camPos.z);
            for (int r = 0; r < defs.Length; r++)
            {
                hero.SetSlot(0, WeaponFactory.Create(defs[r])); hero.State.ActiveSlot = 0; view.Show(hero.State.ActiveWeapon.Instance);
                for (int d = 0; d < dirs.Length; d++)
                {
                    body.SetFacing(dirs[d]); body.Play("idle");
                    view.Aim(dirs[d]);
                    yield return null;
                    for (int k = 0; k < 2; k++)
                    {
                        poseField.SetValue(view, k == 0 ? 99f : 0.05f);
                        view.Aim(dirs[d]);
                        var tex = Capture(cam, tile, tile);
                        sheet.SetPixels((d * 2 + k) * tile, (defs.Length - 1 - r) * tile, tile, tile, tex.GetPixels());
                        Object.Destroy(tex);
                    }
                }
            }
            sheet.Apply();
            File.WriteAllBytes("Logs/play/grip_sheet.png", sheet.EncodeToPNG());
            Object.Destroy(sheet);
            cam.orthographicSize = ortho; cam.transform.position = camPos;
            foreach (var f in follow) f.enabled = true;
            hero.enabled = true;
        }

        static Texture2D Capture(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24);
            var prev = cam.targetTexture; cam.targetTexture = rt;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            bool batcher = urp && urp.useSRPBatcher; if (urp) urp.useSRPBatcher = false;
            cam.Render();
            if (urp) urp.useSRPBatcher = batcher;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = prev; Object.Destroy(rt);
            return tex;
        }

        /// <summary>
        /// Кадр вместе с интерфейсом. В batchmode нет «конца кадра» (WaitForEndOfFrame и ScreenCapture зависают),
        /// поэтому оверлейные канвасы на кадр переводятся в Screen Space Camera и рендерятся камерой.
        /// </summary>
        IEnumerator ShotScreen(string name)
        {
            var cam = Camera.main;
            if (!cam || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            var overlays = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                                 .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var orders = overlays.Select(c => c.sortingOrder).ToArray();
            foreach (var c in overlays) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; c.sortingOrder = 1000 + c.sortingOrder; }
            yield return null;                                                        // канвасы перестраиваются под камеру
            Canvas.ForceUpdateCanvases();
            Shot(name);
            for (int i = 0; i < overlays.Length; i++) { overlays[i].renderMode = RenderMode.ScreenSpaceOverlay; overlays[i].sortingOrder = orders[i]; }
        }

        void ShotWide(string name, Vector3 center, float size)
        {
            var cam = Camera.main; if (!cam) return;
            var pos = cam.transform.position; float ortho = cam.orthographicSize;
            // пиксель-перфект и следование камеры перебивают размер и позицию — на кадр выключаем
            var follow = cam.GetComponents<MonoBehaviour>().Where(m => m && m.enabled && (m.GetType().Name.Contains("Follow") || m.GetType().Name.Contains("PixelPerfect"))).ToArray();
            foreach (var f in follow) f.enabled = false;
            cam.transform.position = new Vector3(center.x, center.y, pos.z); cam.orthographicSize = size;
            Shot(name);
            cam.transform.position = pos; cam.orthographicSize = ortho;
            foreach (var f in follow) f.enabled = true;
        }

        void Shot(string name)
        {
            var cam = Camera.main;
            if (!cam || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            var prev = cam.targetTexture; cam.targetTexture = rt;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            bool batcher = urp && urp.useSRPBatcher; if (urp) urp.useSRPBatcher = false;
            cam.Render();
            if (urp) urp.useSRPBatcher = batcher;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes($"Logs/play/{++_shot:00}_{name}.png", tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = prev;
            Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
