// 스킬 타겟
public enum SkillTargetSort
{
    None,                   // 없음
    SelectedTarget,         // 선택한 대상 
    Self,                   // 자기 자신
    Random                  // 무작위
}

// 스킬 이펙트 구성
[System.Serializable]
public class SkillEntry
{
    public CardVisual visual;
    public SkillType effect;
    public int intValue;            // int 값으로 사용
    public SkillTargetSort target;
}