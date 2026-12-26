
using System.Collections.Generic;

public class SkillContext
{
    public CharacterVariable Caster;
    public CharacterVariable Target;
    public List<CharacterVariable> RandomChoosedTargets;
    public SkillEntry Entry;

    // 카드 정보
    public CardData Card;

    // 소모 아이템 정보
    public ConsumptionItemInfo Item;

    // 패시브 정보
    public PassiveSkill Passive;

    // 카드 실행용
    public SkillContext(
        CharacterVariable caster,
        CharacterVariable target,
        List<CharacterVariable> randomChoosedTargets,
        SkillEntry entry,
        CardData card)
    {
        Caster = caster;
        Target = target;
        RandomChoosedTargets = randomChoosedTargets;
        Entry = entry;

        Card = card;
        Item = null;
        Passive = null;
    }

    // 소모 아이템 실행용
    public SkillContext(
        CharacterVariable caster,
        CharacterVariable target,
        List<CharacterVariable> randomChoosedTargets,
        SkillEntry entry,
        ConsumptionItemInfo item)
    {
        Caster = caster;
        Target = target;
        RandomChoosedTargets = randomChoosedTargets;
        Entry = entry;

        Card = null;
        Item = item;
        Passive = null;
    }

    // 패시브 실행용
    public SkillContext(
        CharacterVariable caster,
        CharacterVariable target,
        List<CharacterVariable> randomChoosedTargets,
        SkillEntry entry,
        PassiveSkill passive)
    {
        Caster = caster;
        Target = target;
        RandomChoosedTargets = randomChoosedTargets;
        Entry = entry;

        Card = null;
        Item = null;
        Passive = passive;
    }
}
