using System.Collections.Generic;
using FotF.Data;
using FotF.View.Combat;
using UnityEngine;

namespace FotF.View.Enemies
{
    /// <summary>
    /// Смерть обычного врага, элиты, химеры, мини-босса (GDD §10.2, решение 27.11): белое мерцание 0.15 с → сплющивание за 0.15 с
    /// (высота до 20%, ширина ×1.3) → плоский затемнённый «блин» лежит трупом до конца этажа. Без крови, без покадровой анимации.
    /// Трупов на этаже не больше constants.corpseLimitPerFloor — старые убираются. Числа — gamefeel.json death.
    /// </summary>
    public sealed class EnemyDeathView : MonoBehaviour
    {
        [Tooltip("Что сплющивать (корень спрайта; точка опоры — ноги)")]
        [SerializeField] Transform visual;
        [SerializeField] SpriteRenderer sprite;
        [SerializeField] Material flashMaterial;
        [Tooltip("Убрать при смерти: тени, свечение глаз, телеграф")]
        [SerializeField] GameObject[] hideOnDeath = System.Array.Empty<GameObject>();

        static readonly LinkedList<GameObject> Corpses = new LinkedList<GameObject>();

        float _t = -1f;
        GameFeelSettings.Death _d;
        Vector3 _scale0;
        Material _normal;
        Color _color0;

        public bool Playing => _t >= 0f;

        public void Play()
        {
            var gf = CombatContext.Current && CombatContext.Current.Database ? CombatContext.Current.Database.gameFeel : null;
            _d = gf ? gf.death : new GameFeelSettings.Death();
            if (!visual) visual = transform;
            _scale0 = visual.localScale;
            if (sprite) { _normal = sprite.sharedMaterial; _color0 = sprite.color; if (flashMaterial) sprite.sharedMaterial = flashMaterial; }
            foreach (var g in hideOnDeath) if (g) g.SetActive(false);
            _t = 0f;
            RegisterCorpse(gameObject);
        }

        void Update()
        {
            if (_t < 0f) return;
            _t += Time.deltaTime;
            if (_t < _d.flashSeconds) return;
            if (sprite && sprite.sharedMaterial != _normal) sprite.sharedMaterial = _normal;
            float k = _d.squashSeconds > 0f ? Mathf.Clamp01((_t - _d.flashSeconds) / _d.squashSeconds) : 1f;
            visual.localScale = new Vector3(_scale0.x * Mathf.Lerp(1f, _d.squashScaleX, k), _scale0.y * Mathf.Lerp(1f, _d.squashScaleY, k), _scale0.z);
            if (sprite) sprite.color = Color.Lerp(_color0, _color0 * (1f - _d.corpseDarken) + new Color(0, 0, 0, _color0.a * _d.corpseDarken), k);
            if (k >= 1f) { if (sprite) sprite.sortingOrder = -1; enabled = false; }   // блин под живыми
        }

        static void RegisterCorpse(GameObject g)
        {
            Corpses.AddLast(g);
            int limit = CombatContext.Current && CombatContext.Current.Database && CombatContext.Current.Database.constants
                ? CombatContext.Current.Database.constants.corpseLimitPerFloor : 300;
            while (Corpses.Count > Mathf.Max(1, limit))
            {
                var old = Corpses.First.Value;
                Corpses.RemoveFirst();
                if (old) Destroy(old);
            }
        }

        /// <summary>Новый этаж: старые трупы уничтожены вместе с комнатами — забыть ссылки.</summary>
        public static void ClearCorpses() => Corpses.Clear();
    }
}
