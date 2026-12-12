using UnityEngine;

// 단일 타격
[CreateAssetMenu(menuName = "Skill/CardCountHit")]
public class SkillCardCountHit : SkillType
{
    public SkillSingleHit SSH;

    public override void ExecuteEffects(SkillContext s)
    {
        // 손패 수만큼 공격력 상승
        int handCount = CardManager.Instance.GetHandCount();
        s.Entry.intValue += handCount;

        // 공격 개시
        SSH.ExecuteEffects(s);
    }
}