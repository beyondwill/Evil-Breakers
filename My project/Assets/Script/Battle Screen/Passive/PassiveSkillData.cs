
using System.Collections.Generic;
using UnityEngine;

// =========================================================
// 패시브 발동 트리거
// =========================================================

public enum PassiveTriggerType
{
    BattleStart,
    TurnStart,
    TurnEnd,
    RoundStart,
    RoundEnd,
    PlayCard,
    EnemyCard,
    Damaged,
    ManaSpent,
    Death,
    PlayAttackCard                          // 공격 카드를 냄
}

// =========================================================
// 패시브 조건에서 검사할 값
// =========================================================

public enum PassiveConditionType
{
    HP,
    Turn,
    Round,
    DamageTaken,
    ManaSpent,
    CardsPlayedThisTurn
}

// =========================================================
// 비교 방법
// =========================================================

public enum PassiveCompareType
{
    Less,
    LessEqual,
    Greater,
    GreaterEqual,
    Equal
}

// =========================================================
// 패시브 조건
// =========================================================

[System.Serializable]
public class PassiveCondition
{
    [Header("Condition")]

    public PassiveConditionType conditionType;
    public PassiveCompareType compareType;
    public float value;
}

// =========================================================
// 패시브 스킬 데이터
// =========================================================

[CreateAssetMenu(
    fileName = "New Passive Skill",
    menuName = "Character/Passive Skill"
)]
public class PassiveSkillData : DataEntity
{
    [Header("Info")]

    public string skill_name;

    [TextArea]
    public string skill_description;

    public Sprite skill_image;

    [Header("Trigger")]

    public PassiveTriggerType triggerType;

    // 한 번 발동하면 패시브 제거
    public bool isPermenant;

    [Header("Conditions")]

    // 모든 조건을 만족해야 발동
    public List<PassiveCondition> activeConditionList = new();

    // 중첩 감소 조건
    public List<PassiveCondition> stackReduceconditionList = new();

    [Header("Effects")]

    // 기존 카드 효과 방식
    public List<CardEffectEntry> effects = new();

    // 패시브가 캐릭터에게 추가될 때 실행
    public List<SkillEntry> startingEffects = new();

    // 패시브 트리거 및 조건을 만족했을 때 실행
    public List<SkillEntry> conditionMeetEffects = new();

    // 패시브가 캐릭터에게서 제거될 때 실행
    public List<SkillEntry> vanishingEffects = new();
}

// =========================================================
// 패시브 스킬 인스턴스
// =========================================================

[System.Serializable]
public class PassiveSkill
{
    public PassiveSkillData passiveSkillData;

    // 효과 강도
    public int index = 1;

    // 중첩 횟수
    public int stack = 1;

    public PassiveSkill(
        PassiveSkillData PSD,
        int index = 1,
        int stack = 1)
    {
        passiveSkillData = PSD;
        this.index = index;
        this.stack = stack;
    }
}
