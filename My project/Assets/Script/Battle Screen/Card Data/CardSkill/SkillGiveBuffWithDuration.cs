
using System.Collections.Generic;
using UnityEngine;

// 단일 타격
[CreateAssetMenu(menuName = "Skill/GiveBuffWithDuration")]
public class SkillGiveBuffWithDuration : SkillType
{
    public CharacterBuffType CBT;
    public PassiveSkillData PSD;

    public override void ExecuteEffects(SkillContext s)
    {
        if (s.Entry.target == SkillTargetSort.SelectedTarget)
        {
            s.Target.AddBuff(CBT);
            s.Target.AddPassive(PSD, 1, s.Entry.intValue);
        }

        else if (s.Entry.target == SkillTargetSort.Random)
        {
            for (int i = 0; i < s.RandomChoosedTargets.Count; i++)
            {
                s.RandomChoosedTargets[i].AddBuff(CBT);
                s.RandomChoosedTargets[i].AddPassive(PSD, 1, s.Entry.intValue);
            }
        }

        else if (s.Entry.target == SkillTargetSort.Self)
        {
            s.Caster.AddBuff(CBT);
            s.Caster.AddPassive(PSD, 1, s.Entry.intValue);
        }
    }
}
