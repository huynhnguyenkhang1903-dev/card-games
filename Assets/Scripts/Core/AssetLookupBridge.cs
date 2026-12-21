using System;
using System.Collections.Generic;
using Aurelia.Core;
using UnityEngine;

namespace Aurelia.UnityClient
{
    /// <summary>
    /// Cầu nối tra cứu Sprite / CharacterStats / CardData / EnemyStats theo ID trên toàn bộ các Scene
    /// để chế độ Campaign mới, Cờ Thế và Online PvP luôn tìm đúng hình ảnh nhân vật và thẻ bài.
    /// </summary>
    public static class AssetLookupBridge
    {
        private static readonly Dictionary<string, CharacterStats> heroMap = new Dictionary<string, CharacterStats>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, EnemyStats> enemyMap = new Dictionary<string, EnemyStats>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, CardData> cardMap = new Dictionary<string, CardData>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> warnedMissingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static bool triedResourcesHeroScan;
        private static bool triedResourcesEnemyScan;
        private static bool triedResourcesCardScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            heroMap.Clear();
            enemyMap.Clear();
            cardMap.Clear();
            warnedMissingKeys.Clear();
            triedResourcesHeroScan = false;
            triedResourcesEnemyScan = false;
            triedResourcesCardScan = false;
        }

        public static void RegisterHeroes(IEnumerable<CharacterStats> heroes)
        {
            if (heroes == null) return;
            foreach (CharacterStats h in heroes)
            {
                if (h == null) continue;
                if (!string.IsNullOrEmpty(h.CharacterID)) heroMap[h.CharacterID] = h;
                if (h.Cards != null)
                {
                    RegisterCards(h.Cards);
                }
            }
        }

        public static void RegisterEnemies(IEnumerable<EnemyStats> enemies)
        {
            if (enemies == null) return;
            foreach (EnemyStats e in enemies)
            {
                if (e == null) continue;
                if (!string.IsNullOrEmpty(e.EnemyID)) enemyMap[e.EnemyID] = e;
            }
        }

        public static void RegisterCards(IEnumerable<CardData> cards)
        {
            if (cards == null) return;
            foreach (CardData c in cards)
            {
                if (c != null && !string.IsNullOrEmpty(c.CardID))
                {
                    cardMap[c.CardID] = c;
                }
            }
        }

        public static CharacterStats GetHero(string heroId)
        {
            if (string.IsNullOrEmpty(heroId)) return null;
            if (heroMap.TryGetValue(heroId, out CharacterStats h) && h != null) return h;

            ScanLoadedHeroes();
            if (heroMap.TryGetValue(heroId, out h) && h != null) return h;

            if (!triedResourcesHeroScan)
            {
                triedResourcesHeroScan = true;
                RegisterHeroes(Resources.LoadAll<CharacterStats>(string.Empty));
#if UNITY_EDITOR
                ScanEditorAssets<CharacterStats>("t:CharacterStats", RegisterHeroes);
#endif
            }

            if (heroMap.TryGetValue(heroId, out h) && h != null) return h;
            WarnOnce($"HERO:{heroId}", $"[AssetLookupBridge] Không tìm thấy CharacterStats '{heroId}'. Hãy đảm bảo đã đăng ký tướng từ MainMenu/Prep hoặc đặt trong Resources.");
            return null;
        }

        public static EnemyStats GetEnemy(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) return null;
            if (enemyMap.TryGetValue(enemyId, out EnemyStats e) && e != null) return e;

            ScanLoadedEnemies();
            if (enemyMap.TryGetValue(enemyId, out e) && e != null) return e;

            if (!triedResourcesEnemyScan)
            {
                triedResourcesEnemyScan = true;
                RegisterEnemies(Resources.LoadAll<EnemyStats>(string.Empty));
#if UNITY_EDITOR
                ScanEditorAssets<EnemyStats>("t:EnemyStats", RegisterEnemies);
#endif
            }

