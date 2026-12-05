
using System.Collections.Generic;
using UnityEngine;

// 단일 타격
[CreateAssetMenu(menuName = "Skill/GiveBuff")]
public class SkillGiveBuff : SkillType
{
    public CharacterBuffType CBT;

    public override void ExecuteEffects(SkillContext s)
    {
        s.Target.AddBuff(CBT, s.Entry.intValue);
    }
}