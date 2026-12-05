
using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CharacterVariable
{
    // 변수
    public CharacterInfo character_info;
    public CharacterView characterView;
    public bool is_player_character = true;
    public int character_location_index = -1;
    public bool is_dead = false;

    // 스탯, 패시브
    public CharacterStatContainer statContainer = new();
    public List<PassiveSkill> passiveSkillList = new();

    // 구독 이벤트
    public event Action<int, int> OnHealthChanged;
    public event Action<int, int> OnEnergyChanged;
    public event Action OnDeath;
    public event Action<List<CharacterBuffValue>> OnBuffChanged;

    // 현재 생명력
    public float current_health
    {
        get
        {
            return statContainer.GetRuntimeStat(
                CharacterRuntimeStatType.CurrentHealth
            );
        }

        set
        {
            CharacterRuntimeStatValue stat =
                statContainer.runtimeStatList.Find(
                    x => x.type == CharacterRuntimeStatType.CurrentHealth
                );

            if (stat == null)
            {
                statContainer.runtimeStatList.Add(
                    new CharacterRuntimeStatValue
                    {
                        type = CharacterRuntimeStatType.CurrentHealth,
                        value = value
                    }
                );
            }
            else
            {
                stat.value = value;
            }

            OnHealthChanged?.Invoke(
                (int)current_health,
                (int)max_health
            );
        }
    }

    // 현재 에너지
    public float current_energy
    {
        get
        {
            return statContainer.GetRuntimeStat(
                CharacterRuntimeStatType.CurrentEnergy
            );
        }

        set
        {
            CharacterRuntimeStatValue stat =
                statContainer.runtimeStatList.Find(
                    x => x.type == CharacterRuntimeStatType.CurrentEnergy
                );

            if (stat == null)
            {
                statContainer.runtimeStatList.Add(
                    new CharacterRuntimeStatValue
                    {
                        type = CharacterRuntimeStatType.CurrentEnergy,
                        value = value
                    }
                );
            }
            else
            {
                stat.value = value;
            }

            OnEnergyChanged?.Invoke(
                (int)current_energy,
                (int)MaxEnergy
            );
        }
    }

    // 최대 에너지
    public float MaxEnergy =>
        statContainer.GetBaseStat(
            CharacterBaseStatType.MaxEnergy
        );

    // 최대 생명력
    public float max_health =>
        statContainer.GetBaseStat(
            CharacterBaseStatType.MaxHealth
        );

    // 공격 순서
    public float AttackOrder =>
        statContainer.GetBaseStat(
            CharacterBaseStatType.AttackOrder
        )
        +
        statContainer.GetBuff(
            CharacterBuffType.Acceleration
        );

    // =====================================================
    // 스탯 초기화
    // =====================================================

    public void InitializeStat(
        CharacterInfo info,
        int level = 0)
    {
        if (info == null)
            return;

        if (statContainer.baseStatList == null)
        {
            statContainer.baseStatList =
                new List<CharacterBaseStatValue>();
        }
        else
        {
            statContainer.baseStatList.Clear();
        }

        CharacterLevelStat levelStat =
            info.levelStatList.Find(
                x => x != null && x.level == level
            );

        if (levelStat != null &&
            levelStat.statList != null)
        {
            foreach (CharacterBaseStatValue stat in levelStat.statList)
            {
                if (stat == null)
                    continue;

                statContainer.baseStatList.Add(
                    new CharacterBaseStatValue
                    {
                        type = stat.type,
                        value = stat.value
                    }
                );
            }
        }

        current_health = max_health;
        current_energy = 0;
    }

    // =====================================================
    // Passive 추가
    // =====================================================

    public void AddPassive(
        PassiveSkillData passiveData,
        int index = 1,
        int stack = 1)
    {
        if (passiveData == null)
            return;

        PassiveSkill passive = new PassiveSkill(
            passiveData,
            index,
            stack
        );

        passiveSkillList.Add(passive);

        Debug.Log(
            $"[Passive 추가] {passiveData.skill_name}"
        );

        // 패시브가 추가되는 순간 실행
        ExecutePassiveEffects(
            passive,
            passiveData.startingEffects
        );
    }

    // =====================================================
    // Passive 제거
    // =====================================================

    public void RemovePassive(PassiveSkill passive)
    {
        if (passive == null ||
            passive.passiveSkillData == null)
            return;

        if (!passiveSkillList.Contains(passive))
            return;

        // 패시브가 사라지기 전에 제거 효과 실행
        ExecutePassiveEffects(
            passive,
            passive.passiveSkillData.vanishingEffects
        );

        passiveSkillList.Remove(passive);

        Debug.Log(
            $"[Passive 제거] {passive.passiveSkillData.skill_name}"
        );
    }

    // =====================================================
    // Passive 제거 (데이터 기준)
    // =====================================================

    public void RemovePassive(PassiveSkillData passiveData)
    {
        if (passiveData == null)
            return;

        PassiveSkill passive =
            passiveSkillList.Find(
                x => x != null &&
                     x.passiveSkillData == passiveData
            );

        if (passive == null)
            return;

        RemovePassive(passive);
    }

    // =====================================================
    // Passive Trigger
    // =====================================================


    public void TriggerPassive(
        PassiveTriggerType triggerType,
        float triggerValue = 0)
    {
        if (passiveSkillList == null ||
            passiveSkillList.Count == 0)
            return;

        List<PassiveSkill> triggeredPassives = new();

        foreach (PassiveSkill passive in passiveSkillList)
        {
            if (passive == null ||
                passive.passiveSkillData == null)
                continue;

            PassiveSkillData data = passive.passiveSkillData;

            if (data.triggerType != triggerType)
                continue;

            if (!CheckPassiveConditions(data, triggerValue))
                continue;

            triggeredPassives.Add(passive);
        }

        foreach (PassiveSkill passive in triggeredPassives)
        {
            if (passive == null ||
                !passiveSkillList.Contains(passive))
                continue;

            // 조건 충족 효과 실행
            ExecutePassiveEffects(
                passive,
                passive.passiveSkillData.conditionMeetEffects
            );

            // 중첩 감소 (영구 지속이 아닌 경우)
            if (!passive.passiveSkillData.isPermenant) passive.stack--;

            Debug.Log(
                $"[Passive Stack 감소] " +
                $"{passive.passiveSkillData.skill_name} / " +
                $"Stack={passive.stack}"
            );

            // 중첩이 0 이하라면 제거
            if (passive.stack <= 0)
            {
                RemovePassive(passive);
            }
        }
    }


    // =====================================================
    // Passive Condition 검사
    // =====================================================

    private bool CheckPassiveConditions(
        PassiveSkillData passive,
        float triggerValue)
    {
        if (passive == null)
            return false;

        if (passive.activeConditionList == null ||
            passive.activeConditionList.Count == 0)
            return true;

        foreach (PassiveCondition condition in passive.activeConditionList)
        {
            if (condition == null)
                continue;

            float currentValue =
                GetPassiveConditionValue(
                    condition.conditionType,
                    triggerValue
                );

            bool result =
                CheckPassiveCondition(
                    currentValue,
                    condition.compareType,
                    condition.value
                );

            Debug.Log(
                $"[Passive Condition] " +
                $"{passive.skill_name} / " +
                $"Type={condition.conditionType} / " +
                $"Current={currentValue} / " +
                $"Compare={condition.compareType} / " +
                $"Value={condition.value} / " +
                $"Result={result}"
            );

            if (!result)
                return false;
        }

        return true;
    }

    // =====================================================
    // Passive Condition 값
    // =====================================================

    private float GetPassiveConditionValue(
        PassiveConditionType conditionType,
        float triggerValue)
    {
        switch (conditionType)
        {
            case PassiveConditionType.HP:
                return current_health;

            case PassiveConditionType.Turn:
                return 0;

            case PassiveConditionType.Round:
                if (TurnManager.Instance == null)
                    return 0;

                return TurnManager.Instance.CurrentRound;

            case PassiveConditionType.DamageTaken:
            case PassiveConditionType.ManaSpent:
            case PassiveConditionType.CardsPlayedThisTurn:
                return triggerValue;
        }

        return 0;
    }

    // =====================================================
    // Passive Condition 비교
    // =====================================================

    private bool CheckPassiveCondition(
        float currentValue,
        PassiveCompareType compareType,
        float conditionValue)
    {
        switch (compareType)
        {
            case PassiveCompareType.Equal:
                return Mathf.Approximately(
                    currentValue,
                    conditionValue
                );

            case PassiveCompareType.Greater:
                return currentValue > conditionValue;

            case PassiveCompareType.GreaterEqual:
                return currentValue >= conditionValue;

            case PassiveCompareType.Less:
                return currentValue < conditionValue;

            case PassiveCompareType.LessEqual:
                return currentValue <= conditionValue;
        }

        return false;
    }

    // =====================================================
    // Passive Effect 목록 실행
    // =====================================================

    private void ExecutePassiveEffects(
        PassiveSkill passive,
        List<SkillEntry> effects)
    {
        if (passive == null ||
            passive.passiveSkillData == null)
            return;

        if (effects == null || effects.Count == 0)
            return;

        Debug.Log(
            $"[Passive Effect 실행] " +
            $"{passive.passiveSkillData.skill_name} / " +
            $"EffectCount={effects.Count}"
        );

        for (int i = 0; i < passive.index; i++)
        {
            foreach (SkillEntry entry in effects)
            {
                if (entry == null ||
                    entry.effect == null)
                    continue;

                ExecutePassiveEffect(passive, entry);
            }
        }
    }

    // =====================================================
    // Passive Skill Effect 실행
    // =====================================================

    private void ExecutePassiveEffect(
        PassiveSkill passive,
        SkillEntry entry)
    {
        if (passive == null || entry == null)
            return;

        CharacterVariable skillTarget = null;

        List<CharacterVariable> randomTargets = new();

        switch (entry.target)
        {
            case SkillTargetSort.None:
                break;

            case SkillTargetSort.Self:
                skillTarget = this;
                break;

            case SkillTargetSort.SelectedTarget:
                // 패시브에는 선택 대상이 없으므로 자기 자신
                skillTarget = this;
                break;

            case SkillTargetSort.Random:
                // 전투 중 살아있는 캐릭터 중 무작위 선택
                List<CharacterVariable> targetList = new();

                if (BattleCharacterManager.Instance != null)
                {
                    AddAliveCharacters(
                        targetList,
                        BattleCharacterManager.Instance.PlayerCharacters
                    );

                    AddAliveCharacters(
                        targetList,
                        BattleCharacterManager.Instance.EnemyCharacters
                    );
                }

                if (targetList.Count > 0)
                {
                    int randomIndex =
                        UnityEngine.Random.Range(
                            0,
                            targetList.Count
                        );

                    randomTargets.Add(
                        targetList[randomIndex]
                    );
                }

                break;
        }

        SkillContext context = new SkillContext(
            this,
            skillTarget,
            randomTargets,
            entry,
            passive
        );

        // 시각 효과 대상
        List<CharacterVariable> visualTargets = new();

        if (skillTarget != null)
            visualTargets.Add(skillTarget);

        visualTargets.AddRange(randomTargets);

        if (entry.visual != null)
        {
            entry.visual.Play(
                this,
                visualTargets
            );
        }

        // 실제 스킬 효과
        entry.effect.ExecuteEffects(context);

        Debug.Log(
            $"[Passive Effect Execute] " +
            $"{passive.passiveSkillData.skill_name} / " +
            $"Index={passive.index} / " +
            $"Stack={passive.stack}"
        );
    }

    // =====================================================
    // 살아있는 캐릭터 추가
    // =====================================================

    private void AddAliveCharacters(
        List<CharacterVariable> targetList,
        List<CharacterVariable> characters)
    {
        if (characters == null)
            return;

        foreach (CharacterVariable character in characters)
        {
            if (character == null || character.is_dead)
                continue;

            targetList.Add(character);
        }
    }

    // =====================================================
    // 버프 추가
    // =====================================================

    public void AddBuff(
        CharacterBuffType type,
        float value = 1f)
    {
        Debug.Log(
            $"[CharacterVariable] AddBuff : {type} / {value}"
        );

        statContainer.AddBuff(type, value);

        CharacterBuffValue buff =
            statContainer.buffList.Find(
                x => x.type == type
            );

        if (buff != null &&
            Mathf.Approximately(buff.value, 0))
        {
            statContainer.buffList.Remove(buff);

            Debug.Log(
                $"[CharacterVariable] 버프 제거 : {type}"
            );
        }

        OnBuffChanged?.Invoke(statContainer.buffList);
    }

    // =====================================================
    // 버프 제거
    // =====================================================

    public void RemoveBuff(CharacterBuffType type)
    {
        CharacterBuffValue buff =
            statContainer.buffList.Find(
                x => x.type == type
            );

        if (buff == null)
            return;

        statContainer.buffList.Remove(buff);

        Debug.Log(
            $"[CharacterVariable] 버프 제거 : {type}"
        );

        OnBuffChanged?.Invoke(statContainer.buffList);
    }

    // =====================================================
    // 피해
    // =====================================================

    public virtual void TakeDamage(float damage)
    {
        if (is_dead)
            return;

        if (damage < 0)
            damage = 0;

        current_health =
            Mathf.Max(
                0,
                current_health - Mathf.Ceil(damage)
            );

        if (characterView != null)
        {
            characterView.TakeDamage(
                (int)Mathf.Ceil(damage),
                current_health <= 0
            );
        }

        TriggerPassive(
            PassiveTriggerType.Damaged,
            damage
        );

        if (current_health <= 0)
        {
            Die();
        }

        if (this is PlayerCharacterVariable)
        {
            DataManager.Instance
                .GetBattleData
                .AddHorror(3);
        }
    }

    // =====================================================
    // 회복
    // =====================================================

    public virtual void Heal(float amount)
    {
        if (is_dead)
            return;

        if (amount <= 0)
            return;

        current_health =
            Mathf.Min(
                max_health,
                current_health + amount
            );
    }

    // =====================================================
    // 사망
    // =====================================================

    protected virtual void Die()
    {
        if (is_dead)
            return;

        is_dead = true;

        TriggerPassive(PassiveTriggerType.Death);

        OnDeath?.Invoke();

        if (TurnManager.Instance != null &&
            TurnManager.Instance.CurrentCharacter == this)
        {
            TurnManager.Instance.EndCurrentTurn();
        }

        if (this is EnemyCharacterVariable)
        {
            DataManager.Instance
                .GetBattleData
                .AddHorror(-10);
        }
    }
}


