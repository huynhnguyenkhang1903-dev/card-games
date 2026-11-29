using UnityEngine;
using UnityEngine.UI;

public class StatusIconUI : MonoBehaviour
{
    [Header("UI References")]
    public Image IconImage;
    public Text CodeText;
    public Text StackText;
    public Text DurationText;

    /// <summary>
    /// US-066 & US-067: Cập nhật Icon trạng thái kèm ký hiệu, Stack và Lượt duy trì.
    /// </summary>
    public void SetStatus(StatusEffectType type, int stack, int duration)
    {
        ResolveVisual(type, out string label, out Color badgeColor);

        if (IconImage != null)
        {
            IconImage.color = badgeColor;
        }

        bool isDoT = StatusEffectController.IsDoTEffect(type);

        if (CodeText != null)
        {
            CodeText.text = label;
        }

        if (StackText != null)
        {
            StackText.text = (stack > 1 || isDoT) ? $"x{stack}" : string.Empty;
        }

        if (DurationText != null)
        {
            DurationText.text = CodeText == null
                ? $"{label} {(isDoT ? $"x{stack}" : $"{duration}L")}"
                : $"({duration}L)";
        }
    }

    private static void ResolveVisual(StatusEffectType type, out string label, out Color color)
    {
        switch (type)
        {
            case StatusEffectType.Taunt:
                label = "KHIÊU";
                color = new Color(0.84f, 0.62f, 0.14f, 0.96f);
                break;
            case StatusEffectType.CCImmunity:
                label = "MIỄN";
                color = new Color(0.14f, 0.58f, 0.80f, 0.96f);
                break;
            case StatusEffectType.Stun:
                label = "CHOÁNG";
                color = new Color(0.80f, 0.20f, 0.22f, 0.96f);
                break;
            case StatusEffectType.Silence:
                label = "CÂM";
                color = new Color(0.55f, 0.24f, 0.76f, 0.96f);
                break;
            case StatusEffectType.Root:
                label = "TRÓI";
                color = new Color(0.58f, 0.36f, 0.16f, 0.96f);
                break;
            case StatusEffectType.Vulnerability:
                label = "YẾU";
                color = new Color(0.76f, 0.20f, 0.54f, 0.96f);
                break;
            case StatusEffectType.Poison:
                label = "ĐỘC";
                color = new Color(0.16f, 0.60f, 0.28f, 0.96f);
                break;
            case StatusEffectType.Bleed:
                label = "MÁU";
                color = new Color(0.72f, 0.14f, 0.24f, 0.96f);
                break;
            case StatusEffectType.Blind:
                label = "MÙ";
                color = new Color(0.38f, 0.44f, 0.52f, 0.96f);
                break;
            case StatusEffectType.Burn:
                label = "CHÁY";
                color = new Color(0.88f, 0.42f, 0.12f, 0.96f);
                break;
            default:
                label = type.ToString();
                color = new Color(0.3f, 0.3f, 0.4f, 0.96f);
                break;
        }
    }
}
