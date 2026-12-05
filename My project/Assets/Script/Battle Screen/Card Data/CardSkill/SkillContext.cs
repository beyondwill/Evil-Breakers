
using System.Collections.Generic;

public class SkillContext
{
    public CharacterVariable Caster;
    public CharacterVariable Target;
    public List<CharacterVariable> RandomChoosedTargets;
    public SkillEntry Entry;
    public CardData Card;

    // 패시브 정보
    public PassiveSkill Passive;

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
        Passive = null;
    }

    // 패시브 실행용 생성자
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
        Passive = passive;
    }
}