// =========================================================
// Player Character
// =========================================================

[System.Serializable]
public class PlayerCharacterVariable : CharacterVariable
{
    public PlayerCharacterInfo player_character_info;

    public PlayerCharacterData originalPlayerCharacterData;

    public List<CardVariable> hand_card_list = new();
    public List<CardVariable> graveyard_card_list = new();
    public List<CardVariable> deck_card_list = new();

    public int stress_count = 0;

    // =====================================================
    // Constructor
    // =====================================================

    public PlayerCharacterVariable(
        PlayerCharacterInfo PCI,
        int index,
        PlayerCharacterData data)
    {
        is_player_character = true;
        character_location_index = index;
        character_info = PCI;
        player_character_info = PCI;
        originalPlayerCharacterData = data;

        InitializeStat(
            PCI,
            data != null
                ? data.player_character_level
                : 0
        );

        ApplyEquipmentStats(data);

        // 캐릭터 고유 패시브 추가
        if (PCI != null &&
            PCI.passiveSkillList != null)
        {
            foreach (PassiveSkillData passiveData in PCI.passiveSkillList)
            {
                if (passiveData == null)
                    continue;

                AddPassive(passiveData);
            }
        }
    }

    // =====================================================
    // 장비 스탯
    // =====================================================

    private void ApplyEquipmentStats(
        PlayerCharacterData data)
    {
        if (data == null)
            return;

        if (data.player_equipment_list == null)
            return;

        foreach (EquipmentSlot slot in data.player_equipment_list)
        {
            if (slot == null)
                continue;

            if (slot.equipment_info == null)
                continue;

            EquipmentInfo equipment = slot.equipment_info;

            if (equipment.baseStatList == null)
                continue;

            statContainer.MergeBaseStatList(
                equipment.baseStatList
            );

            Debug.Log(
                $"장비 스탯 적용 : {equipment.itemName}"
            );
        }
    }
}


