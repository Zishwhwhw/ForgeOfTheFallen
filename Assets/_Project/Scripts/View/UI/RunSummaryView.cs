using System;
using FotF.State;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FotF.Utils.Localization;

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
            if (title) title.text = Loc.T(s.Victory ? "summary.victory" : "summary.defeat");
            if (body)
            {
                string Names(System.Collections.Generic.List<string> ids) => ids.Count == 0 ? "—" : string.Join(", ", ids.ConvertAll(id => nameOf(id)));
                int m = (int)(s.TimeSeconds / 60f), sec = (int)(s.TimeSeconds % 60f);
                body.text = Loc.T("summary.body", s.FloorReached > 4 ? Loc.T("summary.golem") : s.FloorReached.ToString(), s.Kills, $"{m}:{sec:00}",
                    s.Weapons.Count == 0 ? "—" : string.Join(", ", s.Weapons), Names(s.Passives), Names(s.Curses), s.Crystals);
            }
            if (toHubButton) { toHubButton.onClick.RemoveAllListeners(); toHubButton.onClick.AddListener(() => toHub()); }
            if (panel) panel.SetActive(true);
        }
    }
}
