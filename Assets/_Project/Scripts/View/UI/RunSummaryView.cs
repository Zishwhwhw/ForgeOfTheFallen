using System;
using FotF.State;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FotF.View.UI
{
    /// <summary>Итоги забега (GDD §3.1): этаж, убийства, время, билд, кристаллы; кнопка «В убежище» сразу.</summary>
    public sealed class RunSummaryView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] TextMeshProUGUI title, body;
        [SerializeField] Button toHubButton;

        void Awake() { if (panel) panel.SetActive(false); }

        public bool Visible => panel && panel.activeSelf;

        public void Show(RunSummary s, Func<string, string> nameOf, Action toHub)
        {
            if (title) title.text = s.Victory ? "Победа" : "Поражение";
            if (body)
            {
                string Names(System.Collections.Generic.List<string> ids) => ids.Count == 0 ? "—" : string.Join(", ", ids.ConvertAll(id => nameOf(id)));
                int m = (int)(s.TimeSeconds / 60f), sec = (int)(s.TimeSeconds % 60f);
                body.text = $"Этаж: {(s.FloorReached > 4 ? "Голем" : s.FloorReached.ToString())}\nУбийства: {s.Kills}\nВремя: {m}:{sec:00}\n" +
                            $"Оружие: {(s.Weapons.Count == 0 ? "—" : string.Join(", ", s.Weapons))}\nПассивки: {Names(s.Passives)}\nПроклятия: {Names(s.Curses)}\nКристаллы: +{s.Crystals}";
            }
            if (toHubButton) { toHubButton.onClick.RemoveAllListeners(); toHubButton.onClick.AddListener(() => toHub()); }
            if (panel) panel.SetActive(true);
        }
    }
}
