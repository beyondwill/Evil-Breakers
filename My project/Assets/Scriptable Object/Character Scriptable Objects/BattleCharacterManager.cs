
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.SceneManagement;

public class BattleCharacterManager : MonoBehaviour
{
    public static BattleCharacterManager Instance;

    [SerializeField] private Turn enemySkillName;

    [Header("Character View")]
    [SerializeField] private CharacterView characterViewPrefab;
    [SerializeField] private Transform playerCharacterParent;
    [SerializeField] private Transform enemyCharacterParent;
    [SerializeField] private CharactersStand charactersStand;

    [Header("Battle Character")]
    [SerializeField] private List<CharacterVariable> playerCharacterList = new();
    [SerializeField] private List<CharacterVariable> enemyCharacterList = new();

    [Header("Victory Defeat")]
    private bool battleEnded = false;

    [SerializeField] private GameObject victoryObject;
    [SerializeField] private GameObject defeatObject;

    // test
    public RelicItemInfo r;

    private void Awake()
    {
        Instance = this;
    }

    public void InitializeBattleCharacters()
    {
        playerCharacterList.Clear();
        enemyCharacterList.Clear();

        // 1. 플레이어 생성
        CreatePlayerCharacters();

        // 2. 적 생성
        CreateEnemyCharacters();

        // 3. 모든 캐릭터 배치 완료 후 장비 스킬 발동
        TriggerEquipmentSkills();

        // 4. 전투 시작 패시브 발동
        foreach (CharacterVariable character in playerCharacterList)
        {
            if (character == null || character.is_dead)
                continue;

            character.TriggerPassive(PassiveTriggerType.BattleStart);
        }

        foreach (CharacterVariable character in enemyCharacterList)
        {
            if (character == null || character.is_dead)
                continue;

            character.TriggerPassive(PassiveTriggerType.BattleStart);
        }
    }

    // 장비 효과 발동 함수
    private void TriggerEquipmentSkills()
    {
        foreach (CharacterVariable character in playerCharacterList)
        {
            if (character == null || character.is_dead)
                continue;

            PlayerCharacterVariable player =
                character as PlayerCharacterVariable;

            if (player == null ||
                player.originalPlayerCharacterData == null)
                continue;

            PlayerCharacterData data =
                player.originalPlayerCharacterData;

            if (data.player_equipment_list == null)
                continue;

            foreach (EquipmentSlot slot in data.player_equipment_list)
            {
                if (slot == null ||
                    slot.equipment_info == null)
                    continue;

                EquipmentInfo equipment = slot.equipment_info;

                if (equipment.SkillEntryList == null)
                    continue;

                foreach (SkillEntry entry in equipment.SkillEntryList)
                {
                    if (entry == null ||
                        entry.effect == null)
                        continue;

                    // 장비 스킬 실행
                    CharacterVariable target = player;

                    List<CharacterVariable> randomTargets = EnemyCharacters;

                    SkillContext context = new SkillContext(
                        player,
                        target,
                        randomTargets,
                        entry,
                        (PassiveSkill)null
                    );

                    if (entry.visual != null)
                    {
                        entry.visual.Play(
                            player,
                            new List<CharacterVariable> { player }
                        );
                    }

                    entry.effect.ExecuteEffects(context);

                    Debug.Log(
                        $"[장비 스킬 발동] {equipment.itemName} / {entry.effect.name}"
                    );
                }
            }
        }
    }

    // =====================================================
    // 플레이어 생성
    // =====================================================

    private void CreatePlayerCharacters()
    {
        BattleData battleData =
            DataManager.Instance.GetBattleData;

        for (int i = 0;
             i < battleData.characters_in_battle_data_list.Count;
             i++)
        {
            PlayerCharacterData data =
                battleData.characters_in_battle_data_list[i];

            if (data.current_health == 0)
                continue;

            PlayerCharacterVariable character =
                CreatePlayerCharacter(data, i);

            if (character == null)
                continue;

            playerCharacterList.Add(character);

            CreateCharacterView(character);
        }
    }

