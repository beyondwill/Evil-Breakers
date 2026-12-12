
using System.Collections.Generic;
using UnityEngine;

// 단일 타격
[CreateAssetMenu(menuName = "Skill/SingleHit")]
public class SkillSingleHit : SkillType
{
    public override void ExecuteEffects(SkillContext s)
    {
        // ==========================================
        // 기본 참조 확인
        // ==========================================

        if (s == null)
        {
            Debug.LogError("[SkillSingleHit] SkillContext is NULL");
            return;
        }

        CharacterVariable caster = s.Caster;

        if (caster == null)
        {
            Debug.LogError("[SkillSingleHit] caster is NULL");
            return;
        }

        if (s.Entry == null)
        {
            Debug.LogError("[SkillSingleHit] Entry is NULL");
            return;
        }

        // ==========================================
        // 대상 결정
        // ==========================================

        List<CharacterVariable> targets = new List<CharacterVariable>();

        if (s.Target != null)
        {
            targets.Add(s.Target);
        }

        if (s.RandomChoosedTargets != null)
        {
            targets.AddRange(s.RandomChoosedTargets);
        }

        if (targets.Count == 0)
        {
            Debug.LogWarning("[SkillSingleHit] Target is EMPTY");
            return;
        }

        // ==========================================
        // 공격 애니메이션
        // ==========================================

        if (caster.characterView != null)
        {
            caster.characterView.PlayAttackAnimation();
        }

        // ==========================================
        // 기본 피해량
        // ==========================================

        float cardDamage = s.Entry.intValue;

        // ==========================================
        // 캐릭터 기본 공격력
        // ==========================================

        if (caster.statContainer == null)
        {
            Debug.LogError("[SkillSingleHit] caster.statContainer is NULL");
            return;
        }

        float attack =
            caster.statContainer.GetBaseStat(
                CharacterBaseStatType.Attack
            );

        // ==========================================
        // 힘 버프
        // ==========================================

        float strength =
            caster.statContainer.GetBuff(
                CharacterBuffType.Strength
            );

        // ==========================================
        // 상성 및 대상별 피해 계산
        // ==========================================

        foreach (CharacterVariable target in targets)
        {
            if (target == null || target.is_dead)
                continue;

            if (target.statContainer == null)
            {
                Debug.LogWarning("[SkillSingleHit] target.statContainer is NULL");
                continue;
            }

            if (caster.character_info == null ||
                target.character_info == null)
            {
                Debug.LogWarning("[SkillSingleHit] character_info is NULL");
                continue;
            }

            // 대상 민첩
            float dexterity =
                target.statContainer.GetBuff(
                    CharacterBuffType.Dexterity
                );

            // 상성 배율
            float multipleDamage = 1.0f;

            if (GameRuleManager.Instance == null ||
                GameRuleManager.Instance.Rule == null)
            {
                Debug.LogError("[SkillSingleHit] GameRuleManager is NULL");
                return;
            }

            if (GameRuleManager.Instance.Rule.IsAdvantage(
                caster.character_info.element,
                target.character_info.element))
            {
                multipleDamage =
                    GameRuleManager.Instance.Rule.AdvDmg;
            }
            else if (GameRuleManager.Instance.Rule.IsDisadvantage(
                caster.character_info.element,
                target.character_info.element))
            {
                multipleDamage =
                    GameRuleManager.Instance.Rule.DadvDmg;
            }

            // 강인함
            float toughnessDamage = 1.0f;

            if (target.statContainer.GetBuff(
                CharacterBuffType.Toughness) > 0)
            {
                target.AddBuff(
                    CharacterBuffType.Toughness,
                    -1
                );

                if (target.character_info.element == Element.PHYSIC)
                {
                    toughnessDamage = 0f;
                }
                else
                {
                    toughnessDamage = 0.5f;
                }
            }

            // 최종 피해량
            float damageAmount =
                Mathf.Max(
                    0,
                    (
                        cardDamage
                        + attack
                        + strength
                        - dexterity
                    )
                    * multipleDamage
                    * toughnessDamage
                );

            // 피해 적용
            Debug.Log(
                $"[SkillSingleHit] {caster.character_info.character_name} → " +
                $"{target.character_info.character_name} : {damageAmount} DAMAGE"
            );

            target.TakeDamage(damageAmount);
        }
    }
}
