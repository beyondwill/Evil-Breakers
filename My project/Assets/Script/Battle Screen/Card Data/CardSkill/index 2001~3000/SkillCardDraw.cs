using UnityEngine;

// 범위 타격
[CreateAssetMenu(menuName = "Skill/CardDraw")]
public class SkillCardDraw : SkillType
{
    public override void ExecuteEffects(SkillContext s)
    {
        // 드로우
        for (int i = 0; i < s.Entry.intValue; i++)
        {
            CardManager.Instance.DrawCard();
        }
    }
}