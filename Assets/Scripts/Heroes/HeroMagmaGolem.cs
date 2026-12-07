using UnityEngine;

namespace Aurelia.UnityClient
{
    /// <summary>
    /// Component đại diện cho Người Đá Nham Thạch (Magma Golem) trong Unity.
    /// Bị động PASSIVE_GOLEM_LAVA_CRUST: tích +25 Khiên khi đẩy/kéo hoặc nhận đòn trực tiếp và phản 15% DEF sát thương chuẩn.
    /// </summary>
    public class HeroMagmaGolem : MonoBehaviour
    {
        public BattleUnit Unit;
        public StatusEffectController StatusController;

        private void Awake()
        {
            if (Unit == null) Unit = GetComponent<BattleUnit>();
            if (StatusController == null) StatusController = GetComponent<StatusEffectController>();
        }

        public void TriggerLavaCrustOnControl()
        {
            if (Unit != null && !Unit.IsDead)
            {
                Unit.AddShield(25);
            }
        }

        public void TriggerLavaCrustOnHit(BattleUnit attacker, bool sameBoard)
        {
            if (Unit == null || Unit.IsDead) return;
            Unit.AddShield(25);
            if (sameBoard && attacker != null && !attacker.IsDead)
            {
                int reflectDmg = Mathf.Max(1, Mathf.RoundToInt(Unit.CurrentDEF * 0.15f));
                DamagePipeline.ApplyDamage(attacker, reflectDmg, isTrueDamage: true);
            }
        }
    }
}
