using JetBrains.Annotations;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// =========================================================
// 팀 타입
// =========================================================

public enum TeamType
{
    Ally,
    Enemy
}

// =========================================================
// 타겟 인덱스
// =========================================================

public struct TargetIndex
{
    public TeamType team;
    public int index;
}

// =========================================================
// 카드 타입
// =========================================================

public enum CardType
{
    None,
    Attack,
    Skill,
    Power,
    Curse,
    Status
}

// =========================================================
// 카드 대상
// =========================================================

public enum CardTarget
{
    None,
    Ally,
    Enemy,
    Any
}

// =========================================================
// 카드 희귀도
// =========================================================

public enum CardRarity
{
    Basic,
    Common,
    Rare,
    Epic,
    Legendary
}

// =========================================================
// 카드 기간
// =========================================================

public enum CardPeriod
{
    None,
    Repeat
}

// =========================================================
// 카드 효과
// =========================================================

[System.Serializable]
public class CardEffectEntry
{
    public float time;

    public CardVisual visual;

    public CardEffect effect;

    public List<int> valueList;

    public List<float> floatValueList;

    public DataEntity dataEntity;

    public CardCondition condition;

    public bool AccuracyReset = false;
}

// =========================================================
// 카드 및 레벨
// =========================================================
[System.Serializable]
public class CardAndLevel
{
    public CardData cardData;
    public int level;
}

// =========================================================
// 레벨 별 카드 정보
// =========================================================
[System.Serializable]

public class SkillEffectPerLevel
{
    public int level;
    public List<SkillEntry> SkillEntryList;
}

// =========================================================
// 카드 데이터
// =========================================================

[CreateAssetMenu(
    fileName = "New Card",
    menuName = "Card/Card Data"
)]
public class CardData : DataEntity
{
    [Header("Info")]
    public CharacterClass characterClass;               // 캐릭터 직업
    public CardType cardType;                           // 카드 타입
    public CardTarget cardTarget;                       // 카드 대상
    public CardRarity cardRarity;                       // 카드 희귀도
    public CardPeriod cardPeriod;                       // 카드 기간


    public Sprite card_image;                           // 카드 이미지
    public string card_name;                            // 카드 명
    public int card_cost;                               // 카드 비용
    public int buy_card_cost;                           // 구매 카드 비용
    public int sell_card_cost;                          // 판매 카드 비용
    public bool useAccuracy = false;                    // 정확도 사용 여부
    public float accuracy = 0f;                         // 정확도

    public List<InfoData> infoDataList;

    [TextArea]
    public string card_description;


    // =====================================================
    // Condition
    // =====================================================

    [Header("Card Conditions")]

    // 모든 조건을 만족해야 카드를 낼 수 있음
    public List<CardCondition> useConditions = new();

    // 이 조건을 만족하면 카드가 황금색으로 표시됨
    public CardCondition specialcardCondition;


    // =====================================================
    // Timeline
    // =====================================================

    [Header("Timeline")]

    public List<CardEffectEntry> effects = new();

    public List<SkillEffectPerLevel> skillEffectEntry = new();

    public List<SkillEffectPerLevel> skillEffectEntryBonus = new();
}