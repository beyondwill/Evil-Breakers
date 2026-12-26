using System.Collections.Generic;
using System.Text.RegularExpressions;

public abstract class SkillType : DataEntity
{
    // 카드의 효과를 실행하는 함수
    public abstract void ExecuteEffects(SkillContext s);

    public string explainText;

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        // 파일명에서 맨 앞의 숫자 추출
        Match match = Regex.Match(name, @"^\d+");

        if (match.Success)
        {
            data_code = match.Value;
        }
    }
#endif
}