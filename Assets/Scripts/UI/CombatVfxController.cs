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

        private readonly List<Texture2D> runtimeTextures = new List<Texture2D>();
        private readonly List<Sprite> runtimeSprites = new List<Sprite>();
        private readonly List<ActiveAttackAnim> activeAttackAnims = new List<ActiveAttackAnim>();
        private readonly List<Coroutine> standaloneVfxCoroutines = new List<Coroutine>();
        private readonly List<GameObject> standaloneVfxObjects = new List<GameObject>();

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

        public void PlayMeleeAttack(string attackerUnitId, TacticalCombatUI.CombatCellSlot attackerCell, TacticalCombatUI.CombatCellSlot targetCell, Color slashColor, bool doubleSlash, bool isHeavySlam)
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
            anim.Coroutine = StartCoroutine(PlayMeleeSlashCoroutine(anim, targetCell, slashColor, doubleSlash, isHeavySlam));
        }

        public void PlayRangedProjectile(string attackerUnitId, TacticalCombatUI.CombatCellSlot attackerCell, TacticalCombatUI.CombatCellSlot targetCell, Color projColor, bool useEnergyArrow)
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
            anim.Coroutine = StartCoroutine(PlayRangedCoroutine(anim, targetCell, projColor, useEnergyArrow));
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

        private IEnumerator PlayMeleeSlashCoroutine(ActiveAttackAnim anim, TacticalCombatUI.CombatCellSlot targetCell, Color slashColor, bool doubleSlash, bool isHeavySlam)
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

            if (isHeavySlam || doubleSlash)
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

        private IEnumerator PlayRangedCoroutine(ActiveAttackAnim anim, TacticalCombatUI.CombatCellSlot targetCell, Color projColor, bool useEnergyArrow)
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
            Vector2 destLocal = WorldToLayerAnchoredPos(layer, targetRefRt.TransformPoint(targetRefRt.rect.center));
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

            if (!useEnergyArrow)
            {
                atmosphere?.PlayScreenShake(6f, 0.15f);
            }

            Image burst = CreateLayerVfxImage("RangedBurst", layer, impactSparkSprite, Color.Lerp(projColor, Color.white, 0.4f), destLocal, new Vector2(140f, 140f));
            Image burstRing = CreateLayerVfxImage("RangedRing", layer, PedestalRingSprite, new Color(projColor.r, projColor.g, projColor.b, 0.8f), destLocal, new Vector2(130f, 65f));
            anim.SpawnedVfxObjects.Add(burst.gameObject);
            anim.SpawnedVfxObjects.Add(burstRing.gameObject);

            const float burstDur = 0.17f;
            elapsed = 0f;
            while (elapsed < burstDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / burstDur);
                burst.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.45f, t);
                burstRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.60f, t);
                Color c = projColor; c.a = 1f - t;
                burst.color = c;
                burstRing.color = new Color(projColor.r, projColor.g, projColor.b, (1f - t) * 0.7f);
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
