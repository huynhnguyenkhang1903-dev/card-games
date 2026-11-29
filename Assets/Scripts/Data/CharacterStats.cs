using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacterStats", menuName = "Antigravity/Data/Character")]
public class CharacterStats : ScriptableObject
{
    [Header("Character Info")]
    public string CharacterID;
    public string CharacterName;

    [Header("Visuals & Prefab")]
    public Sprite Portrait;
    public Sprite FullBody;
    public GameObject CharacterPrefab;

    [Header("Base Attributes (Khung cân bằng GDD)")]
    [Range(500, 2000)] public int BaseHP = 500;
    [Range(20, 150)] public int BaseATK = 20;
    [Range(0, 120)] public int BaseDEF = 0;
    [Range(1, 5)] public int APContribution = 1;

    [Header("Passive Trait (Bị động)")]
    public string PassiveID;
    public string PassiveName;
    [TextArea(2, 4)]
    public string PassiveDescription;

    [Header("Character Cards (0: BasicAttack, 1: Skill, 2: Ultimate)")]
    public List<CardData> Cards = new List<CardData>(3);

    private void OnValidate()
    {
        BaseHP = Mathf.Clamp(BaseHP, 500, 2000);
        BaseATK = Mathf.Clamp(BaseATK, 20, 150);
        BaseDEF = Mathf.Clamp(BaseDEF, 0, 120);
        APContribution = Mathf.Clamp(APContribution, 1, 5);
    }
}