// =========================================================
// Enemy Character
// =========================================================

[System.Serializable]
public class EnemyCharacterVariable : CharacterVariable
{
    public EnemyCharacterInfo enemy_character_info;

    public List<CardVariable> enemy_card_list = new();

    public CardVariable next_card;

    public int target_index = -1;

    // =====================================================
    // Constructor
    // =====================================================

    public EnemyCharacterVariable(
        EnemyCharacterInfo ECI,
        int index)
    {
        is_player_character = false;
        character_location_index = index;
        character_info = ECI;
        enemy_character_info = ECI;

        InitializeStat(ECI);

        // 적 고유 패시브 추가
        if (ECI != null &&
            ECI.passiveSkillList != null)
        {
            foreach (PassiveSkillData passiveData in ECI.passiveSkillList)
            {
                if (passiveData == null)
                    continue;

                AddPassive(passiveData);
            }
        }

        // Enemy Card
        if (ECI.enemy_card_info_list != null)
        {
            foreach (CardData card in ECI.enemy_card_info_list)
            {
                if (card == null)
                {
                    Debug.LogError(
                        "적 카드 목록에 NULL 카드 존재 : " +
                        ECI.character_name
                    );

                    continue;
                }

                enemy_card_list.Add(
                    new CardVariable(card)
                );
            }
        }
    }