    private PlayerCharacterVariable CreatePlayerCharacter(
        PlayerCharacterData data,
        int index)
    {
        if (data == null)
        {
            Debug.LogError(
                $"[BattleCharacterManager] PlayerCharacterData가 NULL! index={index}"
            );

            return null;
        }

        if (data.player_character_info == null)
        {
            Debug.LogError(
                $"[BattleCharacterManager] player_character_info가 NULL! index={index}"
            );

            return null;
        }

        PlayerCharacterVariable character =
            new PlayerCharacterVariable(
                data.player_character_info,
                index,
                data
            );

        character.originalPlayerCharacterData = data;

        character.current_health = data.current_health;

        // =================================================
        // 덱 카드 추가
        // =================================================

        foreach (CardAndLevel cardAndLevelData in data.player_character_deck)
        {
            if (cardAndLevelData == null)
            {
                Debug.LogError(
                    "덱에 NULL 카드 존재 : " +
                    data.player_character_info.character_name
                );

                continue;
            }

            character.deck_card_list.Add(
                new CardVariable(cardAndLevelData)
            );
        }

        // =================================================
        // 덱 카드 순서 랜덤으로 섞기
        // =================================================

        ShuffleDeck(character.deck_card_list);

        // =================================================
        // 장착 장비 패시브 추가
        // =================================================

        AddEquipmentPassives(character, data);

        if (DataManager.Instance.GetMainData.relicItems.Contains(r))
        {
            character.statContainer.AddBuff(CharacterBuffType.Acceleration, 500);
        }

        if (data.player_character_info.initBuffList != null)
        {
            foreach (CharacterBuffValue buff in data.player_character_info.initBuffList)
            {
                if (buff == null)
                    continue;

                if (buff.value == 0)
                    continue;

                character.AddBuff(
                    buff.type,
                    buff.value
                );

                Debug.Log(
                    $"[적 초기 버프] " +
                    $"{buff.type} +{buff.value}"
                );
            }
        }

        return character;
    }

    // =====================================================
    // 장착 장비 패시브 추가
    // =====================================================

    private void AddEquipmentPassives(
        PlayerCharacterVariable character,
        PlayerCharacterData data)
    {
        if (character == null || data == null)
            return;

        if (data.player_equipment_list == null)
            return;

        foreach (EquipmentSlot slot in data.player_equipment_list)
        {
            if (slot == null)
                continue;

            EquipmentInfo equipment = slot.equipment_info;

            if (equipment == null)
                continue;

            if (equipment.passiveSkillDatas == null)
                continue;

            foreach (PassiveSkillData passiveData in equipment.passiveSkillDatas)
            {
                if (passiveData == null)
                    continue;

                character.AddPassive(passiveData);
            }
        }
    }

    // =====================================================
    // 덱 셔플 (Fisher-Yates Shuffle)
    // =====================================================

