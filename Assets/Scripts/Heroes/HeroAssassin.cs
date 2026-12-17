using UnityEngine;

namespace Aurelia.UnityClient
{
    /// <summary>
    /// Component đại diện cho Sát Thủ Bóng Đêm (Assassin) trong Unity.
    /// Bị động PASSIVE_ASSASSIN_TOXIC_BLADE: +20% sát thương lên mục tiêu có DoT và +30 Xuyên giáp khi Đột kích sân địch.
    /// </summary>
    public class HeroAssassin : MonoBehaviour
    {
        public BattleUnit Unit;
        public StatusEffectController StatusController;

        private void Awake()
        {
            if (Unit == null) Unit = GetComponent<BattleUnit>();
            if (StatusController == null) StatusController = GetComponent<StatusEffectController>();
        }

        public float GetDoTBonusMultiplier(BattleUnit target)
        {
            if (target == null) return 0f;
            StatusEffectController ts = target.GetComponent<StatusEffectController>();
            if (ts != null && (ts.HasStatus(StatusEffectType.Poison) || ts.HasStatus(StatusEffectType.Burn) || ts.HasStatus(StatusEffectType.Bleed)))
            {
                return 0.20f;
            }
            return 0f;
        }

        public int GetInvasionArmorPenBonus(bool isInvading)
        {
            return isInvading ? 30 : 0;
        }
    }
}