    // =====================================================
    // 랜덤 카드
    // =====================================================

    public void ChooseRandomCard()
    {
        if (next_card != null)
            return;

        if (enemy_card_list.Count == 0)
        {
            next_card = null;

            Debug.LogWarning(
                enemy_character_info.character_name +
                " : 사용할 카드가 없음"
            );

            return;
        }

        int randomIndex =
            UnityEngine.Random.Range(
                0,
                enemy_card_list.Count
            );

        next_card = enemy_card_list[randomIndex];
    }

    // =====================================================
    // 랜덤 타겟
    // =====================================================

    public void ChooseRandomTarget(
        List<CharacterVariable> playerCharacters,
        List<CharacterVariable> enemyCharacters)
    {
        target_index = -1;

        if (next_card == null)
            return;

        if (next_card.original_card_info == null)
            return;

        CardTarget targetType =
            next_card.original_card_info.cardTarget;

        if (targetType == CardTarget.None)
        {
            target_index = -1;
            return;
        }

        List<CharacterVariable> targetList = new();

        if (targetType == CardTarget.Enemy)
        {
            AddAliveCharacters(targetList, playerCharacters);
        }
        else if (targetType == CardTarget.Ally)
        {
            AddAliveCharacters(targetList, enemyCharacters);
        }
        else if (targetType == CardTarget.Any)
        {
            AddAliveCharacters(targetList, playerCharacters);
            AddAliveCharacters(targetList, enemyCharacters);
        }

        if (targetList.Count == 0)
        {
            target_index = -1;
            return;
        }

        int randomIndex =
            UnityEngine.Random.Range(
                0,
                targetList.Count
            );

        CharacterVariable target = targetList[randomIndex];

        target_index = target.character_location_index;
    }

    // =====================================================
    // 살아있는 캐릭터 추가
    // =====================================================

    private void AddAliveCharacters(
        List<CharacterVariable> targetList,
        List<CharacterVariable> characters)
    {
        if (characters == null)
            return;

        foreach (CharacterVariable character in characters)
        {
            if (character == null || character.is_dead)
                continue;

            targetList.Add(character);
        }
    }
}
