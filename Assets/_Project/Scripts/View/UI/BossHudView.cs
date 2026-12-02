using FotF.View.Enemies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FotF.View.UI
{
    /// <summary>Полоска HP босса сверху экрана (Docs/design/Босс Голем.md). Показывается, пока босс жив.</summary>
    public sealed class BossHudView : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] Image fill;
        [SerializeField] TextMeshProUGUI title;

        GolemController _boss;

        public void Show(GolemController boss)
        {
            _boss = boss;
            if (root) root.SetActive(boss != null);
            if (title && boss) title.text = "Голем из доспехов";
        }

        void LateUpdate()
        {
            if (_boss == null || !_boss.gameObject.activeInHierarchy) { if (root && root.activeSelf) root.SetActive(false); return; }
            if (fill) fill.fillAmount = _boss.State.MaxHp > 0 ? (float)_boss.State.Hp / _boss.State.MaxHp : 0f;
            if (title) title.text = _boss.Raging ? "Голем из доспехов — ЯРОСТЬ" : "Голем из доспехов";
        }
    }
}
