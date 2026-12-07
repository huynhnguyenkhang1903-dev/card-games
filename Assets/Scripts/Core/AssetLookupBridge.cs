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

            CharacterStats[] loaded = Resources.FindObjectsOfTypeAll<CharacterStats>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && !string.IsNullOrEmpty(loaded[i].CharacterID))
                {
                    heroMap[loaded[i].CharacterID] = loaded[i];
                }
            }
            return heroMap.TryGetValue(heroId, out h) ? h : null;
        }

        public static EnemyStats GetEnemy(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) return null;
            if (enemyMap.TryGetValue(enemyId, out EnemyStats e) && e != null) return e;

            EnemyStats[] loaded = Resources.FindObjectsOfTypeAll<EnemyStats>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && !string.IsNullOrEmpty(loaded[i].EnemyID))
                {
                    enemyMap[loaded[i].EnemyID] = loaded[i];
                }
            }
            return enemyMap.TryGetValue(enemyId, out e) ? e : null;
        }

        public static CardData GetCardAsset(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return null;
            if (cardMap.TryGetValue(cardId, out CardData c) && c != null) return c;

            CardData[] loaded = Resources.FindObjectsOfTypeAll<CardData>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && !string.IsNullOrEmpty(loaded[i].CardID))
                {
                    cardMap[loaded[i].CardID] = loaded[i];
                }
            }
            return cardMap.TryGetValue(cardId, out c) ? c : null;
        }

        public static Sprite ResolveUnitSprite(string templateId, bool isBoss)
        {
            if (string.IsNullOrEmpty(templateId))
            {
                EnemyStats fb = GetEnemy(isBoss ? "BOSS_GOBLIN_KING" : "ENEMY_GOBLIN");
                return fb != null ? (fb.FullBody != null ? fb.FullBody : fb.Portrait) : null;
            }

            CharacterStats hero = GetHero(templateId);
            if (hero != null)
            {
                return hero.FullBody != null ? hero.FullBody : hero.Portrait;
            }

            if (string.Equals(templateId, "GoblinKingAlly", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "GoblinKing", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "BOSS_GOBLIN_KING", StringComparison.OrdinalIgnoreCase))
            {
                EnemyStats king = GetEnemy("BOSS_GOBLIN_KING");
                if (king != null) return king.FullBody != null ? king.FullBody : king.Portrait;
            }

            if (string.Equals(templateId, "Goblin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ENEMY_GOBLIN", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ENEMY_GOBLIN_GUARD", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "ENEMY_GOBLIN_SHAMAN", StringComparison.OrdinalIgnoreCase))
            {
                EnemyStats gob = GetEnemy("ENEMY_GOBLIN");
                if (gob != null) return gob.FullBody != null ? gob.FullBody : gob.Portrait;
            }

            EnemyStats enemy = GetEnemy(templateId);
            if (enemy != null)
            {
                return enemy.FullBody != null ? enemy.FullBody : enemy.Portrait;
            }

            if (string.Equals(templateId, "ENEMY_SUN_KNIGHT", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(templateId, "BOSS_SOLARIUS", StringComparison.OrdinalIgnoreCase))
            {
                CharacterStats paladin = GetHero("Paladin");
                if (paladin != null) return paladin.FullBody != null ? paladin.FullBody : paladin.Portrait;
            }
            if (string.Equals(templateId, "BOSS_HUNGRY_SUN", StringComparison.OrdinalIgnoreCase))
            {
                CharacterStats mage = GetHero("Mage");
                if (mage != null) return mage.FullBody != null ? mage.FullBody : mage.Portrait;
            }

            EnemyStats fallback = GetEnemy(isBoss ? "BOSS_GOBLIN_KING" : "ENEMY_GOBLIN");
            return fallback != null ? (fallback.FullBody != null ? fallback.FullBody : fallback.Portrait) : null;
        }
    }
}
