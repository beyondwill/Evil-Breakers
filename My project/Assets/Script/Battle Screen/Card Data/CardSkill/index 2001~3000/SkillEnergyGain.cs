using UnityEngine;

// ¿¡³ÊÁö È¹µæ
[CreateAssetMenu(menuName = "Skill/SkillEnergyGain")]
public class SkillEnergyGain : SkillType
{
    public override void ExecuteEffects(SkillContext s)
    {
        CardManager.Instance.GetCurrentCharacter().current_energy += s.Entry.intValue;
        Debug.Log(s.Entry.intValue);
    }
}