            if (enemyMap.TryGetValue(enemyId, out e) && e != null) return e;
            WarnOnce($"ENEMY:{enemyId}", $"[AssetLookupBridge] Không tìm thấy EnemyStats '{enemyId}'.");
            return null;
        }

        public static CardData GetCardAsset(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return null;
            if (cardMap.TryGetValue(cardId, out CardData c) && c != null) return c;

            ScanLoadedCards();
            if (cardMap.TryGetValue(cardId, out c) && c != null) return c;

            if (!triedResourcesCardScan)
            {
                triedResourcesCardScan = true;
                RegisterCards(Resources.LoadAll<CardData>(string.Empty));
#if UNITY_EDITOR
                ScanEditorAssets<CardData>("t:CardData", RegisterCards);
#endif
            }

            if (cardMap.TryGetValue(cardId, out c) && c != null) return c;
            WarnOnce($"CARD:{cardId}", $"[AssetLookupBridge] Không tìm thấy CardData '{cardId}' (thẻ sẽ dùng mô tả từ GameCatalog mà không có CardArtwork).");
            return null;
        }

        /// <summary>
        /// Tra cứu Sprite ảnh thẻ bài an toàn ở runtime (không dùng UnityEditor.AssetDatabase).
        /// Ưu tiên CardData.CardArtwork của chính cardId; dự phòng từ các CardData đã nạp sẵn cho 3 thẻ GoblinKingAlly.
        /// </summary>
        public static Sprite ResolveCardArtwork(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return null;

            if (cardMap.TryGetValue(cardId, out CardData cached) && cached != null && cached.CardArtwork != null)
            {
                return cached.CardArtwork;
            }

            string fallbackCardId = ResolveFallbackArtworkCardId(cardId);
            if (string.IsNullOrEmpty(fallbackCardId))
            {
                CardData direct = GetCardAsset(cardId);
                return direct != null ? direct.CardArtwork : null;
            }

            CardData fallbackCard = GetCardAsset(fallbackCardId);
            if (fallbackCard != null && fallbackCard.CardArtwork != null)
            {
                return fallbackCard.CardArtwork;
            }

            // Dự phòng cuối cùng nếu vào thẳng CombatScene mà MagmaGolem chưa được nạp
            CardData emergency = GetCardAsset("CARD_TACTICAL_ATTACK_UP")
                ?? GetCardAsset("CARD_PALADIN_BASIC")
                ?? GetCardAsset("CARD_TACTICAL_SHIELD");
            return emergency != null ? emergency.CardArtwork : null;
        }

        private static string ResolveFallbackArtworkCardId(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return null;
            string upper = cardId.ToUpperInvariant();
            switch (upper)
            {
                // GoblinKingAlly / ShadowKragthar
                case "CARD_GOBLINKING_BASIC": return "CARD_GOLEM_BASIC";
                case "CARD_GOBLINKING_SKILL": return "CARD_TACTICAL_ATTACK_UP";
                case "CARD_GOBLINKING_ULT": return "CARD_GOLEM_ULT";

                // ShadowAshGuard
                case "CARD_SHADOW_GUARD_BASIC": return "CARD_GOLEM_BASIC";
                case "CARD_SHADOW_GUARD_SKILL": return "CARD_PALADIN_SKILL";
                case "CARD_SHADOW_GUARD_ULT": return "CARD_GOLEM_ULT";

                // ShadowAshScout
                case "CARD_SHADOW_SCOUT_BASIC": return "CARD_ASSASSIN_BASIC";
                case "CARD_SHADOW_SCOUT_SKILL": return "CARD_ASSASSIN_SKILL";
                case "CARD_SHADOW_SCOUT_ULT": return "CARD_ASSASSIN_ULT";

                // ShadowAshShaman
                case "CARD_SHADOW_SHAMAN_BASIC": return "CARD_MAGE_BASIC";
                case "CARD_SHADOW_SHAMAN_SKILL": return "CARD_MAGE_SKILL";
                case "CARD_SHADOW_SHAMAN_ULT": return "CARD_MAGE_ULT";

                // ShadowEclipseLord
                case "CARD_SHADOW_ECLIPSE_BASIC": return "CARD_MAGE_BASIC";
                case "CARD_SHADOW_ECLIPSE_SKILL": return "CARD_SNIPER_ULT";
                case "CARD_SHADOW_ECLIPSE_ULT": return "CARD_MAGE_ULT";

                // Shadow Faction 4 Tactical Cards
                case "CARD_SHADOW_CURSE": return "CARD_ASSASSIN_SKILL";
                case "CARD_SHADOW_FRENZY": return "CARD_TACTICAL_ATTACK_UP";
                case "CARD_SHADOW_PLAGUE": return "CARD_MAGE_SKILL";
                case "CARD_SHADOW_SIPHON": return "CARD_TACTICAL_HEAL";

                default: return null;
            }
        }

        private static void ScanLoadedHeroes()
        {
            CharacterStats[] loaded = Resources.FindObjectsOfTypeAll<CharacterStats>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && !string.IsNullOrEmpty(loaded[i].CharacterID))
                {
                    heroMap[loaded[i].CharacterID] = loaded[i];
                    if (loaded[i].Cards != null) RegisterCards(loaded[i].Cards);
                }
            }
        }

        private static void ScanLoadedEnemies()
        {
            EnemyStats[] loaded = Resources.FindObjectsOfTypeAll<EnemyStats>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && !string.IsNullOrEmpty(loaded[i].EnemyID))
                {
                    enemyMap[loaded[i].EnemyID] = loaded[i];
                }
            }
        }

        private static void ScanLoadedCards()
        {
            CardData[] loaded = Resources.FindObjectsOfTypeAll<CardData>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && !string.IsNullOrEmpty(loaded[i].CardID))
                {
                    cardMap[loaded[i].CardID] = loaded[i];
                }
            }
        }

