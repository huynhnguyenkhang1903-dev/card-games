using UnityEngine;

public enum StatusEffectType
{
    Stun,           // US-034: Khóa không cho cast bất kỳ thẻ bài nào
    Silence,        // US-035: Chỉ cho phép đánh thường, khóa Skill và Ulti
    Taunt,          // US-036: Khiêu khích, ép mọi đòn đánh đơn phải chĩa vào mình
    Root,           // US-037: Trói chân, chặn Push/Pull/Swap và di chuyển chiến thuật
    CCImmunity,     // US-039: Miễn khống chế, chặn CC/bất lợi mới
    Vulnerability,  // US-042: Dễ tổn thương - Nhân hệ số % khi mất HP
    Poison,         // US-043: Độc - Trừ HP chuẩn, bỏ qua Shield vào đầu lượt
    Bleed,          // US-045: Chảy máu - Trừ HP chuẩn ngay khi vừa xuất chiêu
    Blind,          // US-038: Mù - 50% tỉ lệ đánh trượt và hủy hiệu ứng kèm
    Burn            // US-044: Thiêu đốt - Sát thương chuẩn đầu lượt + 50% lây lan ô kề cuối lượt
}

[System.Serializable]
public class ActiveStatus
{
    public StatusEffectType Type;
    public int Duration;
    public int Stack;
    public float Value; // Ví dụ 0.5f (+50% sát thương Vulnerability) hoặc BaseDoTValue cho Poison/Burn/Bleed

    [System.NonSerialized] public bool SkipNextStartTick;
    [System.NonSerialized] public bool SkipNextEndDecay;
}
