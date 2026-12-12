using System.Collections.Generic;
using FotF.Logic.Generation;
using FotF.State;
using UnityEngine;
using UnityEngine.UI;

namespace FotF.View.UI
{
    /// <summary>
    /// Мини-карта (GDD §3.2): туман, видны соседние комнаты, значок типа на двери (торговец, фонтан, мини-босс, святилище).
    /// Клетки — экземпляры префаба cellPrefab (Image) в области grid; данные — Minimap.Build (Logic).
    /// </summary>
    public sealed class MinimapView : MonoBehaviour
    {
        [SerializeField] RectTransform grid;
        [SerializeField] Image cellPrefab;
        [SerializeField] float cellPixels = 18f;
        [SerializeField] Color unknownColor = new Color(1f, 1f, 1f, 0.25f);
        [SerializeField] Color visitedColor = new Color(0.8f, 0.8f, 0.8f, 0.9f);
        [SerializeField] Color currentColor = new Color(1f, 0.46f, 0.13f, 1f);
        [SerializeField] Color portalColor = new Color(0.17f, 0.91f, 0.96f, 1f);
        [Tooltip("Значки комнат по MinimapIcon: None, Merchant, Fountain, MiniBoss, Shrine")]
        [SerializeField] Sprite[] icons = new Sprite[5];

        readonly List<Image> _cells = new List<Image>();

        public void Hide() { foreach (var c in _cells) if (c) c.gameObject.SetActive(false); }

        public void Show(FloorLayout floor, ISet<int> openedSecrets, int currentRoom, int portalRoom)
        {
            var data = Minimap.Build(floor, openedSecrets);
            while (_cells.Count < data.Count) _cells.Add(Instantiate(cellPrefab, grid));
            int minX = int.MaxValue, minY = int.MaxValue;
            foreach (var r in floor.Rooms) { minX = Mathf.Min(minX, r.X); minY = Mathf.Min(minY, r.Y); }
            for (int i = 0; i < _cells.Count; i++)
            {
                var img = _cells[i];
                if (i >= data.Count || !data[i].Known) { img.gameObject.SetActive(false); continue; }
                var cell = data[i];
                var node = floor.Room(cell.RoomId);
                img.gameObject.SetActive(true);
                img.rectTransform.anchoredPosition = new Vector2((node.X - minX) * cellPixels, (node.Y - minY) * cellPixels);
                img.color = cell.RoomId == currentRoom ? currentColor : cell.RoomId == portalRoom ? portalColor : cell.Visited ? visitedColor : unknownColor;
                int icon = (int)cell.DoorIcon;
                img.sprite = icon > 0 && icon < icons.Length ? icons[icon] : null;
            }
        }
    }
}
