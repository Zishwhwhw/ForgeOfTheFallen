using FotF.View.UI.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FotF.EditorTools.Build
{
    /// <summary>
    /// Кирпичики серой коробки UI для editor-сборщиков: текст/кнопка/слайдер/переключатель на TMP со шрифтом с кириллицей.
    /// Только для инструментов редактора: результат сохраняется в префаб/сцену и дальше правится в Inspector.
    /// </summary>
    public static class UiKit
    {
        public const string FontPath = "Assets/_Project/Art/UI/Fonts/font_ui_dynamic.asset";
        public static readonly Color PanelColor = new Color(0.08f, 0.07f, 0.07f, 0.94f);
        public static readonly Color DimColor = new Color(0f, 0f, 0f, 0.6f);
        public static readonly Color ButtonColor = new Color(0.22f, 0.18f, 0.16f, 1f);
        public static readonly Color TextColor = new Color(0.96f, 0.91f, 0.82f, 1f);

        static TMP_FontAsset _font;
        public static TMP_FontAsset Font => _font ? _font : (_font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath));

        static DefaultControls.Resources Res => new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
        };

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            if (parent) rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        public static void Center(RectTransform rt, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = Vector2.zero;
        }

        /// <summary>Панель-столбец: фон + вертикальная раскладка.</summary>
        public static RectTransform Column(string name, Transform parent, Vector2 size, Color color, float spacing = 14f)
        {
            var rt = Rect(name, parent);
            Center(rt, size);
            rt.gameObject.AddComponent<Image>().color = color;
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(36, 36, 28, 28);
            v.spacing = spacing;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform Row(string name, Transform parent, float height = 56f)
        {
            var rt = Rect(name, parent);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 16; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            Layout(rt.gameObject, height: height);
            return rt;
        }

        public static LayoutElement Layout(GameObject go, float width = -1, float height = -1, float flexW = -1)
        {
            var le = go.GetComponent<LayoutElement>() ? go.GetComponent<LayoutElement>() : go.AddComponent<LayoutElement>();
            if (width >= 0) le.preferredWidth = width;
            if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string locKey, float size = 34f,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, string plain = null)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            Style(t, size, align);
            t.text = plain ?? locKey ?? "";
            if (!string.IsNullOrEmpty(locKey)) rt.gameObject.AddComponent<LocalizedText>().Key = locKey;
            return t;
        }

        public static void Style(TMP_Text t, float size, TextAlignmentOptions align)
        {
            if (Font) t.font = Font;
            t.fontSize = size;
            t.color = TextColor;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>Кнопка с подписью по ключу локализации. label — текст кнопки (для динамичных значений).</summary>
        public static Button Button(string name, Transform parent, string locKey, out TextMeshProUGUI label, float height = 64f)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Res.standard; img.type = Image.Type.Sliced; img.color = ButtonColor;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.25f, 1.15f, 1f, 1f);
            colors.selectedColor = new Color(1.4f, 1.2f, 0.9f, 1f);
            b.colors = colors;
            Layout(rt.gameObject, height: height);
            label = Text("Label", rt, locKey, 34f, TextAlignmentOptions.Center);
            Stretch((RectTransform)label.transform);
            return b;
        }

        public static Button Button(string name, Transform parent, string locKey, float height = 64f) =>
            Button(name, parent, locKey, out _, height);

        public static Slider Slider(string name, Transform parent, float min = 0f, float max = 1f, bool whole = false)
        {
            var go = DefaultControls.CreateSlider(Res);
            go.name = name;
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var s = go.GetComponent<Slider>();
            s.minValue = min; s.maxValue = max; s.wholeNumbers = whole;
            Layout(go, width: 360, flexW: 1);
            return s;
        }

        public static Toggle Toggle(string name, Transform parent)
        {
            var go = DefaultControls.CreateToggle(Res);
            go.name = name;
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var label = go.transform.Find("Label");
            if (label) Object.DestroyImmediate(label.gameObject);   // подпись — TMP в строке, не legacy Text
            var bg = go.transform.Find("Background") as RectTransform;
            if (bg) { bg.anchorMin = bg.anchorMax = new Vector2(0f, 0.5f); bg.pivot = new Vector2(0f, 0.5f); bg.sizeDelta = new Vector2(40, 40); bg.anchoredPosition = Vector2.zero; }
            Layout(go, width: 48);
            return go.GetComponent<Toggle>();
        }

        /// <summary>Строка «подпись — элемент».</summary>
        public static RectTransform LabeledRow(string name, Transform parent, string locKey)
        {
            var row = Row(name, parent);
            var t = Text("Label", row, locKey);
            Layout(t.gameObject, width: 320);
            return row;
        }

        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Build] у {target.GetType().Name} нет поля {field}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string field, params Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null || !p.isArray) { Debug.LogError($"[Build] у {target.GetType().Name} нет массива {field}"); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetMask(Object target, string field, LayerMask mask)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Build] у {target.GetType().Name} нет поля {field}"); return; }
            p.intValue = mask.value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetValue(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Build] у {target.GetType().Name} нет поля {field}"); return; }
            if (p.propertyType == SerializedPropertyType.Integer) p.intValue = Mathf.RoundToInt(value);
            else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value != 0;
            else if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = Mathf.RoundToInt(value);
            else p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetString(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Build] у {target.GetType().Name} нет поля {field}"); return; }
            p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