    private void ShuffleDeck(List<CardVariable> deck)
    {
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            CardVariable temp = deck[i];
            deck[i] = deck[randomIndex];
            deck[randomIndex] = temp;
        }
    }

    // =====================================================
    // 적 생성
    // =====================================================

    private void CreateEnemyCharacters()
    {
        for (int i = 0;
             i < DataManager.Instance.GetBattleData.enemyCharacterList.Count;
             i++)
        {
            EnemyCharacterVariable enemy =
                CreateEnemyCharacter(
                    DataManager.Instance
                        .GetBattleData
                        .enemyCharacterList[i],
                    i
                );

            if (enemy == null)
                continue;

            enemyCharacterList.Add(enemy);

            CreateCharacterView(enemy);
        }
    }

    private EnemyCharacterVariable CreateEnemyCharacter(
        EnemyCharacterInfo info,
        int index)
    {
        if (info == null)
        {
            Debug.LogError(
                $"[BattleCharacterManager] EnemyCharacterInfo가 NULL! index={index}"
            );

            return null;
        }

        EnemyCharacterVariable enemy =
            new EnemyCharacterVariable(
                info,
                index
            );

        // 최대 체력 초기화
        enemy.current_health = enemy.max_health;

        // 초기 버프 적용
        if (info.initBuffList != null)
        {
            foreach (CharacterBuffValue buff in info.initBuffList)
            {
                if (buff == null)
                    continue;

                if (buff.value == 0)
                    continue;

                enemy.AddBuff(
                    buff.type,
                    buff.value
                );

                Debug.Log(
                    $"[적 초기 버프] " +
                    $"{info.character_name} : " +
                    $"{buff.type} +{buff.value}"
                );
            }
        }

        return enemy;
    }

    // =====================================================
    // View 생성
    // =====================================================

    private void CreateCharacterView(CharacterVariable character)
    {
        character.OnDeath += CheckBattleResult;

        Transform parent =
            character.is_player_character
                ? playerCharacterParent
                : enemyCharacterParent;

        CharacterView view =
            Instantiate(
                characterViewPrefab,
                parent
            );

        view.CharacterInit(character);

        charactersStand.AddCharacterView(view);
    }

    // =====================================================
    // 전투 결과
    // =====================================================

    private void CheckBattleResult()
    {
        if (IsAllEnemyDead())
        {
            EndBattle(true);
        }
        else if (IsAllPlayerDead())
        {
            EndBattle(false);
        }
    }

    private bool IsAllEnemyDead()
    {
        foreach (CharacterVariable enemy in enemyCharacterList)
        {
            if (enemy != null && !enemy.is_dead)
                return false;
        }

        return true;
    }

    private bool IsAllPlayerDead()
    {
        foreach (CharacterVariable player in playerCharacterList)
        {
            if (player != null && !player.is_dead)
                return false;
        }

        return true;
    }

    // =====================================================
    // 임시 보상
    // =====================================================

    public InventoryItem item1;
    public InventoryItem item2;
    public InventoryItem item3;

    private void EndBattle(bool win)
    {
        if (battleEnded)
            return;

        battleEnded = true;

        DataManager.Instance
            .GetBattleData
            .leftRewards
            .Add(item1);

        DataManager.Instance
            .GetBattleData
            .leftRewards
            .Add(item2);

        DataManager.Instance
            .GetBattleData
            .leftRewards
            .Add(item3);

        DataManager.Instance
            .GetAllData
            .current_state = CurrentState.BattleEnd;

        DataManager.Instance
            .GetBattleData
            .enemyCharacterList
            .Clear();

        foreach (PlayerCharacterVariable PCV in playerCharacterList)
        {
            if (PCV.originalPlayerCharacterData != null)
            {
                PCV.originalPlayerCharacterData.current_health =
                    (int)PCV.current_health;
            }
        }

        DataManager.Instance.SaveData();

        if (win)
        {
            victoryObject.SetActive(true);

            DOVirtual.DelayedCall(
                2f,
                () =>
                {
                    SceneManager.LoadScene("Map Scene");
                }
            );
        }
        else
        {
            // defeatObject.SetActive(true);

            DOVirtual.DelayedCall(
                1f,
                () =>
                {
                    GameOverManager.Instance.GameOver2();
                }
            );
        }
    }

    // =====================================================
    // Enemy Turn
    // =====================================================

    public void EnemyTurn(EnemyCharacterVariable enemy)
    {
        if (enemy == null)
            return;

        if (enemy.is_dead)
            return;

        // 카드 선택
        // next_card가 이미 지정되어 있다면 랜덤 카드를 뽑지 않는다.
        if (enemy.next_card == null)
        {
            enemy.ChooseRandomCard();
        }

        if (enemy.next_card == null)
        {
            Debug.LogWarning(
                enemy.enemy_character_info.character_name +
                " : 사용할 카드가 없습니다."
            );

            TurnManager.Instance.EndCurrentTurn();

            return;
        }

        CardVariable card = enemy.next_card;

        if (card.original_card_info == null)
        {
            Debug.LogWarning(
                enemy.enemy_character_info.character_name +
                " : 카드 정보가 없습니다."
            );

            enemy.next_card = null;

            TurnManager.Instance.EndCurrentTurn();

            return;
        }

        Debug.Log(
            enemy.enemy_character_info.character_name +
            " → " +
            card.original_card_info.card_name
        );

        ExecuteEnemyCard(enemy);
    }

    // =====================================================
    // 적 카드 실행
    // =====================================================

    private void ExecuteEnemyCard(EnemyCharacterVariable enemy)
    {
        if (enemy == null)
            return;

        CardVariable card = enemy.next_card;

        if (card == null)
        {
            Debug.LogWarning("적이 사용할 카드가 없습니다.");

            TurnManager.Instance.EndCurrentTurn();

            return;
        }

        if (card.original_card_info == null)
        {
            TurnManager.Instance.EndCurrentTurn();

            return;
        }

        // Target
        CharacterVariable target = null;

        CardTarget targetType =
            card.original_card_info.cardTarget;

        // None = 자기 자신
        if (targetType == CardTarget.None)
        {
            target = enemy;
        }
        else
        {
            target = GetEnemyCardTarget(enemy, targetType);

            if (target == null)
            {
                Debug.LogWarning(
                    enemy.enemy_character_info.character_name +
                    " : 카드의 대상이 없습니다."
                );

                enemy.next_card = null;

                TurnManager.Instance.EndCurrentTurn();

                return;
            }
        }

        // Target List
        List<CharacterVariable> targets = new List<CharacterVariable>();

        if (target != null)
        {
            targets.Add(target);
        }

        // 스킬 이름
        enemySkillName.gameObject.SetActive(true);

        enemySkillName.Init(
            card.original_card_info.card_name
        );

        // 0.8초 후 실제 효과
        DOVirtual.DelayedCall(
            0.8f,
            () =>
            {
                if (enemy == null || enemy.is_dead)
                    return;

                if (TurnManager.Instance.CurrentCharacter != enemy)
                    return;

                // 카드 효과 Sequence
                Sequence sequence = DOTween.Sequence();

                foreach (CardEffectEntry entry in card.original_card_info.effects)
                {
                    if (entry == null)
                        continue;

                    // Effect Time
                    sequence.AppendInterval(entry.time);

                    // Visual + Effect
                    sequence.AppendCallback(() =>
                    {
                        // Visual
                        if (entry.visual != null)
                        {
                            entry.visual.Play(
                                enemy,
                                targets
                            );
                        }

                        // Effect
                        if (entry.effect != null)
                        {
                            entry.effect.Execute(
                                enemy,
                                targets,
                                entry,
                                card.original_card_info
                            );
                        }
                    });
                }

                // 모든 Effect 종료
                sequence.OnComplete(() =>
                {
                    if (enemy == null)
                        return;

                    // 로그
                    if (target != null)
                    {
                        Debug.Log(
                            enemy.enemy_character_info.character_name +
                            " → " +
                            card.original_card_info.card_name +
                            " → " +
                            target.character_info.character_name
                        );
                    }
                    else
                    {
                        Debug.Log(
                            enemy.enemy_character_info.character_name +
                            " → " +
                            card.original_card_info.card_name
                        );
                    }

                    // 새로 지정된 카드가 있다면 유지
                    if (enemy.next_card == card)
                    {
                        enemy.next_card = null;
                    }

                    // 턴 종료
                    TurnManager.Instance.EndCurrentTurn();
                });

                sequence.Play();
            }
        );
    }

    // =====================================================
    // 적 카드 타겟 결정
    // =====================================================

    private CharacterVariable GetEnemyCardTarget(
        EnemyCharacterVariable enemy,
        CardTarget targetType)
    {
        if (enemy == null)
            return null;

        List<CharacterVariable> targetList =
            new List<CharacterVariable>();

        // Enemy: 적 입장에서 Enemy = 플레이어
        if (targetType == CardTarget.Enemy)
        {
            foreach (CharacterVariable player in playerCharacterList)
            {
                if (player == null || player.is_dead)
                    continue;

                targetList.Add(player);
            }
        }

        // Ally: 적 입장에서 Ally = 적
        else if (targetType == CardTarget.Ally)
        {
            foreach (CharacterVariable ally in enemyCharacterList)
            {
                if (ally == null || ally.is_dead)
                    continue;

                targetList.Add(ally);
            }
        }

        // Any: 플레이어 + 적
        else if (targetType == CardTarget.Any)
        {
            foreach (CharacterVariable player in playerCharacterList)
            {
                if (player == null || player.is_dead)
                    continue;

                targetList.Add(player);
            }

            foreach (CharacterVariable ally in enemyCharacterList)
            {
                if (ally == null || ally.is_dead)
                    continue;

                targetList.Add(ally);
            }
        }

        // 대상 없음
        if (targetList.Count == 0)
            return null;

        // 랜덤 선택
        int randomIndex = Random.Range(0, targetList.Count);

        return targetList[randomIndex];
    }

    // =====================================================
    // 외부 접근
    // =====================================================

    public List<CharacterVariable> PlayerCharacters
        => playerCharacterList;

    public List<CharacterVariable> EnemyCharacters
        => enemyCharacterList;
}
