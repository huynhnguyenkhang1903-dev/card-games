using System.Collections.Generic;
using UnityEngine;

namespace Aurelia.UnityClient
{
    /// <summary>
    /// Component đại diện cho Phù Thủy Tinh Tú (Mage) trong Unity.
    /// Bị động PASSIVE_MAGE_ETERNAL_FLAME: khi gắn Burn thành công, tự động lan +1 tầng Burn sang 1 kẻ địch ở ô kề bên.
    /// </summary>
    public class HeroMage : MonoBehaviour
    {
        public BattleUnit Unit;
        public StatusEffectController StatusController;

        private void Awake()
        {
            if (Unit == null) Unit = GetComponent<BattleUnit>();
            if (StatusController == null) StatusController = GetComponent<StatusEffectController>();
        }

        public void TriggerEternalFlameSpread(BattleUnit primaryTarget)
        {
            if (Unit == null || Unit.IsDead || primaryTarget == null || primaryTarget.IsDead || GridManager.Instance == null)
            {
                return;
            }

            List<BattleUnit> neighbors = GridManager.Instance.GetAdjacentLivingUnits(primaryTarget);
            if (neighbors.Count == 0) return;

            BattleUnit extra = neighbors[Random.Range(0, neighbors.Count)];
            StatusEffectController extraStatus = extra.GetComponent<StatusEffectController>();
            if (extraStatus != null)
            {
                extraStatus.AddStatus(StatusEffectType.Burn, duration: 2, stack: 1, skipNextEndDecay: true);
                DamagePipeline.NotifyStatusText(extra, "+1 LỬA LAN!");
            }
        }
    }
}
