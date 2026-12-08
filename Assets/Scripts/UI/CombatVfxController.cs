using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    public enum CombatAttackVisualKind
    {
        None,
        MeleeSlash,
        RangedProjectile,
        MageMeteor
    }

    /// <summary>
    /// Tách phần tạo sprite thủ tục, đổ bóng, hiệu ứng thở, lao chém, bắn đạn, thiên thạch và nhấp nháy trúng đòn
    /// ra khỏi TacticalCombatUI để giữ UI gọn gàng theo kiến trúc modular.
    /// </summary>
    public class CombatVfxController : MonoBehaviour
    {
        private class ActiveAttackAnim
        {
            public string AttackerUnitId;
            public TacticalCombatUI.CombatCellSlot AttackerCell;
            public RectTransform StandRt;
            public Transform OriginalParent;
            public int OriginalSiblingIndex;
            public Vector2 OriginalAnchorMin;
            public Vector2 OriginalAnchorMax;
            public Vector2 OriginalOffsetMin;
            public Vector2 OriginalOffsetMax;
            public Vector2 OriginalAnchoredPos;
            public Vector2 OriginalPivot;
            public Vector3 OriginalLocalScale;
            public Coroutine Coroutine;
            public readonly List<GameObject> SpawnedVfxObjects = new List<GameObject>();
        }

        public Sprite GroundShadowSprite { get; private set; }
        public Sprite PedestalDiscSprite { get; private set; }
        public Sprite PedestalRingSprite { get; private set; }

        private Sprite slashArcSprite;
        private Sprite impactSparkSprite;
        private Sprite projectileSprite;
        private Sprite orbSprite;
        private Sprite pillarBeamSprite;

        private struct ActiveCellShake
        {
            public RectTransform Target;
            public Vector2 OriginalPos;
        }

        private readonly List<Texture2D> runtimeTextures = new List<Texture2D>();
        private readonly List<Sprite> runtimeSprites = new List<Sprite>();
        private readonly List<ActiveAttackAnim> activeAttackAnims = new List<ActiveAttackAnim>();
        private readonly List<Coroutine> standaloneVfxCoroutines = new List<Coroutine>();
        private readonly List<GameObject> standaloneVfxObjects = new List<GameObject>();
        private readonly List<ActiveCellShake> activeCellShakes = new List<ActiveCellShake>();

        private RectTransform animationLayer;
        private ArenaAtmosphereController atmosphere;

        public void Initialize(RectTransform combatAnimationLayer)
        {
            animationLayer = combatAnimationLayer;
            EnsureAssets();
        }

        public void SetAtmosphere(ArenaAtmosphereController controller)
        {
            atmosphere = controller;
        }

        public void EnsureAssets()
        {
            if (GroundShadowSprite == null) GroundShadowSprite = CreateGroundShadowSprite();
            if (PedestalDiscSprite == null) PedestalDiscSprite = CreatePedestalDiscSprite(256, 128);
            if (PedestalRingSprite == null) PedestalRingSprite = CreatePedestalRingSprite(256, 128);
            if (slashArcSprite == null) slashArcSprite = CreateSlashArcSprite(160, 160);
            if (impactSparkSprite == null) impactSparkSprite = CreateImpactSparkSprite(96, 96);
            if (projectileSprite == null) projectileSprite = CreateProjectileBoltSprite(128, 40);
            if (orbSprite == null) orbSprite = CreateGlowingOrbSprite(96, 96);
            if (pillarBeamSprite == null) pillarBeamSprite = CreateVerticalPillarSprite(96, 192);
        }

        public Sprite CreateArenaGradientSprite(bool isFireArena)
        {
            const int width = 256;
            const int height = 144;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[width * height];

            Color skyTop = isFireArena ? new Color(0.08f, 0.03f, 0.05f, 1f) : new Color(0.04f, 0.07f, 0.14f, 1f);
            Color horizon = isFireArena ? new Color(0.32f, 0.10f, 0.08f, 1f) : new Color(0.11f, 0.24f, 0.30f, 1f);
            Color floorColor = isFireArena ? new Color(0.14f, 0.05f, 0.06f, 1f) : new Color(0.07f, 0.14f, 0.19f, 1f);
            Color centerGlow = isFireArena ? new Color(0.55f, 0.20f, 0.07f, 1f) : new Color(0.14f, 0.36f, 0.44f, 1f);

            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)(width - 1);
                    Color baseCol = v > 0.64f
                        ? Color.Lerp(horizon, skyTop, Mathf.Clamp01((v - 0.64f) / 0.36f))
                        : Color.Lerp(floorColor, horizon, Mathf.Clamp01(v / 0.64f));

                    float dx = (u - 0.5f) * 1.4f;
                    float dy = (v - 0.52f) * 2.1f;
                    float arenaDist = Mathf.Sqrt(dx * dx + dy * dy);
                    float glowMask = Mathf.Exp(-arenaDist * arenaDist * 2.4f) * 0.35f;
                    baseCol = Color.Lerp(baseCol, centerGlow, glowMask);

                    float ringDelta = Mathf.Abs(arenaDist - 0.56f);
                    if (ringDelta < 0.04f)
                    {
                        baseCol = Color.Lerp(baseCol, centerGlow * 1.5f, (1f - ringDelta / 0.04f) * 0.22f);
                    }

                    float edgeDist = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 2f;
                    float vignette = Mathf.Lerp(1f, 0.55f, Mathf.Pow(Mathf.Clamp01(edgeDist), 2.2f));
                    pixels[y * width + x] = new Color(baseCol.r * vignette, baseCol.g * vignette, baseCol.b * vignette, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        public void UpdateIdleBreathing(TacticalCombatUI.CombatCellSlot[] cells)
        {
            if (cells == null) return;
            float now = Time.time;
            for (int i = 0; i < cells.Length; i++)
            {
                TacticalCombatUI.CombatCellSlot cell = cells[i];
                if (cell == null || cell.StandRectTransform == null || !cell.HasBoundLivingUnit) continue;
                if (cell.UnitVisualRoot == null || !cell.UnitVisualRoot.gameObject.activeInHierarchy) continue;
                if (cell.StandRectTransform.parent != cell.UnitVisualRoot) continue;
                if (cell.LungeCoroutine != null || cell.HitReactionCoroutine != null || HasActiveAttackForCell(cell)) continue;

                float scaleYOffset = Mathf.Sin(now * 2.4f + cell.IdleBreathPhase) * 0.025f;
                Vector3 baseScale = cell.BaseStandScale.sqrMagnitude > 0.001f ? cell.BaseStandScale : Vector3.one;
                cell.StandRectTransform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + scaleYOffset), baseScale.z);

                if (Mathf.Abs(cell.StandRectTransform.pivot.y) > 0.01f && cell.HasCachedStandTransform)
                {
                    float compY = cell.StandRectTransform.rect.height * scaleYOffset * cell.StandRectTransform.pivot.y;
                    cell.StandRectTransform.anchoredPosition = cell.BaseStandAnchoredPos + new Vector2(0f, compY);
                }
            }
        }

        public bool HasActiveAttackForCell(TacticalCombatUI.CombatCellSlot cell)
        {
            if (cell == null) return false;
            for (int i = 0; i < activeAttackAnims.Count; i++)
            {
                if (activeAttackAnims[i].AttackerCell == cell) return true;
            }
            return false;
        }

        public void CleanupActiveAttackForCell(TacticalCombatUI.CombatCellSlot cell)
        {
            if (cell == null) return;
            for (int i = activeAttackAnims.Count - 1; i >= 0; i--)
            {
                if (activeAttackAnims[i].AttackerCell == cell)
                {
                    StopAndRestoreAttackAnimAt(i);
                }
            }
        }

        public void CleanupActiveAttackForUnit(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return;
            for (int i = activeAttackAnims.Count - 1; i >= 0; i--)
            {
                if (activeAttackAnims[i].AttackerUnitId == unitId)
                {
                    StopAndRestoreAttackAnimAt(i);
                }
            }
        }

        public void CleanupAllAnimations()
        {
            for (int i = activeAttackAnims.Count - 1; i >= 0; i--)
            {
                StopAndRestoreAttackAnimAt(i);
            }
            activeAttackAnims.Clear();

            for (int i = 0; i < standaloneVfxCoroutines.Count; i++)
            {
                if (standaloneVfxCoroutines[i] != null) StopCoroutine(standaloneVfxCoroutines[i]);
            }
            standaloneVfxCoroutines.Clear();

            for (int i = 0; i < standaloneVfxObjects.Count; i++)
            {
                if (standaloneVfxObjects[i] != null) Destroy(standaloneVfxObjects[i]);
            }
            standaloneVfxObjects.Clear();

            for (int i = 0; i < activeCellShakes.Count; i++)
            {
                if (activeCellShakes[i].Target != null)
                {
                    activeCellShakes[i].Target.anchoredPosition = activeCellShakes[i].OriginalPos;
                }
            }
            activeCellShakes.Clear();
        }

        public void PlayCollisionImpactVfx(RectTransform cellRect)
        {
            EnsureAssets();
            if (cellRect == null || animationLayer == null) return;

            Vector2 centerLocal = WorldToLayerAnchoredPos(animationLayer, cellRect.TransformPoint(cellRect.rect.center));
            RectTransform shakeTarget = ResolveSafeShakeTarget(cellRect);
            standaloneVfxCoroutines.Add(StartCoroutine(PlayCollisionImpactCoroutine(centerLocal, shakeTarget)));
        }

        public void PlayTelegraphDetonationVfx(List<RectTransform> targetCellRects)
        {
            EnsureAssets();
            if (targetCellRects == null || targetCellRects.Count == 0 || animationLayer == null) return;

            List<Vector2> centers = new List<Vector2>(targetCellRects.Count);
            for (int i = 0; i < targetCellRects.Count; i++)
            {
                RectTransform rt = targetCellRects[i];
                if (rt == null) continue;
                centers.Add(WorldToLayerAnchoredPos(animationLayer, rt.TransformPoint(rt.rect.center)));
            }
            if (centers.Count == 0) return;

            standaloneVfxCoroutines.Add(StartCoroutine(PlayTelegraphDetonationCoroutine(centers)));
        }

        public void PlayElementalReactionVfx(RectTransform targetCellRect, bool isPoisonBurnExplosion)
        {
            EnsureAssets();
            if (targetCellRect == null || animationLayer == null) return;

            Vector2 centerLocal = WorldToLayerAnchoredPos(animationLayer, targetCellRect.TransformPoint(targetCellRect.rect.center));
            if (isPoisonBurnExplosion)
            {
                standaloneVfxCoroutines.Add(StartCoroutine(PlayPoisonBurnReactionCoroutine(centerLocal)));
            }
            else
            {
                standaloneVfxCoroutines.Add(StartCoroutine(PlayRootNailReactionCoroutine(centerLocal)));
            }
        }

        private static RectTransform ResolveSafeShakeTarget(RectTransform cellRect)
        {
            if (cellRect == null) return null;
            if (cellRect.parent != null && cellRect.parent.GetComponent<LayoutGroup>() != null)
            {
                Transform visual = cellRect.Find("UnitVisualRoot");
                if (visual is RectTransform visualRt) return visualRt;
                return null;
            }
            return cellRect;
        }

        private Vector2 RegisterOrGetOriginalShakePos(RectTransform target)
        {
            for (int i = 0; i < activeCellShakes.Count; i++)
            {
                if (activeCellShakes[i].Target == target)
                {
                    return activeCellShakes[i].OriginalPos;
                }
            }
            Vector2 orig = target.anchoredPosition;
            activeCellShakes.Add(new ActiveCellShake { Target = target, OriginalPos = orig });
            return orig;
        }

        private void ReleaseCellShake(RectTransform target, Vector2 originalPos)
        {
            if (target != null)
            {
                target.anchoredPosition = originalPos;
            }
            for (int i = activeCellShakes.Count - 1; i >= 0; i--)
            {
                if (activeCellShakes[i].Target == target)
                {
                    activeCellShakes.RemoveAt(i);
                }
            }
        }

        private IEnumerator PlayCollisionImpactCoroutine(Vector2 centerLocal, RectTransform shakeTarget)
        {
            RectTransform layer = animationLayer;
            if (layer == null) yield break;

            List<GameObject> spawned = new List<GameObject>(10);
            Image outerRing = CreateLayerVfxImage("CollisionShockRing", layer, PedestalRingSprite, new Color(1.0f, 0.72f, 0.28f, 0.98f), centerLocal, new Vector2(180f, 96f));
            Image coreFlash = CreateLayerVfxImage("CollisionCoreFlash", layer, impactSparkSprite, new Color(1.0f, 0.92f, 0.72f, 0.98f), centerLocal, new Vector2(158f, 158f));
            spawned.Add(outerRing.gameObject);
            spawned.Add(coreFlash.gameObject);
            standaloneVfxObjects.Add(outerRing.gameObject);
            standaloneVfxObjects.Add(coreFlash.gameObject);

            const int sparkCount = 6;
            List<Image> sparks = new List<Image>(sparkCount);
            List<Vector2> dirs = new List<Vector2>(sparkCount);
            for (int i = 0; i < sparkCount; i++)
            {
                float ang = (i / (float)sparkCount) * Mathf.PI * 2f + 0.35f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Color spCol = (i % 2 == 0) ? new Color(1.0f, 0.96f, 0.85f, 1f) : new Color(1.0f, 0.52f, 0.14f, 1f);
                Image sp = CreateLayerVfxImage($"CollisionSpark_{i}", layer, orbSprite, spCol, centerLocal, new Vector2(22f, 22f));
                sparks.Add(sp);
                dirs.Add(dir);
                spawned.Add(sp.gameObject);
                standaloneVfxObjects.Add(sp.gameObject);
            }

            Vector2 origShakePos = Vector2.zero;
            if (shakeTarget != null)
            {
                origShakePos = RegisterOrGetOriginalShakePos(shakeTarget);
            }

            atmosphere?.PlayScreenShake(9.5f, 0.22f);
            atmosphere?.PlayImpactFlash(new Color(1.0f, 0.52f, 0.14f), 0.24f, 0.16f);

            const float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float inv = 1f - t;

                if (outerRing != null)
                {
                    float ringScale = Mathf.Lerp(0.45f, 1.90f, t);
                    outerRing.rectTransform.localScale = new Vector3(ringScale, ringScale, 1f);
                    outerRing.color = new Color(1.0f, Mathf.Lerp(0.95f, 0.45f, t), Mathf.Lerp(0.75f, 0.12f, t), inv);
                }
                if (coreFlash != null)
                {
                    float flashScale = Mathf.Lerp(0.55f, 1.50f, t);
                    coreFlash.rectTransform.localScale = new Vector3(flashScale, flashScale, 1f);
                    coreFlash.color = new Color(1.0f, 0.92f, 0.72f, inv * 0.95f);
                }
                for (int i = 0; i < sparks.Count; i++)
                {
                    if (sparks[i] == null) continue;
                    sparks[i].rectTransform.anchoredPosition = centerLocal + dirs[i] * (t * 112f);
                    Color sc = sparks[i].color;
                    sc.a = inv;
                    sparks[i].color = sc;
                }
                if (shakeTarget != null)
                {
                    float sx = Mathf.Sin(t * Mathf.PI * 8f) * 15f * inv;
                    float sy = Mathf.Cos(t * Mathf.PI * 6f) * 6f * inv;
                    shakeTarget.anchoredPosition = origShakePos + new Vector2(sx, sy);
                }
                yield return null;
            }

            if (shakeTarget != null)
            {
                ReleaseCellShake(shakeTarget, origShakePos);
            }
            CleanupSpawnedStandaloneList(spawned);
        }

        private IEnumerator PlayTelegraphDetonationCoroutine(List<Vector2> centers)
        {
            RectTransform layer = animationLayer;
            if (layer == null) yield break;

            List<GameObject> spawned = new List<GameObject>(centers.Count * 9);
            List<Image> pillars = new List<Image>(centers.Count);
            List<Image> cores = new List<Image>(centers.Count);
            List<Image> rings = new List<Image>(centers.Count);
            List<Image> embers = new List<Image>(centers.Count * 6);
            List<Vector2> emberOrigins = new List<Vector2>(centers.Count * 6);
            List<Vector2> emberDirs = new List<Vector2>(centers.Count * 6);

            for (int c = 0; c < centers.Count; c++)
            {
                Vector2 pt = centers[c];
                Image pillar = CreateLayerVfxImage($"DetonatePillar_{c}", layer, pillarBeamSprite, new Color(1.0f, 0.24f, 0.08f, 0.96f), pt + new Vector2(0f, 52f), new Vector2(146f, 250f));
                Image core = CreateLayerVfxImage($"DetonateCore_{c}", layer, impactSparkSprite, new Color(1.0f, 0.68f, 0.18f, 0.98f), pt, new Vector2(186f, 186f));
                Image ring = CreateLayerVfxImage($"DetonateRing_{c}", layer, PedestalRingSprite, new Color(1.0f, 0.18f, 0.06f, 0.94f), pt, new Vector2(182f, 92f));

                pillars.Add(pillar);
                cores.Add(core);
                rings.Add(ring);
                spawned.Add(pillar.gameObject);
                spawned.Add(core.gameObject);
                spawned.Add(ring.gameObject);
                standaloneVfxObjects.Add(pillar.gameObject);
                standaloneVfxObjects.Add(core.gameObject);
                standaloneVfxObjects.Add(ring.gameObject);

                for (int e = 0; e < 6; e++)
                {
                    float ang = (e / 6f) * Mathf.PI * 2f + c * 0.4f;
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.85f + 0.35f);
                    Image emb = CreateLayerVfxImage($"DetonateEmber_{c}_{e}", layer, orbSprite, new Color(1.0f, 0.56f, 0.14f, 1f), pt, new Vector2(20f, 20f));
                    embers.Add(emb);
                    emberOrigins.Add(pt);
                    emberDirs.Add(dir);
                    spawned.Add(emb.gameObject);
                    standaloneVfxObjects.Add(emb.gameObject);
                }
            }

            atmosphere?.PlayScreenShake(13f, 0.28f);
            atmosphere?.PlayImpactFlash(new Color(1.0f, 0.20f, 0.06f), 0.36f, 0.24f);

            const float duration = 0.30f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float inv = 1f - t;

                for (int i = 0; i < pillars.Count; i++)
                {
                    if (pillars[i] != null)
                    {
                        float sx = Mathf.Lerp(1.25f, 0.35f, t);
                        float sy = Mathf.Lerp(0.45f, 1.35f, Mathf.Min(1f, t * 2.2f));
                        pillars[i].rectTransform.localScale = new Vector3(sx, sy, 1f);
                        pillars[i].color = new Color(1.0f, Mathf.Lerp(0.65f, 0.16f, t), 0.08f, inv);
                    }
                    if (cores[i] != null)
                    {
                        float sc = Mathf.Lerp(0.50f, 1.72f, t);
                        cores[i].rectTransform.localScale = new Vector3(sc, sc, 1f);
                        cores[i].color = new Color(1.0f, 0.68f, 0.18f, inv);
                    }
                    if (rings[i] != null)
                    {
                        float rsc = Mathf.Lerp(0.45f, 1.95f, t);
                        rings[i].rectTransform.localScale = new Vector3(rsc, rsc, 1f);
                        rings[i].color = new Color(1.0f, 0.20f, 0.06f, inv * 0.90f);
                    }
                }

                for (int e = 0; e < embers.Count; e++)
                {
                    if (embers[e] == null) continue;
                    embers[e].rectTransform.anchoredPosition = emberOrigins[e] + emberDirs[e] * (t * 135f);
                    Color ec = embers[e].color;
                    ec.a = inv;
                    embers[e].color = ec;
                }
                yield return null;
            }

            CleanupSpawnedStandaloneList(spawned);
        }

        private IEnumerator PlayPoisonBurnReactionCoroutine(Vector2 centerLocal)
        {
            RectTransform layer = animationLayer;
            if (layer == null) yield break;

            List<GameObject> spawned = new List<GameObject>(14);
            Image outerToxicCloud = CreateLayerVfxImage("PoisonGasOuter", layer, orbSprite, new Color(0.24f, 0.94f, 0.36f, 0.85f), centerLocal, new Vector2(175f, 175f));
            Image toxicRing = CreateLayerVfxImage("PoisonGasRing", layer, PedestalRingSprite, new Color(0.32f, 0.98f, 0.42f, 0.95f), centerLocal, new Vector2(190f, 110f));
            Image innerFireBlast = CreateLayerVfxImage("PoisonFireInner", layer, impactSparkSprite, new Color(1.0f, 0.46f, 0.08f, 0.98f), centerLocal, new Vector2(168f, 168f));
            spawned.Add(outerToxicCloud.gameObject);
            spawned.Add(toxicRing.gameObject);
            spawned.Add(innerFireBlast.gameObject);
            standaloneVfxObjects.Add(outerToxicCloud.gameObject);
            standaloneVfxObjects.Add(toxicRing.gameObject);
            standaloneVfxObjects.Add(innerFireBlast.gameObject);

            const int sparkCount = 10;
            List<Image> sparks = new List<Image>(sparkCount);
            List<Vector2> dirs = new List<Vector2>(sparkCount);
            for (int i = 0; i < sparkCount; i++)
            {
                float ang = (i / (float)sparkCount) * Mathf.PI * 2f + 0.18f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Color col = (i % 2 == 0) ? new Color(0.30f, 0.98f, 0.38f, 1f) : new Color(1.0f, 0.48f, 0.10f, 1f);
                Image sp = CreateLayerVfxImage($"ReactionSpark_{i}", layer, orbSprite, col, centerLocal, new Vector2(20f, 20f));
                sparks.Add(sp);
                dirs.Add(dir);
                spawned.Add(sp.gameObject);
                standaloneVfxObjects.Add(sp.gameObject);
            }

            atmosphere?.PlayScreenShake(10f, 0.24f);
            atmosphere?.PlayImpactFlash(new Color(0.45f, 0.92f, 0.20f), 0.24f, 0.20f);

            const float duration = 0.32f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float inv = 1f - t;

                if (outerToxicCloud != null)
                {
                    float sc = Mathf.Lerp(0.42f, 1.95f, t);
                    outerToxicCloud.rectTransform.localScale = new Vector3(sc, sc, 1f);
                    outerToxicCloud.color = new Color(0.24f, 0.94f, 0.36f, inv * 0.80f);
                }
                if (toxicRing != null)
                {
                    float sc = Mathf.Lerp(0.45f, 2.05f, t);
                    toxicRing.rectTransform.localScale = new Vector3(sc, sc, 1f);
                    toxicRing.color = new Color(0.32f, 0.98f, 0.42f, inv * 0.92f);
                }
                if (innerFireBlast != null)
                {
                    float sc = Mathf.Lerp(0.48f, 1.68f, t);
                    innerFireBlast.rectTransform.localScale = new Vector3(sc, sc, 1f);
                    innerFireBlast.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 45f);
                    innerFireBlast.color = new Color(1.0f, Mathf.Lerp(0.75f, 0.32f, t), 0.08f, inv);
                }
                for (int i = 0; i < sparks.Count; i++)
                {
                    if (sparks[i] == null) continue;
                    sparks[i].rectTransform.anchoredPosition = centerLocal + dirs[i] * (t * 140f);
                    Color sc = sparks[i].color;
                    sc.a = inv;
                    sparks[i].color = sc;
                }
                yield return null;
            }

            CleanupSpawnedStandaloneList(spawned);
        }

        private IEnumerator PlayRootNailReactionCoroutine(Vector2 centerLocal)
        {
            RectTransform layer = animationLayer;
            if (layer == null) yield break;

            List<GameObject> spawned = new List<GameObject>(8);
            Image beamA = CreateLayerVfxImage("NailBeamCyan", layer, projectileSprite, new Color(0.22f, 0.96f, 1.0f, 1f), centerLocal, new Vector2(195f, 36f));
            beamA.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 36f);
            Image beamB = CreateLayerVfxImage("NailBeamGold", layer, projectileSprite, new Color(1.0f, 0.88f, 0.28f, 1f), centerLocal, new Vector2(195f, 32f));
            beamB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -36f);
            Image starFlash = CreateLayerVfxImage("NailCenterStar", layer, impactSparkSprite, new Color(0.80f, 0.98f, 1.0f, 1f), centerLocal, new Vector2(150f, 150f));
            Image pinRing = CreateLayerVfxImage("NailPinRing", layer, PedestalRingSprite, new Color(1.0f, 0.88f, 0.30f, 0.95f), centerLocal, new Vector2(150f, 80f));

            spawned.Add(beamA.gameObject);
            spawned.Add(beamB.gameObject);
            spawned.Add(starFlash.gameObject);
            spawned.Add(pinRing.gameObject);
            standaloneVfxObjects.Add(beamA.gameObject);
            standaloneVfxObjects.Add(beamB.gameObject);
            standaloneVfxObjects.Add(starFlash.gameObject);
            standaloneVfxObjects.Add(pinRing.gameObject);

            Vector2[] diagDirs =
            {
                new Vector2(0.81f, 0.59f),
                new Vector2(-0.81f, -0.59f),
                new Vector2(0.81f, -0.59f),
                new Vector2(-0.81f, 0.59f)
            };
            List<Image> needles = new List<Image>(4);
            for (int i = 0; i < diagDirs.Length; i++)
            {
                Color col = (i % 2 == 0) ? new Color(0.32f, 0.98f, 1.0f, 1f) : new Color(1.0f, 0.90f, 0.32f, 1f);
                Image nd = CreateLayerVfxImage($"NailSpark_{i}", layer, orbSprite, col, centerLocal, new Vector2(18f, 18f));
                needles.Add(nd);
                spawned.Add(nd.gameObject);
                standaloneVfxObjects.Add(nd.gameObject);
            }

            atmosphere?.PlayScreenShake(8f, 0.18f);
            atmosphere?.PlayImpactFlash(new Color(0.32f, 0.92f, 1.0f), 0.22f, 0.16f);

            const float duration = 0.26f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float inv = 1f - t;
                float lenScale = Mathf.Lerp(0.45f, 1.75f, t);
                float thinScale = Mathf.Lerp(1.20f, 0.28f, t);

                if (beamA != null)
                {
                    beamA.rectTransform.localScale = new Vector3(lenScale, thinScale, 1f);
                    beamA.color = new Color(0.22f, 0.96f, 1.0f, inv);
                }
                if (beamB != null)
                {
                    beamB.rectTransform.localScale = new Vector3(lenScale, thinScale, 1f);
                    beamB.color = new Color(1.0f, 0.88f, 0.28f, inv);
                }
                if (starFlash != null)
                {
                    float sc = Mathf.Lerp(0.55f, 1.48f, t);
                    starFlash.rectTransform.localScale = new Vector3(sc, sc, 1f);
                    starFlash.color = new Color(0.80f, 0.98f, 1.0f, inv);
                }
                if (pinRing != null)
                {
                    float rsc = Mathf.Lerp(1.35f, 0.55f, t);
                    pinRing.rectTransform.localScale = new Vector3(rsc, rsc, 1f);
                    pinRing.color = new Color(1.0f, 0.88f, 0.30f, inv);
                }
                for (int i = 0; i < needles.Count; i++)
                {
                    if (needles[i] == null) continue;
                    needles[i].rectTransform.anchoredPosition = centerLocal + diagDirs[i] * (t * 126f);
                    Color nc = needles[i].color;
                    nc.a = inv;
                    needles[i].color = nc;
                }
                yield return null;
            }

            CleanupSpawnedStandaloneList(spawned);
        }

        private void CleanupSpawnedStandaloneList(List<GameObject> spawned)
        {
            if (spawned == null) return;
            for (int i = 0; i < spawned.Count; i++)
            {
                GameObject go = spawned[i];
                if (go != null)
                {
                    standaloneVfxObjects.Remove(go);
                    Destroy(go);
                }
            }
            spawned.Clear();
        }

        public void PlaySupportAura(TacticalCombatUI.CombatCellSlot cell, Color pulseColor)
        {
            EnsureAssets();
            if (cell == null || animationLayer == null || PedestalRingSprite == null) return;
            RectTransform refRt = cell.PedestalDisc != null
                ? cell.PedestalDisc.rectTransform
                : (cell.PortraitImage != null ? cell.PortraitImage.rectTransform : cell.CellButton.GetComponent<RectTransform>());
            if (refRt == null) return;

            Vector2 centerLocal = WorldToLayerAnchoredPos(animationLayer, refRt.TransformPoint(refRt.rect.center));
            Image ringImg = CreateLayerVfxImage("SupportAuraVfx", animationLayer, PedestalRingSprite, pulseColor, centerLocal, new Vector2(175f, 50f));
            standaloneVfxObjects.Add(ringImg.gameObject);
            standaloneVfxCoroutines.Add(StartCoroutine(PlaySupportAuraCoroutine(ringImg)));
        }

        public void PlayHitReaction(TacticalCombatUI.CombatCellSlot cell, Color flashColor, Func<TacticalCombatUI.CombatCellSlot, Color> baseBgResolver, Func<TacticalCombatUI.CombatCellSlot, Color> basePortraitResolver)
        {
            if (cell == null) return;
            cell.HitFlashColor = flashColor;
            if (cell.HitReactionCoroutine != null)
            {
                StopCoroutine(cell.HitReactionCoroutine);
                cell.HitReactionCoroutine = null;
            }
            cell.HitReactionCoroutine = StartCoroutine(PlayHitReactionCoroutine(cell, baseBgResolver, basePortraitResolver));
        }

        public void PlayMeleeAttack(
            string attackerUnitId,
            TacticalCombatUI.CombatCellSlot attackerCell,
            TacticalCombatUI.CombatCellSlot targetCell,
            Color slashColor,
            bool doubleSlash,
            bool isHeavySlam,
            List<TacticalCombatUI.CombatCellSlot> secondaryCells = null)
        {
            EnsureAssets();
            if (attackerCell == null || targetCell == null || animationLayer == null) return;
            RectTransform standRt = attackerCell.StandRectTransform != null
                ? attackerCell.StandRectTransform
                : (attackerCell.PortraitImage != null ? attackerCell.PortraitImage.rectTransform : null);
            if (standRt == null) return;

            CleanupActiveAttackForUnit(attackerUnitId);
            CleanupActiveAttackForCell(attackerCell);

            ActiveAttackAnim anim = CaptureAnim(attackerUnitId, attackerCell, standRt);
            activeAttackAnims.Add(anim);
            anim.Coroutine = StartCoroutine(PlayMeleeSlashCoroutine(anim, targetCell, secondaryCells, slashColor, doubleSlash, isHeavySlam));
        }

        public void PlayRangedProjectile(
            string attackerUnitId,
            TacticalCombatUI.CombatCellSlot attackerCell,
            TacticalCombatUI.CombatCellSlot targetCell,
            Color projColor,
            bool useEnergyArrow,
            List<TacticalCombatUI.CombatCellSlot> extraTargetCells = null)
        {
            EnsureAssets();
            if (attackerCell == null || targetCell == null || animationLayer == null) return;
            RectTransform standRt = attackerCell.StandRectTransform != null
                ? attackerCell.StandRectTransform
                : (attackerCell.PortraitImage != null ? attackerCell.PortraitImage.rectTransform : null);
            if (standRt == null) return;

            CleanupActiveAttackForUnit(attackerUnitId);
            CleanupActiveAttackForCell(attackerCell);

            ActiveAttackAnim anim = CaptureAnim(attackerUnitId, attackerCell, standRt);
            activeAttackAnims.Add(anim);
            anim.Coroutine = StartCoroutine(PlayRangedCoroutine(anim, targetCell, extraTargetCells, projColor, useEnergyArrow));
        }

        public void PlayMageMeteor(
            string attackerUnitId,
            TacticalCombatUI.CombatCellSlot attackerCell,
            List<TacticalCombatUI.CombatCellSlot> targetCells,
            Color meteorColor)
        {
            EnsureAssets();
            if (attackerCell == null || targetCells == null || targetCells.Count == 0 || animationLayer == null) return;
            RectTransform standRt = attackerCell.StandRectTransform != null
                ? attackerCell.StandRectTransform
                : (attackerCell.PortraitImage != null ? attackerCell.PortraitImage.rectTransform : null);
            if (standRt == null) return;

            CleanupActiveAttackForUnit(attackerUnitId);
            CleanupActiveAttackForCell(attackerCell);

            ActiveAttackAnim anim = CaptureAnim(attackerUnitId, attackerCell, standRt);
            activeAttackAnims.Add(anim);
            anim.Coroutine = StartCoroutine(PlayMageMeteorCoroutine(anim, targetCells, meteorColor));
        }

        public void ResetCellMotionAndFlash(TacticalCombatUI.CombatCellSlot cell, Color baseBgColor)
        {
            if (cell == null) return;
            CleanupActiveAttackForCell(cell);
            if (cell.LungeCoroutine != null) { StopCoroutine(cell.LungeCoroutine); cell.LungeCoroutine = null; }
            if (cell.HitReactionCoroutine != null) { StopCoroutine(cell.HitReactionCoroutine); cell.HitReactionCoroutine = null; }
            if (cell.UnitVisualRoot != null && cell.HasCachedVisualPos)
            {
                cell.UnitVisualRoot.anchoredPosition = cell.DefaultVisualAnchoredPos;
            }
            if (cell.StandRectTransform != null) cell.StandRectTransform.localRotation = Quaternion.identity;
            if (cell.BackgroundImage != null) cell.BackgroundImage.color = baseBgColor;
            if (cell.PortraitImage != null) cell.PortraitImage.color = Color.white;
        }

        private ActiveAttackAnim CaptureAnim(string attackerId, TacticalCombatUI.CombatCellSlot attackerCell, RectTransform standRt)
        {
            return new ActiveAttackAnim
            {
                AttackerUnitId = attackerId,
                AttackerCell = attackerCell,
                StandRt = standRt,
                OriginalParent = standRt.parent,
                OriginalSiblingIndex = standRt.GetSiblingIndex(),
                OriginalAnchorMin = standRt.anchorMin,
                OriginalAnchorMax = standRt.anchorMax,
                OriginalOffsetMin = standRt.offsetMin,
                OriginalOffsetMax = standRt.offsetMax,
                OriginalAnchoredPos = standRt.anchoredPosition,
                OriginalPivot = standRt.pivot,
                OriginalLocalScale = attackerCell.BaseStandScale.sqrMagnitude > 0.001f ? attackerCell.BaseStandScale : standRt.localScale
            };
        }

        private void StopAndRestoreAttackAnimAt(int index)
        {
            if (index < 0 || index >= activeAttackAnims.Count) return;
            ActiveAttackAnim anim = activeAttackAnims[index];
            activeAttackAnims.RemoveAt(index);
            if (anim == null) return;
            if (anim.Coroutine != null) { StopCoroutine(anim.Coroutine); anim.Coroutine = null; }
            RestoreAnim(anim);
        }

        private void RestoreAnim(ActiveAttackAnim anim)
        {
            if (anim == null) return;
            for (int i = 0; i < anim.SpawnedVfxObjects.Count; i++)
            {
                if (anim.SpawnedVfxObjects[i] != null) Destroy(anim.SpawnedVfxObjects[i]);
            }
            anim.SpawnedVfxObjects.Clear();

            if (anim.StandRt != null && anim.OriginalParent != null)
            {
                anim.StandRt.SetParent(anim.OriginalParent, false);
                anim.StandRt.SetSiblingIndex(anim.OriginalSiblingIndex);
                anim.StandRt.pivot = anim.OriginalPivot;
                anim.StandRt.anchorMin = anim.OriginalAnchorMin;
                anim.StandRt.anchorMax = anim.OriginalAnchorMax;
                anim.StandRt.offsetMin = anim.OriginalOffsetMin;
                anim.StandRt.offsetMax = anim.OriginalOffsetMax;
                anim.StandRt.anchoredPosition = anim.OriginalAnchoredPos;
                anim.StandRt.localRotation = Quaternion.identity;
                anim.StandRt.localScale = anim.OriginalLocalScale;
            }
        }

        private IEnumerator PlayMeleeSlashCoroutine(
            ActiveAttackAnim anim,
            TacticalCombatUI.CombatCellSlot targetCell,
            List<TacticalCombatUI.CombatCellSlot> secondaryCells,
            Color slashColor,
            bool doubleSlash,
            bool isHeavySlam)
        {
            RectTransform standRt = anim.StandRt;
            RectTransform layer = animationLayer;
            if (standRt == null || layer == null || targetCell == null)
            {
                activeAttackAnims.Remove(anim);
                RestoreAnim(anim);
                yield break;
            }

            Vector2 cachedSize = standRt.rect.size;
            if (cachedSize.x < 40f || cachedSize.y < 40f) cachedSize = new Vector2(160f, 120f);
            Vector3 startWorldPos = standRt.position;
            RectTransform targetRefRt = targetCell.PortraitImage != null ? targetCell.PortraitImage.rectTransform : targetCell.CellButton.GetComponent<RectTransform>();
            Vector2 targetTorsoLocal = WorldToLayerAnchoredPos(layer, targetRefRt.TransformPoint(targetRefRt.rect.center));

            standRt.SetParent(layer, false);
            standRt.anchorMin = new Vector2(0.5f, 0.5f);
            standRt.anchorMax = new Vector2(0.5f, 0.5f);
            standRt.sizeDelta = cachedSize;
            standRt.SetAsLastSibling();
            standRt.position = startWorldPos;
            standRt.localScale = anim.OriginalLocalScale;

            Vector2 startLocal = standRt.anchoredPosition;
            float dir = anim.AttackerCell.IsPlayerSide ? 1f : -1f;
            Vector2 strikeSpot = new Vector2(targetTorsoLocal.x - dir * (isHeavySlam ? 80f : 65f), targetTorsoLocal.y);

            const float dashDur = 0.12f;
            float elapsed = 0f;
            while (elapsed < dashDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dashDur));
                standRt.anchoredPosition = Vector2.Lerp(startLocal, strikeSpot, u);
                yield return null;
            }

            Image primarySlash = CreateLayerVfxImage("SlashVfx", layer, slashArcSprite, slashColor, targetTorsoLocal, isHeavySlam ? new Vector2(195f, 195f) : new Vector2(155f, 155f));
            primarySlash.rectTransform.localScale = new Vector3(dir, 1f, 1f);
            anim.SpawnedVfxObjects.Add(primarySlash.gameObject);

            Image secondSlash = null;
            if (doubleSlash)
            {
                secondSlash = CreateLayerVfxImage("CrossSlashVfx", layer, slashArcSprite, slashColor, targetTorsoLocal + new Vector2(0f, 10f), new Vector2(145f, 145f));
                secondSlash.rectTransform.localScale = new Vector3(-dir, 1f, 1f);
                anim.SpawnedVfxObjects.Add(secondSlash.gameObject);
            }

            Image spark = CreateLayerVfxImage("ImpactSpark", layer, impactSparkSprite, Color.Lerp(slashColor, Color.white, 0.45f), targetTorsoLocal, new Vector2(142f, 142f));
            anim.SpawnedVfxObjects.Add(spark.gameObject);

            Image shockRing = CreateLayerVfxImage("ImpactShockRing", layer, PedestalRingSprite, new Color(slashColor.r, slashColor.g, slashColor.b, 0.85f), targetTorsoLocal, new Vector2(140f, 70f));
            anim.SpawnedVfxObjects.Add(shockRing.gameObject);

            // Secondary AoE / Blast target impact sparks
            List<Image> extraSparks = new List<Image>();
            if (secondaryCells != null)
            {
                for (int i = 0; i < secondaryCells.Count; i++)
                {
                    TacticalCombatUI.CombatCellSlot sc = secondaryCells[i];
                    if (sc == null || sc == targetCell) continue;
                    RectTransform scRt = sc.PortraitImage != null ? sc.PortraitImage.rectTransform : sc.CellButton.GetComponent<RectTransform>();
                    if (scRt == null) continue;
                    Vector2 scLocal = WorldToLayerAnchoredPos(layer, scRt.TransformPoint(scRt.rect.center));
                    Image exSpark = CreateLayerVfxImage("BlastWave", layer, impactSparkSprite, slashColor, scLocal, new Vector2(124f, 124f));
                    anim.SpawnedVfxObjects.Add(exSpark.gameObject);
                    extraSparks.Add(exSpark);
                }
            }

            // Radial flying sparks
            const int sparkCount = 6;
            List<Image> flyingSparks = new List<Image>(sparkCount);
            List<Vector2> sparkDirs = new List<Vector2>(sparkCount);
            for (int s = 0; s < sparkCount; s++)
            {
                float ang = (s / (float)sparkCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.25f, 0.25f);
                Vector2 sDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Image sp = CreateLayerVfxImage($"FlySpark_{s}", layer, orbSprite, Color.Lerp(slashColor, Color.white, 0.6f), targetTorsoLocal, new Vector2(18f, 18f));
                anim.SpawnedVfxObjects.Add(sp.gameObject);
                flyingSparks.Add(sp);
                sparkDirs.Add(sDir);
            }

            if (isHeavySlam || doubleSlash || extraSparks.Count > 0)
            {
                atmosphere?.PlayScreenShake(isHeavySlam ? 11f : 6.5f, isHeavySlam ? 0.22f : 0.14f);
                if (isHeavySlam) atmosphere?.PlayImpactFlash(slashColor, 0.22f, 0.18f);
            }

            const float slashDur = 0.18f;
            elapsed = 0f;
            while (elapsed < slashDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / slashDur);
                primarySlash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(45f * dir, -48f * dir, t));
                Color c = slashColor; c.a = 1f - t;
                primarySlash.color = c;
                if (secondSlash != null)
                {
                    secondSlash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-38f * dir, 42f * dir, t));
                    secondSlash.color = c;
                }
                spark.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.50f, t);
                spark.color = c;
                shockRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.65f, t);
                shockRing.color = new Color(slashColor.r, slashColor.g, slashColor.b, (1f - t) * 0.75f);

                for (int i = 0; i < extraSparks.Count; i++)
                {
                    if (extraSparks[i] == null) continue;
                    extraSparks[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.35f, t);
                    extraSparks[i].color = new Color(slashColor.r, slashColor.g, slashColor.b, (1f - t) * 0.90f);
                }

                for (int s = 0; s < flyingSparks.Count; s++)
                {
                    flyingSparks[s].rectTransform.anchoredPosition = targetTorsoLocal + sparkDirs[s] * (t * (isHeavySlam ? 115f : 85f));
                    flyingSparks[s].color = new Color(1f, 0.9f, 0.7f, 1f - t);
                }
                yield return null;
            }

            for (int i = anim.SpawnedVfxObjects.Count - 1; i >= 0; i--)
            {
                if (anim.SpawnedVfxObjects[i] != null) Destroy(anim.SpawnedVfxObjects[i]);
            }
            anim.SpawnedVfxObjects.Clear();

            const float returnDur = 0.12f;
            elapsed = 0f;
            while (elapsed < returnDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / returnDur));
                standRt.anchoredPosition = Vector2.Lerp(strikeSpot, startLocal, u);
                yield return null;
            }

            activeAttackAnims.Remove(anim);
            RestoreAnim(anim);
        }

        private IEnumerator PlayRangedCoroutine(
            ActiveAttackAnim anim,
            TacticalCombatUI.CombatCellSlot targetCell,
            List<TacticalCombatUI.CombatCellSlot> extraTargetCells,
            Color projColor,
            bool useEnergyArrow)
        {
            RectTransform standRt = anim.StandRt;
            RectTransform layer = animationLayer;
            if (standRt == null || layer == null || targetCell == null)
            {
                activeAttackAnims.Remove(anim);
                RestoreAnim(anim);
                yield break;
            }

            Vector2 originLocal = WorldToLayerAnchoredPos(layer, standRt.TransformPoint(standRt.rect.center));
            RectTransform targetRefRt = targetCell.PortraitImage != null ? targetCell.PortraitImage.rectTransform : targetCell.CellButton.GetComponent<RectTransform>();
            Vector2 primaryLocal = WorldToLayerAnchoredPos(layer, targetRefRt.TransformPoint(targetRefRt.rect.center));

            List<Vector2> impactPoints = new List<Vector2> { primaryLocal };
            Vector2 destLocal = primaryLocal;
            float maxDistSq = (primaryLocal - originLocal).sqrMagnitude;

            if (extraTargetCells != null)
            {
                for (int i = 0; i < extraTargetCells.Count; i++)
                {
                    TacticalCombatUI.CombatCellSlot ec = extraTargetCells[i];
                    if (ec == null || ec == targetCell) continue;
                    RectTransform ecRt = ec.PortraitImage != null ? ec.PortraitImage.rectTransform : ec.CellButton.GetComponent<RectTransform>();
                    if (ecRt == null) continue;
                    Vector2 pt = WorldToLayerAnchoredPos(layer, ecRt.TransformPoint(ecRt.rect.center));
                    impactPoints.Add(pt);
                    float dSq = (pt - originLocal).sqrMagnitude;
                    if (dSq > maxDistSq)
                    {
                        maxDistSq = dSq;
                        destLocal = pt;
                    }
                }
            }

            Vector2 delta = destLocal - originLocal;
            float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            Image bolt = CreateLayerVfxImage("ProjectileVfx", layer, useEnergyArrow ? projectileSprite : orbSprite, projColor, originLocal,
                useEnergyArrow ? new Vector2(108f, 34f) : new Vector2(62f, 62f));
            bolt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            anim.SpawnedVfxObjects.Add(bolt.gameObject);

            Image trailA = CreateLayerVfxImage("ProjectileTrailA", layer, orbSprite, new Color(projColor.r, projColor.g, projColor.b, 0.55f), originLocal, new Vector2(40f, 40f));
            Image trailB = CreateLayerVfxImage("ProjectileTrailB", layer, orbSprite, new Color(projColor.r, projColor.g, projColor.b, 0.30f), originLocal, new Vector2(28f, 28f));
            anim.SpawnedVfxObjects.Add(trailA.gameObject);
            anim.SpawnedVfxObjects.Add(trailB.gameObject);

            const float flightDur = 0.16f;
            float elapsed = 0f;
            while (elapsed < flightDur)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / flightDur);
                bolt.rectTransform.anchoredPosition = Vector2.Lerp(originLocal, destLocal, p);
                trailA.rectTransform.anchoredPosition = Vector2.Lerp(originLocal, destLocal, Mathf.Max(0f, p - 0.12f));
                trailB.rectTransform.anchoredPosition = Vector2.Lerp(originLocal, destLocal, Mathf.Max(0f, p - 0.24f));
                yield return null;
            }

            Destroy(bolt.gameObject);
            Destroy(trailA.gameObject);
            Destroy(trailB.gameObject);
            anim.SpawnedVfxObjects.Clear();

            if (!useEnergyArrow || impactPoints.Count > 1)
            {
                atmosphere?.PlayScreenShake(6f, 0.15f);
            }

            List<Image> bursts = new List<Image>(impactPoints.Count);
            List<Image> rings = new List<Image>(impactPoints.Count);
            for (int i = 0; i < impactPoints.Count; i++)
            {
                Image burst = CreateLayerVfxImage("RangedBurst", layer, impactSparkSprite, Color.Lerp(projColor, Color.white, 0.4f), impactPoints[i], new Vector2(140f, 140f));
                Image burstRing = CreateLayerVfxImage("RangedRing", layer, PedestalRingSprite, new Color(projColor.r, projColor.g, projColor.b, 0.8f), impactPoints[i], new Vector2(130f, 65f));
                anim.SpawnedVfxObjects.Add(burst.gameObject);
                anim.SpawnedVfxObjects.Add(burstRing.gameObject);
                bursts.Add(burst);
                rings.Add(burstRing);
            }

            const float burstDur = 0.17f;
            elapsed = 0f;
            while (elapsed < burstDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / burstDur);
                Color c = projColor; c.a = 1f - t;
                Color rc = new Color(projColor.r, projColor.g, projColor.b, (1f - t) * 0.7f);
                for (int i = 0; i < bursts.Count; i++)
                {
                    bursts[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.45f, t);
                    bursts[i].color = c;
                    rings[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.60f, t);
                    rings[i].color = rc;
                }
                yield return null;
            }

            activeAttackAnims.Remove(anim);
            RestoreAnim(anim);
        }

        private IEnumerator PlayMageMeteorCoroutine(
            ActiveAttackAnim anim,
            List<TacticalCombatUI.CombatCellSlot> targetCells,
            Color meteorColor)
        {
            RectTransform layer = animationLayer;
            if (layer == null || targetCells == null || targetCells.Count == 0)
            {
                activeAttackAnims.Remove(anim);
                RestoreAnim(anim);
                yield break;
            }

            List<Vector2> targetLocals = new List<Vector2>(targetCells.Count);
            List<Image> meteors = new List<Image>(targetCells.Count);
            List<Image> tails = new List<Image>(targetCells.Count);

            for (int i = 0; i < targetCells.Count; i++)
            {
                TacticalCombatUI.CombatCellSlot cell = targetCells[i];
                if (cell == null) continue;
                RectTransform cellRefRt = cell.PortraitImage != null ? cell.PortraitImage.rectTransform : cell.CellButton.GetComponent<RectTransform>();
                if (cellRefRt == null) continue;

                Vector2 dst = WorldToLayerAnchoredPos(layer, cellRefRt.TransformPoint(cellRefRt.rect.center));
                Vector2 src = dst + new Vector2(-135f, 250f);
                targetLocals.Add(dst);

                Image tail = CreateLayerVfxImage("MeteorTail", layer, orbSprite, new Color(meteorColor.r, meteorColor.g, meteorColor.b, 0.55f), src, new Vector2(46f, 46f));
                Image meteor = CreateLayerVfxImage("MeteorOrb", layer, orbSprite, Color.Lerp(meteorColor, Color.yellow, 0.25f), src, new Vector2(70f, 70f));
                anim.SpawnedVfxObjects.Add(tail.gameObject);
                anim.SpawnedVfxObjects.Add(meteor.gameObject);
                tails.Add(tail);
                meteors.Add(meteor);
            }

            if (meteors.Count == 0)
            {
                activeAttackAnims.Remove(anim);
                RestoreAnim(anim);
                yield break;
            }

            Vector2 originPos = anim.OriginalAnchoredPos;
            const float dropDur = 0.22f;
            float elapsed = 0f;
            while (elapsed < dropDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dropDur);
                float lift = Mathf.Sin(t * Mathf.PI) * 10f;
                if (anim.StandRt != null) anim.StandRt.anchoredPosition = originPos + new Vector2(0f, lift);

                float accel = t * t;
                float tailAccel = Mathf.Max(0f, t - 0.14f);
                tailAccel *= tailAccel;
                for (int i = 0; i < meteors.Count; i++)
                {
                    Vector2 dst = targetLocals[i];
                    Vector2 src = dst + new Vector2(-135f, 250f);
                    if (meteors[i] != null) meteors[i].rectTransform.anchoredPosition = Vector2.Lerp(src, dst, accel);
                    if (tails[i] != null) tails[i].rectTransform.anchoredPosition = Vector2.Lerp(src, dst, tailAccel);
                }
                yield return null;
            }

            if (anim.StandRt != null) anim.StandRt.anchoredPosition = originPos;

            for (int i = anim.SpawnedVfxObjects.Count - 1; i >= 0; i--)
            {
                if (anim.SpawnedVfxObjects[i] != null) Destroy(anim.SpawnedVfxObjects[i]);
            }
            anim.SpawnedVfxObjects.Clear();

            atmosphere?.PlayScreenShake(9f, 0.22f);
            atmosphere?.PlayImpactFlash(meteorColor, 0.24f, 0.20f);

            List<Image> blasts = new List<Image>(targetLocals.Count);
            List<Image> rings = new List<Image>(targetLocals.Count);
            for (int i = 0; i < targetLocals.Count; i++)
            {
                Image b = CreateLayerVfxImage("MeteorBlast", layer, impactSparkSprite, Color.Lerp(meteorColor, Color.yellow, 0.3f), targetLocals[i], new Vector2(142f, 142f));
                Image r = CreateLayerVfxImage("MeteorShockRing", layer, PedestalRingSprite, new Color(meteorColor.r, meteorColor.g, meteorColor.b, 0.85f), targetLocals[i], new Vector2(145f, 70f));
                anim.SpawnedVfxObjects.Add(b.gameObject);
                anim.SpawnedVfxObjects.Add(r.gameObject);
                blasts.Add(b);
                rings.Add(r);
            }

            const float blastDur = 0.18f;
            elapsed = 0f;
            while (elapsed < blastDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / blastDur);
                float sc = Mathf.Lerp(0.45f, 1.48f, t);
                float ringSc = Mathf.Lerp(0.50f, 1.65f, t);
                for (int i = 0; i < blasts.Count; i++)
                {
                    if (blasts[i] != null)
                    {
                        blasts[i].rectTransform.localScale = new Vector3(sc, sc, 1f);
                        Color c = blasts[i].color;
                        c.a = 1f - t;
                        blasts[i].color = c;
                    }
                    if (rings[i] != null)
                    {
                        rings[i].rectTransform.localScale = new Vector3(ringSc, ringSc, 1f);
                        Color rc = rings[i].color;
                        rc.a = (1f - t) * 0.78f;
                        rings[i].color = rc;
                    }
                }
                yield return null;
            }

            activeAttackAnims.Remove(anim);
            RestoreAnim(anim);
        }

        private IEnumerator PlaySupportAuraCoroutine(Image ringImg)
        {
            const float dur = 0.30f;
            float elapsed = 0f;
            while (elapsed < dur && ringImg != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                ringImg.rectTransform.localScale = new Vector3(Mathf.Lerp(0.85f, 1.28f, t), Mathf.Lerp(0.85f, 1.40f, t), 1f);
                Color c = ringImg.color; c.a = 1f - t;
                ringImg.color = c;
                yield return null;
            }
            if (ringImg != null)
            {
                standaloneVfxObjects.Remove(ringImg.gameObject);
                Destroy(ringImg.gameObject);
            }
        }

        private IEnumerator PlayHitReactionCoroutine(
            TacticalCombatUI.CombatCellSlot cell,
            Func<TacticalCombatUI.CombatCellSlot, Color> baseBgResolver,
            Func<TacticalCombatUI.CombatCellSlot, Color> basePortraitResolver)
        {
            const float duration = 0.20f;
            float elapsed = 0f;
            Vector2 origin = cell.UnitVisualRoot != null && cell.HasCachedVisualPos ? cell.DefaultVisualAnchoredPos : Vector2.zero;

            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float falloff = 1f - t;
                Color flash = cell.HitFlashColor;
                if (cell.UnitVisualRoot != null && cell.LungeCoroutine == null)
                {
                    float shakeX = Mathf.Sin(t * Mathf.PI * 6f) * 10f * falloff;
                    cell.UnitVisualRoot.anchoredPosition = origin + new Vector2(shakeX, 0f);
                }
                if (cell.BackgroundImage != null && baseBgResolver != null)
                {
                    cell.BackgroundImage.color = Color.Lerp(baseBgResolver(cell), flash, 0.55f * falloff);
                }
                if (cell.PortraitImage != null && basePortraitResolver != null)
                {
                    cell.PortraitImage.color = Color.Lerp(basePortraitResolver(cell), flash, 0.85f * falloff);
                }
                yield return null;
                elapsed += Time.deltaTime;
            }

            if (cell.UnitVisualRoot != null && cell.LungeCoroutine == null) cell.UnitVisualRoot.anchoredPosition = origin;
            if (cell.BackgroundImage != null && baseBgResolver != null) cell.BackgroundImage.color = baseBgResolver(cell);
            if (cell.PortraitImage != null && basePortraitResolver != null) cell.PortraitImage.color = basePortraitResolver(cell);
            cell.HitReactionCoroutine = null;
        }

        private static Image CreateLayerVfxImage(string name, RectTransform layer, Sprite sprite, Color color, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(layer, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchoredPos;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Vector2 WorldToLayerAnchoredPos(RectTransform layer, Vector3 worldPos)
        {
            if (layer == null) return Vector2.zero;
            Vector3 local = layer.InverseTransformPoint(worldPos);
            return new Vector2(local.x, local.y);
        }

        private Sprite RegisterRuntimeSprite(Texture2D tex)
        {
            if (tex == null) return null;
            runtimeTextures.Add(tex);
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            if (sp != null) runtimeSprites.Add(sp);
            return sp;
        }

        private Sprite CreateGroundShadowSprite()
        {
            const int width = 128;
            const int height = 64;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    pixels[y * width + x] = new Color(0f, 0f, 0f, Mathf.Pow(Mathf.Clamp01(1f - dist), 1.8f) * 0.72f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreatePedestalDiscSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float fill = d < 0.85f ? 0.34f * (1f - d * 0.35f) : 0f;
                    float rim = d <= 1.0f ? Mathf.Clamp01(1f - Mathf.Abs(d - 0.89f) / 0.11f) * 0.92f : 0f;
                    pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Max(fill, rim));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreatePedestalRingSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = (d >= 0.70f && d <= 1.0f) ? Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.15f), 1.2f) : 0f;
                    pixels[y * width + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateSlashArcSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float dOuter = Mathf.Sqrt(nx * nx + ny * ny);
                    float dInner = Mathf.Sqrt((nx + 0.28f) * (nx + 0.28f) + (ny - 0.28f) * (ny - 0.28f));
                    float mask = (dOuter <= 0.96f && dInner >= 0.72f)
                        ? Mathf.Pow(Mathf.Clamp01((0.96f - dOuter) / 0.16f) * Mathf.Clamp01((dInner - 0.72f) / 0.22f), 0.75f)
                        : 0f;
                    pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(mask * 1.35f));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateImpactSparkSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Exp(-d * 4.2f), Mathf.Exp(-Mathf.Abs(ny) * 14f) * Mathf.Clamp01(1f - Mathf.Abs(nx))));
                    pixels[y * width + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateProjectileBoltSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float taper = nx > 0.30f ? Mathf.Clamp01((1f - nx) / 0.70f) : Mathf.Clamp01((nx + 1f) / 1.30f);
                    float radial = Mathf.Abs(ny) / Mathf.Max(0.06f, taper * 0.68f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, radial < 1f ? Mathf.Pow(1f - radial, 1.3f) * taper : 0f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateGlowingOrbSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 1.35f));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateVerticalPillarSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                float verticalFade = Mathf.Sin(Mathf.Clamp01(v) * Mathf.PI);
                float baseBoost = Mathf.Exp(-v * 2.8f) * 0.45f;
                for (int x = 0; x < width; x++)
                {
                    float nx = Mathf.Abs((x - halfW) / halfW);
                    float horiz = Mathf.Pow(Mathf.Clamp01(1f - nx), 1.6f);
                    float core = Mathf.Exp(-nx * nx * 12f) * 0.55f;
                    float alpha = Mathf.Clamp01((horiz * 0.85f + core) * Mathf.Clamp01(verticalFade + baseBoost));
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private void OnDestroy()
        {
            CleanupAllAnimations();
            for (int i = 0; i < runtimeSprites.Count; i++)
            {
                if (runtimeSprites[i] != null) Destroy(runtimeSprites[i]);
            }
            runtimeSprites.Clear();
            for (int i = 0; i < runtimeTextures.Count; i++)
            {
                if (runtimeTextures[i] != null) Destroy(runtimeTextures[i]);
            }
            runtimeTextures.Clear();
        }
    }
}