#if UNITY_EDITOR
        private static void ScanEditorAssets<T>(string filter, Action<IEnumerable<T>> registerAction) where T : UnityEngine.Object
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets(filter);
            if (guids == null || guids.Length == 0) return;
            List<T> found = new List<T>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                T asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) found.Add(asset);
            }
            if (found.Count > 0) registerAction(found);
        }
#endif

        private static void WarnOnce(string key, string message)
        {
            if (warnedMissingKeys.Add(key))
            {
                Debug.LogWarning(message);
            }
        }

        public static Sprite ResolveUnitSprite(string templateId, bool isBoss)
        {
            if (string.IsNullOrEmpty(templateId))
            {
                EnemyStats fb = GetEnemy(isBoss ? "BOSS_GOBLIN_KING" : "ENEMY_GOBLIN");
                return fb != null ? (fb.FullBody != null ? fb.FullBody : fb.Portrait) : null;
            }

            if (string.Equals(templateId, "GoblinKingAlly", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ShadowKragthar", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "GoblinKing", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "BOSS_GOBLIN_KING", StringComparison.OrdinalIgnoreCase))
            {
                EnemyStats king = GetEnemy("BOSS_GOBLIN_KING");
                if (king != null) return king.FullBody != null ? king.FullBody : king.Portrait;
            }

            if (string.Equals(templateId, "Goblin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ShadowAshGuard", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ShadowAshScout", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ShadowAshShaman", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ENEMY_GOBLIN", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ENEMY_GOBLIN_GUARD", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ENEMY_GOBLIN_SHAMAN", StringComparison.OrdinalIgnoreCase))
            {
                EnemyStats gob = GetEnemy("ENEMY_GOBLIN");
                if (gob != null) return gob.FullBody != null ? gob.FullBody : gob.Portrait;
            }

            if (string.Equals(templateId, "ENEMY_SUN_KNIGHT", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "BOSS_SOLARIUS", StringComparison.OrdinalIgnoreCase))
            {
                CharacterStats paladin = GetHero("Paladin");
                if (paladin != null) return paladin.FullBody != null ? paladin.FullBody : paladin.Portrait;
            }

            if (string.Equals(templateId, "BOSS_HUNGRY_SUN", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ShadowEclipseLord", StringComparison.OrdinalIgnoreCase))
            {
                CharacterStats mage = GetHero("Mage");
                if (mage != null) return mage.FullBody != null ? mage.FullBody : mage.Portrait;
            }

            CharacterStats hero = GetHero(templateId);
            if (hero != null)
            {
                return hero.FullBody != null ? hero.FullBody : hero.Portrait;
            }

            EnemyStats enemy = GetEnemy(templateId);
            if (enemy != null)
            {
                return enemy.FullBody != null ? enemy.FullBody : enemy.Portrait;
            }

            EnemyStats fallback = GetEnemy(isBoss ? "BOSS_GOBLIN_KING" : "ENEMY_GOBLIN");
            return fallback != null ? (fallback.FullBody != null ? fallback.FullBody : fallback.Portrait) : null;
        }
    }
}
