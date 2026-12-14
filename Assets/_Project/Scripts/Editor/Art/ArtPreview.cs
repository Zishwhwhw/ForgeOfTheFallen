using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FotF.EditorTools.Art
{
    /// <summary>
    /// Витрина арта без Play: временная сцена с комнатой, героями, врагами, пропсами и пикапами → PNG (Logs/art_preview.png).
    /// Для проверки сгенерированного арта в batchmode (-executeMethod FotF.EditorTools.Art.ArtPreview.Render).
    /// </summary>
    public static class ArtPreview
    {
        const string P = "Assets/_Project/Prefabs/";

        [MenuItem("FotF/Арт/Снимок витрины арта")]
        public static void Render()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Place("Rooms/room_combat_large", Vector2.zero);
            float x = -8.5f;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { P + "Enemies" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                Place(path, new Vector2(x, 4f), true); x += 1.4f;
            }
            Place("Boss/boss_golem", new Vector2(6.5f, -3.5f));
            Place("Boss/boss_shield_minion", new Vector2(3.5f, -4.5f));
            Place("Heroes/hero_knight", new Vector2(-3f, -1f));
            Place("Heroes/hero_mage", new Vector2(-1.5f, -1f));
            x = -8.5f;
            foreach (var p in new[] { "Pickups/pickup_gold", "Pickups/pickup_mana_orb", "Combat/bomb", "World/prop_cover", "World/prop_barrel", "World/hazard_lava", "World/hazard_spikes", "World/portal" })
            { Place(p, new Vector2(x, -5.5f)); x += 2.2f; }

            var lightGo = new GameObject("Global Light");
            var light = lightGo.AddComponent<Light2D>(); light.lightType = Light2D.LightType.Global; light.intensity = 1f;

            Shot(new Vector3(0, 0, -10), 9f, "Logs/art_preview.png");
            // сервисные комнаты отдельным кадром
            float cx = 0;
            foreach (var r in new[] { "Rooms/room_fountain", "Rooms/room_shrine", "Rooms/room_helper_cage" }) { Place(r, new Vector2(100 + cx, 0)); cx += 14f; }
            Place("Rooms/room_merchant", new Vector2(100 + 7f, -13f));
            Shot(new Vector3(100 + 14f, -5f, -10), 12f, "Logs/art_preview_rooms.png");
            Debug.Log("[Art] снимки: Logs/art_preview.png, Logs/art_preview_rooms.png");
        }

        /// <summary>Снимок убежища без Play: общий план острова лобби и крупный кадр у костра → Logs/refuge_*.png.</summary>
        [MenuItem("FotF/Арт/Снимок убежища")]
        public static void RefugeShot()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Refuge.unity", OpenSceneMode.Single);
            var main = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)[0];
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            Shot(new Vector3(0, 0.6f, -10), 8.6f, "Logs/refuge_wide.png", main);
            Shot(new Vector3(0, 0.5f, -10), 5.2f, "Logs/refuge_close.png", main);
            Shot(new Vector3(0, 7.5f, -10), 4.5f, "Logs/refuge_portal.png", main);
            Debug.Log("[Art] убежище: Logs/refuge_wide.png, refuge_close.png, refuge_portal.png");
        }

        public static void BatchRefuge()
        {
            FotF.EditorTools.Build.SliceBuilder.BuildAll();
            RefugeShot();
            EditorApplication.Exit(0);
        }

        static GameObject Place(string rel, Vector2 pos, bool full = false)
        {
            var path = full ? rel : P + rel + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { Debug.LogWarning("[Art] нет " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = pos;
            // первый кадр анимации, без запуска Play
            foreach (var anim in go.GetComponentsInChildren<FotF.View.Animation.DirectionalSpriteAnimator>(true))
            {
                var set = new SerializedObject(anim).FindProperty("animationSet").objectReferenceValue as FotF.View.Animation.SpriteAnimationSet;
                var sr = anim.GetComponent<SpriteRenderer>();
                if (set && set.clips.Length > 0 && sr)
                {
                    var c = set.Find("idle");
                    var frames = c.down.Length > 0 ? c.down : c.side;
                    if (frames.Length > 0) sr.sprite = frames[0];
                }
            }
            return go;
        }

        static void Shot(Vector3 pos, float size, string file, Camera like = null)
        {
            var camGo = new GameObject("PreviewCam");
            var cam = camGo.AddComponent<Camera>();
            if (like) cam.CopyFrom(like);                                  // настройки камеры сцены (2D-рендерер со светом)
            cam.enabled = false;
            cam.orthographic = true; cam.orthographicSize = size; cam.transform.position = pos;
            cam.backgroundColor = new Color32(0x18, 0x14, 0x25, 0xff); cam.clearFlags = CameraClearFlags.SolidColor;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            var likeData = like ? like.GetComponent<UniversalAdditionalCameraData>() : null;
            if (likeData) { data.renderPostProcessing = likeData.renderPostProcessing; }
            int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt;
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            bool batcher = urp && urp.useSRPBatcher;
            if (urp) urp.useSRPBatcher = false;                       // в batchmode батчер путает текстуры спрайтов
            cam.Render();
            if (urp) urp.useSRPBatcher = batcher;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(camGo);
        }
    }
}
