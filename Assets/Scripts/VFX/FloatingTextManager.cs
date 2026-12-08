using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class FloatingTextManager : MonoBehaviour
{
    public static FloatingTextManager Instance { get; private set; }

    public enum TextColorType
    {
        DamageHP,      // Đỏ = Mất HP
        DamageShield,  // Xanh lơ = Mất Shield / Nhận Shield
        HealHP,        // Xanh lá = Hồi HP
        TrueDamage,    // Cam = Sát thương chuẩn / DoT
        StatusInfo     // Vàng = Trượt / Trạng thái / Buff
    }

    [Header("Object Pool & UI Canvas Container")]
    public ObjectPool TextPool;
    public GameObject FloatingTextPrefab;
    public RectTransform FloatingContainer;

    public Func<BattleUnit, RectTransform> TargetRectResolver;

    private bool eventBound = false;

    private static readonly Color ColorDamageHP = new Color(1.0f, 0.28f, 0.28f, 1f);
    private static readonly Color ColorDamageShield = new Color(0.22f, 0.86f, 1.0f, 1f);
    private static readonly Color ColorHealHP = new Color(0.26f, 0.94f, 0.45f, 1f);
    private static readonly Color ColorTrueDamage = new Color(1.0f, 0.45f, 0.20f, 1f);
    private static readonly Color ColorStatusInfo = new Color(1.0f, 0.86f, 0.25f, 1f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsurePoolSetup();
    }

    private void OnEnable()
    {
        EnsurePoolSetup();
        if (!eventBound)
        {
            eventBound = true;
            DamagePipeline.OnFloatingTextRequested += HandleFloatingTextRequested;
        }
    }

    private void OnDestroy()
    {
        if (eventBound)
        {
            eventBound = false;
            DamagePipeline.OnFloatingTextRequested -= HandleFloatingTextRequested;
        }
        TargetRectResolver = null;
        StopAllCoroutines();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void EnsurePoolSetup()
    {
        if (TextPool == null) TextPool = GetComponent<ObjectPool>();
        if (TextPool == null) TextPool = ObjectPool.Instance;

        if (TextPool != null)
        {
            if (TextPool.Prefab == null && FloatingTextPrefab != null)
            {
                TextPool.Prefab = FloatingTextPrefab;
            }
            TextPool.Prewarm();
        }
    }

    private void HandleFloatingTextRequested(BattleUnit target, string content, DamagePipeline.FloatingTextKind kind)
    {
        Color color = ResolveColor(kind);
        ShowForUnit(target, content, color);
    }

    public void ShowText(string content, Vector3 worldPos, TextColorType colorType)
    {
        Color targetColor = ResolveTextColor(colorType);

        EnsurePoolSetup();
        if (TextPool == null || FloatingContainer == null)
        {
            Debug.Log($"[FloatingText] '{content}' tại {worldPos} ({colorType})");
            return;
        }

        Vector3 spawnPos = Camera.main != null ? Camera.main.WorldToScreenPoint(worldPos) : worldPos;
        SpawnAnimatedText(content, spawnPos, targetColor, Vector2.zero, useAnchored: false);
    }

    public void ShowAtRect(RectTransform targetRect, string content, TextColorType colorType)
    {
        if (string.IsNullOrEmpty(content)) return;
        Color targetColor = ResolveTextColor(colorType);

        EnsurePoolSetup();
        if (TextPool == null || FloatingContainer == null)
        {
            Debug.Log($"[FloatingText] '{content}' ({colorType})");
            return;
        }

        if (targetRect != null)
        {
            Vector3 worldCenter = targetRect.TransformPoint(targetRect.rect.center);
            Vector3 localInContainer = FloatingContainer.InverseTransformPoint(worldCenter);
            Vector2 anchoredStart = new Vector2(
                localInContainer.x + UnityEngine.Random.Range(-22f, 22f),
                localInContainer.y + 12f);
            SpawnAnimatedText(content, FloatingContainer.position, targetColor, anchoredStart, useAnchored: true);
            return;
        }

        SpawnAnimatedText(content, FloatingContainer.position, targetColor, Vector2.zero, useAnchored: true);
    }

    public static Color ResolveTextColor(TextColorType colorType)
    {
        return colorType switch
        {
            TextColorType.DamageHP => ColorDamageHP,
            TextColorType.DamageShield => ColorDamageShield,
            TextColorType.HealHP => ColorHealHP,
            TextColorType.TrueDamage => ColorTrueDamage,
            TextColorType.StatusInfo => ColorStatusInfo,
            _ => Color.white
        };
    }

    public void ShowForUnit(BattleUnit unit, string content, Color color)
    {
        if (string.IsNullOrEmpty(content)) return;

        EnsurePoolSetup();
        if (TextPool == null || FloatingContainer == null)
        {
            Debug.Log($"[FloatingText] {unit?.UnitName}: {content}");
            return;
        }

        RectTransform targetRect = (unit != null && TargetRectResolver != null) ? TargetRectResolver.Invoke(unit) : null;
        Vector2 anchoredStart = Vector2.zero;
        bool useAnchored = false;

        if (targetRect != null)
        {
            Vector3 worldCenter = targetRect.TransformPoint(targetRect.rect.center);
            Vector3 localInContainer = FloatingContainer.InverseTransformPoint(worldCenter);
            anchoredStart = new Vector2(localInContainer.x + UnityEngine.Random.Range(-22f, 22f), localInContainer.y + 12f);
            useAnchored = true;
        }
        else if (unit != null && Camera.main != null)
        {
            Vector3 screenPos = Camera.main.WorldToScreenPoint(unit.transform.position);
            SpawnAnimatedText(content, screenPos, color, Vector2.zero, useAnchored: false);
            return;
        }

        SpawnAnimatedText(content, FloatingContainer.position, color, anchoredStart, useAnchored);
    }

    private void SpawnAnimatedText(string content, Vector3 worldPos, Color color, Vector2 anchoredStart, bool useAnchored)
    {
        GameObject item = TextPool.Spawn(worldPos, Quaternion.identity, FloatingContainer);
        if (item == null) return;

        RectTransform rt = item.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.localScale = Vector3.one;
            if (useAnchored)
            {
                rt.anchoredPosition = anchoredStart;
            }
        }

        Text txt = item.GetComponent<Text>();
        if (txt != null)
        {
            txt.text = content;
            txt.color = color;
        }

        CanvasGroup cg = item.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = 1f;
        }

        StartCoroutine(AnimateAndDespawnCoroutine(item, rt, txt, cg, color));
    }

    private IEnumerator AnimateAndDespawnCoroutine(GameObject item, RectTransform rt, Text txt, CanvasGroup cg, Color baseColor)
    {
        float duration = 0.8f;
        float elapsed = 0f;
        Vector2 startPos = rt != null ? rt.anchoredPosition : Vector2.zero;

        while (elapsed < duration && item != null && item.activeSelf)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (rt != null)
            {
                // Bật nảy nhẹ lúc đầu và bay lên ~64px
                float yOffset = Mathf.Sin(t * Mathf.PI * 0.5f) * 64f;
                rt.anchoredPosition = startPos + new Vector2(0f, yOffset);
                float popScale = t < 0.18f ? Mathf.Lerp(1.24f, 1.0f, t / 0.18f) : 1.0f;
                rt.localScale = new Vector3(popScale, popScale, 1f);
            }

            float alpha = t < 0.55f ? 1f : Mathf.Clamp01(1f - ((t - 0.55f) / 0.45f));
            if (cg != null)
            {
                cg.alpha = alpha;
            }
            else if (txt != null)
            {
                Color c = baseColor;
                c.a = alpha;
                txt.color = c;
            }

            yield return null;
        }

        if (TextPool != null && item != null)
        {
            TextPool.Despawn(item);
        }
        else if (item != null)
        {
            item.SetActive(false);
        }
    }

    private static Color ResolveColor(DamagePipeline.FloatingTextKind kind)
    {
        return kind switch
        {
            DamagePipeline.FloatingTextKind.HPLoss => ColorDamageHP,
            DamagePipeline.FloatingTextKind.ShieldLoss => ColorDamageShield,
            DamagePipeline.FloatingTextKind.Heal => ColorHealHP,
            DamagePipeline.FloatingTextKind.TrueDamage => ColorTrueDamage,
            DamagePipeline.FloatingTextKind.StatusInfo => ColorStatusInfo,
            _ => Color.white
        };
    }
}
