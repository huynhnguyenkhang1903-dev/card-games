using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Antigravity.Editor
{
    public static class Phase1DataAndPrefabTool
    {
        private const string ScriptableObjectsRoot = "Assets/ScriptableObjects";
        private const string CardsFolder = "Assets/ScriptableObjects/Cards";
        private const string EnemiesFolder = "Assets/ScriptableObjects/Enemies";

        private static readonly string[] HeroPrefabPaths = new string[]
        {
            "Assets/Prefabs/Assassin.prefab",
            "Assets/Prefabs/Mage.prefab",
            "Assets/Prefabs/MagmaGolem.prefab",
            "Assets/Prefabs/Paladin.prefab"
        };

        [MenuItem("Tools/Antigravity/🔧 Đợt 1: Sửa Missing Script & Sinh Data Chuẩn GDD")]
        public static void RunPhase1Setup()
        {
            RunPhase1Setup(true);
        }

        public static void RunPhase1Setup(bool showDialog)
        {
            Debug.Log("[Phase1Tool] ===== BẮT ĐẦU ĐỢT 1: SỬA PREFAB & SINH DATA CHUẨN GDD =====");

            EnsureFolder("Assets", "ScriptableObjects");
            EnsureFolder(ScriptableObjectsRoot, "Cards");
            EnsureFolder(ScriptableObjectsRoot, "Enemies");

            // a) Sửa 4 Prefab anh hùng
            int prefabsProcessed = 0;
            int missingScriptsRemoved = 0;
            FixHeroPrefabs(ref prefabsProcessed, ref missingScriptsRemoved);

            // b) Tạo / cập nhật 10 file CardData .asset
            int assetsCreated = 0;
            int assetsUpdated = 0;

            CardData palBasic = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Paladin_Basic.asset",
                "CARD_PALADIN_BASIC",
                "Sóng Xung Kích Ánh Sáng",
                CardType.BasicAttack,
                TargetRange.BlastRow,
                cost: 1,
                cooldown: 0,
                damageRatio: 1.0f,
                flatDamage: 0,
                shieldRatio: 0f,
                armorPenetration: 0,
                "Đòn Blast ngang: gây 100% ATK (20) lên mục tiêu Hàng trước và 50% ATK (10) lên tối đa 2 ô liền kề.",
                ref assetsCreated, ref assetsUpdated);

            CardData palSkill = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Paladin_Skill.asset",
                "CARD_PALADIN_SKILL",
                "Tường Ánh Sáng",
                CardType.Skill,
                TargetRange.AnyAlly,
                cost: 3,
                cooldown: 2,
                damageRatio: 0f,
                flatDamage: 0,
                shieldRatio: 1.5f,
                armorPenetration: 0,
                "Cấp Khiên ảo bằng 150% DEF (120 Shield) trong 1 lượt cho 1 đồng minh chỉ định và thanh tẩy 1 bất lợi ngẫu nhiên.",
                ref assetsCreated, ref assetsUpdated);

            CardData palUlt = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Paladin_Ult.asset",
                "CARD_PALADIN_ULT",
                "Tiên Phong Bất Tử",
                CardType.Ultimate,
                TargetRange.AllAllies,
                cost: 5,
                cooldown: 4,
                damageRatio: 0f,
                flatDamage: 0,
                shieldRatio: 0f,
                armorPenetration: 0,
                "Kích hoạt Taunt và CC Immunity 2 lượt cho bản thân, đồng thời hồi 10% Max HP của Paladin (180 HP) cho toàn đội.",
                ref assetsCreated, ref assetsUpdated);

            CardData snpBasic = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Sniper_Basic.asset",
                "CARD_SNIPER_BASIC",
                "Mũi Tên Gió",
                CardType.BasicAttack,
                TargetRange.SingleFrontline,
                cost: 2,
                cooldown: 0,
                damageRatio: 1.0f,
                flatDamage: 0,
                shieldRatio: 0f,
                armorPenetration: 0,
                "Bắn đơn mục tiêu Hàng trước theo luật Khóa Tiền tuyến, gây 100% ATK (140 sát thương).",
                ref assetsCreated, ref assetsUpdated);

            CardData snpSkill = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Sniper_Skill.asset",
                "CARD_SNIPER_SKILL",
                "Mũi Tên Chấn Động",
                CardType.Skill,
                TargetRange.SingleFrontline,
                cost: 3,
                cooldown: 3,
                damageRatio: 0.8f,
                flatDamage: 0,
                shieldRatio: 0f,
                armorPenetration: 0,
                "Gây 80% ATK (112 sát thương). Nếu trừ trực tiếp vào HP địch (vượt qua Shield), gây Choáng (Stun) 1 lượt.",
                ref assetsCreated, ref assetsUpdated);

            CardData snpUlt = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Sniper_Ult.asset",
                "CARD_SNIPER_ULT",
                "Xuyên Tâm Tiễn",
                CardType.Ultimate,
                TargetRange.PierceColumn,
                cost: 4,
                cooldown: 4,
                damageRatio: 1.5f,
                flatDamage: 0,
                shieldRatio: 0f,
                armorPenetration: 50,
                "Đòn Pierce dọc cột +50 Xuyên giáp: gây 150% ATK (210) Hàng trước và 100% ATK (140) Hàng sau cùng cột.",
                ref assetsCreated, ref assetsUpdated);

            CreateOrUpdateCard(
                $"{CardsFolder}/Card_Tactical_Shield.asset",
                "CARD_TACTICAL_SHIELD",
                "Khiên Chiến Thuật",
                CardType.Tactical,
                TargetRange.AnyAlly,
                cost: 2,
                cooldown: 2,
                damageRatio: 0f,
                flatDamage: 0,
                shieldRatio: 1.0f,
                armorPenetration: 0,
                "Thẻ phụ trợ: Tạo 120 Shield tạm thời cho 1 đồng minh chỉ định trong lượt.",
                ref assetsCreated, ref assetsUpdated);

            CreateOrUpdateCard(
                $"{CardsFolder}/Card_Tactical_AttackUp.asset",
                "CARD_TACTICAL_ATTACK_UP",
                "Cổ Vũ Công Kích",
                CardType.Tactical,
                TargetRange.AllAllies,
                cost: 2,
                cooldown: 2,
                damageRatio: 0f,
                flatDamage: 0,
                shieldRatio: 0f,
                armorPenetration: 0,
                "Thẻ phụ trợ: Tăng 25% sát thương (+Buff%) cho toàn đội trong lượt hành động.",
                ref assetsCreated, ref assetsUpdated);

            CreateOrUpdateCard(
                $"{CardsFolder}/Card_Tactical_Cleanse.asset",
                "CARD_TACTICAL_CLEANSE",
                "Thanh Tẩy",
                CardType.Tactical,
                TargetRange.AnyAlly,
                cost: 2,
                cooldown: 3,
                damageRatio: 0f,
                flatDamage: 0,
                shieldRatio: 0f,
                armorPenetration: 0,
                "Thẻ phụ trợ: Giải trừ toàn bộ trạng thái khống chế (CC) và hiệu ứng bất lợi (DoT/Debuff) trên 1 đồng minh.",
                ref assetsCreated, ref assetsUpdated);

            CreateOrUpdateCard(
                $"{CardsFolder}/Card_Tactical_Heal.asset",
                "CARD_TACTICAL_HEAL",
                "Cứu Thương Khẩn Cấp",
                CardType.Tactical,
                TargetRange.AnyAlly,
                cost: 3,
                cooldown: 3,
                damageRatio: 0f,
                flatDamage: 0,
                shieldRatio: 0f,
                armorPenetration: 0,
                "Thẻ phụ trợ: Hồi phục ngay 250 HP cho 1 đồng minh bị thương (không vượt quá Max HP).",
                ref assetsCreated, ref assetsUpdated);

            // c) Cập nhật CharacterStats (Paladin, Sniper, MagmaGolem)
            UpdateCharacterAssets(
                new List<CardData> { palBasic, palSkill, palUlt },
                new List<CardData> { snpBasic, snpSkill, snpUlt },
                ref assetsCreated, ref assetsUpdated);

            // d) Tạo / cập nhật 2 file EnemyStats
            CreateOrUpdateEnemy(
                $"{EnemiesFolder}/Goblin_Stats.asset",
                "ENEMY_GOBLIN",
                "Goblin",
                isBoss: false,
                baseHP: GameBalanceConfig.GoblinHP,
                maxHealthBars: 1,
                baseATK: GameBalanceConfig.GoblinATK,
                baseDEF: GameBalanceConfig.GoblinDEF,
                defaultRow: 0,
                defaultColumn: 0,
                ignoreFrontlineLock: true,
                "Nhắm Điểm Yếu: Phá Frontline Lock, luôn tự động nhắm tướng có %HP thấp nhất (trừ khi có Khiêu khích Taunt).",
                ref assetsCreated, ref assetsUpdated);

            CreateOrUpdateEnemy(
                $"{EnemiesFolder}/GoblinKing_Stats.asset",
                "BOSS_GOBLIN_KING",
                "Vua Goblin (Boss)",
                isBoss: true,
                baseHP: GameBalanceConfig.Phase1HP,
                maxHealthBars: 2,
                baseATK: GameBalanceConfig.BossATK,
                baseDEF: GameBalanceConfig.BossPhase1DEF,
                defaultRow: 1,
                defaultColumn: 1,
                ignoreFrontlineLock: false,
                "Boss 2 giai đoạn tại B2: Phase 1 (30 DEF) gọi 3 Goblin & đánh Blast ô giữa. Phase 2 (cạn thanh máu 1) gọi 5 Goblin, nhận Uy Quyền Nhà Vua (150 DEF + CC Immunity) & Blast 30% Stun; diệt sạch 5 Goblin để giảm DEF về 30.",
                ref assetsCreated, ref assetsUpdated);

            // e) Lưu toàn bộ thay đổi
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary =
                $"[Phase1Tool] HOÀN TẤT ĐỢT 1!\n" +
                $"• Prefabs đã kiểm tra/sửa: {prefabsProcessed}/4 (Đã dọn {missingScriptsRemoved} Missing Script).\n" +
                $"• ScriptableObjects (.asset): Tạo mới {assetsCreated} file | Cập nhật {assetsUpdated} file (10 Cards + 3 CharacterStats + 2 EnemyStats).";
            Debug.Log(summary);

            if (showDialog && !Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Hoàn tất Đợt 1",
                    $"Đã sửa {prefabsProcessed} Prefab (gỡ {missingScriptsRemoved} Missing Script) và sinh/cập nhật {assetsCreated + assetsUpdated} ScriptableObject chuẩn GDD!\n\n" +
                    $"• Tạo mới: {assetsCreated} .asset\n" +
                    $"• Cập nhật: {assetsUpdated} .asset",
                    "OK");
            }
        }

        private static void FixHeroPrefabs(ref int prefabsProcessed, ref int missingScriptsRemoved)
        {
            foreach (string prefabPath in HeroPrefabPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                {
                    Debug.LogWarning($"[Phase1Tool] Không tìm thấy Prefab: {prefabPath}");
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    int removedOnThis = 0;
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        removedOnThis += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                    }
                    missingScriptsRemoved += removedOnThis;

                    StatusEffectController statusCtrl = root.GetComponent<StatusEffectController>();
                    if (statusCtrl == null)
                    {
                        statusCtrl = root.AddComponent<StatusEffectController>();
                    }

                    if (prefabPath.EndsWith("Paladin.prefab"))
                    {
                        HeroPaladin paladin = root.GetComponent<HeroPaladin>();
                        BattleUnit battleUnit = root.GetComponent<BattleUnit>();
                        Animator animator = root.GetComponent<Animator>();
                        if (paladin != null)
                        {
                            SerializedObject so = new SerializedObject(paladin);
                            SerializedProperty unitProp = so.FindProperty("Unit");
                            SerializedProperty statusProp = so.FindProperty("StatusController");
                            SerializedProperty animProp = so.FindProperty("UnitAnimator");
                            if (unitProp != null) unitProp.objectReferenceValue = battleUnit;
                            if (statusProp != null) statusProp.objectReferenceValue = statusCtrl;
                            if (animProp != null) animProp.objectReferenceValue = animator;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(paladin);
                        }
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    prefabsProcessed++;
                    Debug.Log($"[Phase1Tool] Prefab '{prefabPath}': gỡ {removedOnThis} Missing Script, đảm bảo StatusEffectController.");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static CardData CreateOrUpdateCard(
            string assetPath,
            string cardId,
            string cardName,
            CardType cardType,
            TargetRange targetRange,
            int cost,
            int cooldown,
            float damageRatio,
            int flatDamage,
            float shieldRatio,
            int armorPenetration,
            string description,
            ref int createdCount,
            ref int updatedCount)
        {
            CardData card = AssetDatabase.LoadAssetAtPath<CardData>(assetPath);
            if (card == null)
            {
                card = ScriptableObject.CreateInstance<CardData>();
                AssetDatabase.CreateAsset(card, assetPath);
                createdCount++;
            }
            else
            {
                updatedCount++;
            }

            card.CardID = cardId;
            card.CardName = cardName;
            card.CardType = cardType;
            card.TargetRange = targetRange;
            card.CardCost = cost;
            card.Cooldown = cooldown;
            card.CurrentCooldown = 0;
            card.DamageMultiplier = damageRatio;
            card.FlatDamage = flatDamage;
            card.ShieldMultiplier = shieldRatio;
            card.ArmorPenetration = armorPenetration;
            card.Description = description;

            EditorUtility.SetDirty(card);
            return card;
        }

        private static void UpdateCharacterAssets(
            List<CardData> paladinCards,
            List<CardData> sniperCards,
            ref int createdCount,
            ref int updatedCount)
        {
            // 1. Paladin_Stats.asset
            CharacterStats paladin = LoadOrCreateCharacterStats($"{ScriptableObjectsRoot}/Paladin_Stats.asset", ref createdCount, ref updatedCount);
            if (string.IsNullOrEmpty(paladin.CharacterID)) paladin.CharacterID = "Paladin";
            paladin.CharacterName = "Hiệp Sĩ Ánh Sáng (Paladin)";
            paladin.BaseHP = 1800;
            paladin.BaseATK = 20;
            paladin.BaseDEF = 80;
            paladin.APContribution = 5;
            paladin.PassiveID = "PASSIVE_PALADIN_MORNING_LIGHT";
            paladin.PassiveName = "Ánh Sáng Ban Mai";
            paladin.PassiveDescription = "Ở đầu lượt, nếu HP > 80% Max HP, tự động tạo 30 Shield cho đồng minh có HP hiện tại thấp nhất.";
            paladin.Cards = paladinCards;
            if (paladin.CharacterPrefab == null)
            {
                paladin.CharacterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Paladin.prefab");
            }
            EditorUtility.SetDirty(paladin);

            // 2. Sniper_Stats.asset
            CharacterStats sniper = LoadOrCreateCharacterStats($"{ScriptableObjectsRoot}/Sniper_Stats.asset", ref createdCount, ref updatedCount);
            sniper.CharacterID = "HERO_SNIPER";
            sniper.CharacterName = "Xạ Thủ Tinh Anh (Sniper)";
            sniper.BaseHP = 700;
            sniper.BaseATK = 140;
            sniper.BaseDEF = 10;
            sniper.APContribution = 1;
            sniper.PassiveID = "PASSIVE_SNIPER_LIGHT_STEP";
            sniper.PassiveName = "Bước Chân Khinh Linh";
            sniper.PassiveDescription = "Lần di chuyển chiến thuật (đổi hàng, đổi cột, hoán đổi) đầu tiên trong mỗi lượt của phe ta tốn 0 Cost.";
            sniper.Cards = sniperCards;
            EditorUtility.SetDirty(sniper);

            // 3. MagmaGolem_Stats.asset (kéo BaseHP từ 2200 về tối đa 2000 theo khung GDD)
            string golemPath = $"{ScriptableObjectsRoot}/MagmaGolem_Stats.asset";
            CharacterStats golem = AssetDatabase.LoadAssetAtPath<CharacterStats>(golemPath);
            if (golem != null)
            {
                golem.BaseHP = Mathf.Clamp(golem.BaseHP, 500, 2000);
                golem.BaseATK = Mathf.Clamp(golem.BaseATK, 20, 150);
                golem.BaseDEF = Mathf.Clamp(golem.BaseDEF, 0, 120);
                golem.APContribution = Mathf.Clamp(golem.APContribution, 1, 5);
                updatedCount++;
                EditorUtility.SetDirty(golem);
            }
            else
            {
                Debug.LogWarning($"[Phase1Tool] Không tìm thấy {golemPath}, bỏ qua bước điều chỉnh MagmaGolem.");
            }
        }

        private static CharacterStats LoadOrCreateCharacterStats(string assetPath, ref int createdCount, ref int updatedCount)
        {
            CharacterStats stats = AssetDatabase.LoadAssetAtPath<CharacterStats>(assetPath);
            if (stats == null)
            {
                stats = ScriptableObject.CreateInstance<CharacterStats>();
                AssetDatabase.CreateAsset(stats, assetPath);
                createdCount++;
            }
            else
            {
                updatedCount++;
            }
            return stats;
        }

        private static EnemyStats CreateOrUpdateEnemy(
            string assetPath,
            string enemyId,
            string enemyName,
            bool isBoss,
            int baseHP,
            int maxHealthBars,
            int baseATK,
            int baseDEF,
            int defaultRow,
            int defaultColumn,
            bool ignoreFrontlineLock,
            string behaviorDescription,
            ref int createdCount,
            ref int updatedCount)
        {
            EnemyStats enemy = AssetDatabase.LoadAssetAtPath<EnemyStats>(assetPath);
            if (enemy == null)
            {
                enemy = ScriptableObject.CreateInstance<EnemyStats>();
                AssetDatabase.CreateAsset(enemy, assetPath);
                createdCount++;
            }
            else
            {
                updatedCount++;
            }

            enemy.EnemyID = enemyId;
            enemy.EnemyName = enemyName;
            enemy.IsBoss = isBoss;
            enemy.BaseHP = baseHP;
            enemy.MaxHealthBars = maxHealthBars;
            enemy.BaseATK = baseATK;
            enemy.BaseDEF = baseDEF;
            enemy.DefaultRow = defaultRow;
            enemy.DefaultColumn = defaultColumn;
            enemy.GridSize = Vector2Int.one;
            enemy.IgnoreFrontlineLock = ignoreFrontlineLock;
            enemy.BehaviorDescription = behaviorDescription;

            EditorUtility.SetDirty(enemy);
            return enemy;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
