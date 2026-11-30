using UnityEngine;

[CreateAssetMenu(fileName = "NewCardData", menuName = "Antigravity/Data/Card")]
public class CardData : ScriptableObject
{
    [Header("Card Identity")]
    public string CardID;
    public string CardName;
    public CardType CardType;
    public TargetRange TargetRange;
    public Sprite CardArtwork;

    [Header("Cost & Cooldown")]
    public int CardCost;
    public int Cooldown;
    public int CurrentCooldown;

    [Header("Combat Values")]
    [Tooltip("Hệ số sát thương theo % ATK (ví dụ: 1.0 = 100% ATK)")]
    public float DamageMultiplier = 1.0f;
    public int FlatDamage;
    public int ArmorPenetration;

    [Tooltip("Hệ số tạo khiên theo % DEF (ví dụ: 1.5 = 150% DEF)")]
    public float ShieldMultiplier;

    [Header("Description")]
    [TextArea(2, 4)]
    public string Description;

    // Thuộc tính chuẩn GDD / tương thích
    public int Cost
    {
        get => CardCost;
        set => CardCost = value;
    }

    public int BaseDamage
    {
        get => FlatDamage;
        set => FlatDamage = value;
    }

    public float DamageRatio
    {
        get => DamageMultiplier;
        set => DamageMultiplier = value;
    }

    public int ManaCost
    {
        get => CardCost;
        set => CardCost = value;
    }

    /// <summary>
    /// Kích hoạt hiệu ứng của thẻ bài.
    /// </summary>
    public virtual void ActivateEffect(GameObject user = null, GameObject target = null)
    {
        Debug.Log($"[CardData] Kích hoạt thẻ '{CardName}' (ID: {CardID}, Loại: {CardType}, Tầm: {TargetRange}) tốn {CardCost} Cost.");
    }
}
