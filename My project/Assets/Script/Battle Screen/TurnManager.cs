
using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance;

    // =========================================================
    // Turn Order
    // =========================================================

    private List<CharacterVariable> turnOrderList = new();

    private int currentTurnIndex;

    private Tween turnDelayTween;

    private bool isEndingTurn;

    private bool isCurrentTurnStunned;


    // =========================================================
    // Battle Data
    // =========================================================

    private int initialBattleTime;
    private int currentBattleTime;

    private int initialBattleHorror;
    private int currentBattleHorror;

    private bool isBattleDataInitialized;
    private bool isBattleDataCommitted;

    public int CurrentBattleTime => currentBattleTime;

    public int CurrentBattleHorror => currentBattleHorror;

    public event Action<int, int> OnBattleTimeChanged;


    // =========================================================
    // 외부 이미지
    // =========================================================

    [SerializeField]
    private GameObject PlayerTurn;

    [SerializeField]
    private GameObject EnemyTurn;

    [SerializeField]
    private GameObject turnEndButton;


    // =========================================================
    // Current Character
    // =========================================================

    public CharacterVariable CurrentCharacter
    {
        get;
        private set;
    }


    // =========================================================
    // Round
    // =========================================================

    public int CurrentRound
    {
        get;
        private set;
    } = 1;


    // =========================================================
    // Awake
    // =========================================================

    private void Awake()
    {
        Instance = this;
    }


    // =========================================================
    // Start Battle
    // =========================================================

    public void StartBattle()
    {
        KillTurnTween();

        isEndingTurn = false;
        isCurrentTurnStunned = false;

        InitializeBattleData();

        CreateTurnOrder();

        CurrentRound = 1;

        if (BattleUIManager.Instance != null)
        {
            BattleUIManager.Instance.ShowRound(
                CurrentRound
            );
        }

        turnDelayTween =
            DOVirtual.DelayedCall(
                1f,
                () =>
                {
                    StartTurn();
                }
            );
    }


    // =========================================================
    // Initialize Battle Data
    // =========================================================

    private void InitializeBattleData()
    {
        if (DataManager.Instance == null)
        {
            Debug.LogError(
                "TurnManager : DataManager가 없습니다."
            );

            isBattleDataInitialized = false;
            return;
        }

        BattleData battleData =
            DataManager.Instance.GetBattleData;

        if (battleData == null)
        {
            Debug.LogError(
                "TurnManager : BattleData가 없습니다."
            );

            isBattleDataInitialized = false;
            return;
        }

        // 원본 데이터에서 초기값 복사
        initialBattleTime = battleData.GetTime();
        currentBattleTime = initialBattleTime;

        initialBattleHorror = battleData.GetHorror();
        currentBattleHorror = initialBattleHorror;

        isBattleDataInitialized = true;
        isBattleDataCommitted = false;

        Debug.Log(
            $"[전투 데이터 초기화] " +
            $"시간 : {currentBattleTime} / " +
            $"공포 : {currentBattleHorror}"
        );

        // 초기 시간 UI 갱신
        OnBattleTimeChanged?.Invoke(
            currentBattleTime,
            0
        );
    }


    // =========================================================
    // Commit Battle Data
    // =========================================================

    public void CommitBattleData()
    {
        if (!isBattleDataInitialized)
            return;

        if (isBattleDataCommitted)
            return;

        if (DataManager.Instance == null)
            return;

        BattleData battleData =
            DataManager.Instance.GetBattleData;

        if (battleData == null)
            return;

        // =========================================
        // 전투 중 소모한 시간 반영
        // =========================================

        int timeDifference =
            initialBattleTime - currentBattleTime;

        if (timeDifference > 0)
        {
            battleData.ReduceTime(timeDifference);
        }

        // =========================================
        // 전투 중 변경된 공포 지수 최종값 반영
        // =========================================

        battleData.SetHorror(
            currentBattleHorror
        );

        isBattleDataCommitted = true;

        Debug.Log(
            $"[전투 데이터 저장] " +
            $"시간 : {battleData.GetTime()} / " +
            $"공포 : {battleData.GetHorror()}"
        );
    }


    // =========================================================
    // Create Turn Order
    // =========================================================

    public void CreateTurnOrder()
    {
        turnOrderList.Clear();

        if (BattleCharacterManager.Instance == null)
        {
            Debug.LogError(
                "TurnManager : BattleCharacterManager가 없습니다."
            );

            return;
        }

        turnOrderList.AddRange(
            BattleCharacterManager.Instance.PlayerCharacters
        );

        turnOrderList.AddRange(
            BattleCharacterManager.Instance.EnemyCharacters
        );

        turnOrderList.RemoveAll(
            x => x == null || x.is_dead
        );

        turnOrderList.Sort(
            (a, b) =>
                (b.AttackOrder + b.statContainer.GetBuff(CharacterBuffType.Acceleration))
                .CompareTo(
                    a.AttackOrder + a.statContainer.GetBuff(CharacterBuffType.Acceleration)
                )
        );

        currentTurnIndex = 0;

        if (TurnOrderUIManager.Instance != null)
        {
            TurnOrderUIManager.Instance.RefreshTurnOrder(
                turnOrderList
            );
        }
    }


    // =========================================================
    // Start Turn
    // =========================================================

    public void StartTurn()
    {
        KillTurnTween();

        isEndingTurn = false;
        isCurrentTurnStunned = false;

        if (turnEndButton != null)
        {
            turnEndButton.SetActive(false);
        }

        if (turnOrderList == null ||
            turnOrderList.Count == 0)
        {
            EndBattle();
            return;
        }

        if (currentTurnIndex < 0)
        {
            currentTurnIndex = 0;
        }

        if (currentTurnIndex >= turnOrderList.Count)
        {
            EndRound();
            return;
        }

        while (
            currentTurnIndex < turnOrderList.Count &&
            (
                turnOrderList[currentTurnIndex] == null ||
                turnOrderList[currentTurnIndex].is_dead
            ))
        {
            currentTurnIndex++;
        }

        if (currentTurnIndex >= turnOrderList.Count)
        {
            EndRound();
            return;
        }

        CurrentCharacter =
            turnOrderList[currentTurnIndex];

        if (CurrentCharacter == null)
        {
            EndRound();
            return;
        }

        Debug.Log(
            "현재 턴 : " +
            CurrentCharacter.character_info.character_name
        );

        CurrentCharacter.TriggerPassive(
            PassiveTriggerType.TurnStart
        );

        // Turn Order UI
        if (TurnOrderUIManager.Instance != null)
        {
            TurnOrderUIManager.Instance.SetCurrentTurn(
                CurrentCharacter
            );
        }

        // Character View 현재 턴 표시
        foreach (CharacterVariable character in turnOrderList)
        {
            if (character == null)
                continue;

            if (character.characterView == null)
                continue;

            character.characterView.SetCurrentTurn(
                character == CurrentCharacter
            );
        }

        // Player / Enemy 턴 표시
        if (CurrentCharacter.is_player_character)
        {
            if (PlayerTurn != null)
            {
                PlayerTurn.SetActive(true);
            }
        }
        else
        {
            if (EnemyTurn != null)
            {
                EnemyTurn.SetActive(true);
            }
        }

        // Stun 확인
        int stunCount =
            (int)CurrentCharacter.statContainer.GetBuff(
                CharacterBuffType.Stun
            );

        Debug.Log(
            "[TURN START CHECK] " +
            CurrentCharacter.character_info.character_name +
            " / Stun = " +
            stunCount
        );

        if (stunCount > 0)
        {
            Debug.Log(
                CurrentCharacter.character_info.character_name +
                " : Stun으로 이번 턴 행동을 건너뜁니다."
            );

            isCurrentTurnStunned = true;

            EndCurrentTurn();

            return;
        }

        // 실제 턴 시작
        if (CurrentCharacter.is_player_character)
        {
            StartPlayerTurn();
        }
        else
        {
            StartEnemyTurn();
        }
    }


    // =========================================================
    // Player Turn
    // =========================================================

    private void StartPlayerTurn()
    {
        if (BattleUIManager.Instance != null)
        {
            BattleUIManager.Instance.ResetTurnObjects();
        }

        if (PlayerTurn != null)
        {
            PlayerTurn.SetActive(true);
        }

        if (turnEndButton != null)
        {
            turnEndButton.SetActive(true);
        }

        PlayerCharacterVariable player =
            CurrentCharacter as PlayerCharacterVariable;

        if (player == null)
        {
            Debug.LogError(
                "TurnManager : 현재 캐릭터가 PlayerCharacterVariable이 아닙니다."
            );

            EndCurrentTurn();
            return;
        }

        Debug.Log(
            "플레이어 턴 : " +
            player.character_info.character_name
        );

        if (CardManager.Instance == null)
        {
            Debug.LogError(
                "TurnManager : CardManager가 없습니다."
            );

            EndCurrentTurn();
            return;
        }

        CardManager.Instance.SetCurrentCharacter(
            player
        );

        player.current_energy =
            player.MaxEnergy;

        CardManager.Instance.DrawStartHand(5);
    }


    // =========================================================
    // Enemy Turn
    // =========================================================

    private void StartEnemyTurn()
    {
        if (EnemyTurn != null)
        {
            EnemyTurn.SetActive(true);
        }

        if (turnEndButton != null)
        {
            turnEndButton.SetActive(false);
        }

        if (CurrentCharacter == null)
        {
            Debug.LogError(
                "TurnManager : CurrentCharacter가 없습니다."
            );

            return;
        }

        Debug.Log(
            "적 AI 실행 : " +
            CurrentCharacter.character_info.character_name
        );

        EnemyCharacterVariable enemy =
            CurrentCharacter as EnemyCharacterVariable;

        if (enemy == null)
        {
            Debug.LogError(
                "현재 캐릭터가 EnemyCharacterVariable이 아님"
            );

            EndCurrentTurn();
            return;
        }

        KillTurnTween();

        turnDelayTween =
            DOVirtual.DelayedCall(
                1f,
                () =>
                {
                    if (enemy == null ||
                        enemy.is_dead)
                    {
                        return;
                    }

                    if (CurrentCharacter != enemy)
                    {
                        return;
                    }

                    if (BattleCharacterManager.Instance == null)
                    {
                        Debug.LogError(
                            "BattleCharacterManager가 없습니다."
                        );

                        return;
                    }

                    BattleCharacterManager.Instance.EnemyTurn(
                        enemy
                    );
                }
            );
    }


    // =========================================================
    // End Current Turn
    // =========================================================

    public void EndCurrentTurn()
    {
        Debug.Log(
            $"[TURN END 호출] " +
            $"현재 캐릭터 = " +
            $"{CurrentCharacter?.character_info.character_name}, " +
            $"Index = {currentTurnIndex}, " +
            $"Stunned = {isCurrentTurnStunned}, " +
            $"isEndingTurn = {isEndingTurn}"
        );

        if (isEndingTurn)
        {
            return;
        }

        isEndingTurn = true;

        KillTurnTween();

        CharacterVariable endCharacter =
            CurrentCharacter;

        if (endCharacter == null)
        {
            isEndingTurn = false;

            Debug.LogWarning(
                "TurnManager : 종료할 CurrentCharacter가 없습니다."
            );

            return;
        }

        if (endCharacter.is_player_character)
        {
            if (CardManager.Instance != null)
            {
                CardManager.Instance.DiscardHand();
            }
        }

        turnDelayTween =
            DOVirtual.DelayedCall(
                1f,
                () =>
                {
                    if (BattleUIManager.Instance != null)
                    {
                        BattleUIManager.Instance.MoveTurnObjects();
                    }

                    turnDelayTween =
                        DOVirtual.DelayedCall(
                            1f,
                            () =>
                            {
                                FinishTurn(endCharacter);
                            }
                        );
                }
            );
    }


    // =========================================================
    // Finish Turn
    // =========================================================

    private void FinishTurn(
        CharacterVariable endCharacter)
    {
        if (endCharacter == null)
        {
            isEndingTurn = false;
            isCurrentTurnStunned = false;

            StartTurn();

            return;
        }

        Debug.Log(
            $"[HORROR] 턴 종료 → 현재 전투 공포 : {currentBattleHorror}"
        );

        // Stun 턴이었다면 여기서 Stun 1회 소모
        if (isCurrentTurnStunned)
        {
            Debug.Log(
                endCharacter.character_info.character_name +
                " : Stun 턴 종료 → Stun 1 감소"
            );

            endCharacter.AddBuff(
                CharacterBuffType.Stun,
                -1
            );

            isCurrentTurnStunned = false;
        }

        // 다음 살아있는 캐릭터 찾기
        int oldIndex =
            turnOrderList.IndexOf(endCharacter);

        CharacterVariable nextCharacter = null;

        if (oldIndex >= 0)
        {
            for (
                int i = oldIndex + 1;
                i < turnOrderList.Count;
                i++)
            {
                CharacterVariable character =
                    turnOrderList[i];

                if (character == null)
                    continue;

                if (character.is_dead)
                    continue;

                nextCharacter = character;

                break;
            }
        }

        Debug.Log(
            "[TURN FINISH] " +
            "현재 캐릭터 : " +
            endCharacter.character_info.character_name +
            " / OldIndex : " +
            oldIndex +
            " / Dead : " +
            endCharacter.is_dead +
            " / 다음 캐릭터 : " +
            (
                nextCharacter != null
                    ? nextCharacter.character_info.character_name
                    : "없음"
            )
        );

        if (TurnOrderUIManager.Instance != null)
        {
            TurnOrderUIManager.Instance.RemoveCharacter(
                endCharacter
            );
        }

        RemoveDeadCharacters();

        if (nextCharacter != null)
        {
            int nextIndex =
                turnOrderList.IndexOf(nextCharacter);

            if (nextIndex >= 0)
            {
                currentTurnIndex = nextIndex;

                Debug.Log(
                    "[TURN NEXT] " +
                    "다음 턴 : " +
                    nextCharacter.character_info.character_name +
                    " / Index : " +
                    currentTurnIndex
                );

                isEndingTurn = false;

                StartTurn();

                return;
            }
        }

        Debug.Log(
            "[TURN END] 다음 캐릭터 없음 → 라운드 종료"
        );

        isEndingTurn = false;

        EndRound();
    }


    // =========================================================
    // End Round
    // =========================================================

    private void EndRound()
    {
        KillTurnTween();

        isEndingTurn = false;
        isCurrentTurnStunned = false;

        CurrentCharacter = null;

        CurrentRound++;

        // 전투 중 로컬 시간 감소
        int previousTime = currentBattleTime;

        currentBattleTime--;

        // 전투 중 로컬 공포 증가
        currentBattleHorror += 10;

        Debug.Log(
            $"[ROUND END] " +
            $"Round : {CurrentRound} / " +
            $"Time : {currentBattleTime} / " +
            $"Horror : {currentBattleHorror}"
        );

        // 시간 UI 갱신
        OnBattleTimeChanged?.Invoke(
            currentBattleTime,
            currentBattleTime - previousTime
        );

        CreateTurnOrder();

        if (BattleUIManager.Instance != null)
        {
            BattleUIManager.Instance.ShowRound(
                CurrentRound
            );
        }

        turnDelayTween =
            DOVirtual.DelayedCall(
                2f,
                () =>
                {
                    StartTurn();
                }
            );
    }


    // =========================================================
    // Remove Dead Characters
    // =========================================================

    private void RemoveDeadCharacters()
    {
        turnOrderList.RemoveAll(
            x =>
                x == null ||
                x.is_dead
        );
    }


    // =========================================================
    // Add Character
    // =========================================================

    public void AddCharacter(
        CharacterVariable character)
    {
        if (character == null)
            return;

        if (character.is_dead)
            return;

        if (turnOrderList.Contains(character))
            return;

        turnOrderList.Add(character);
    }


    // =========================================================
    // Remove Character
    // =========================================================

    public void RemoveCharacter(
        CharacterVariable character)
    {
        if (character == null)
            return;

        if (TurnOrderUIManager.Instance != null)
        {
            TurnOrderUIManager.Instance.RemoveCharacter(
                character
            );
        }
    }


    // =========================================================
    // Kill Tween
    // =========================================================

    private void KillTurnTween()
    {
        if (turnDelayTween != null &&
            turnDelayTween.IsActive())
        {
            turnDelayTween.Kill();
        }

        turnDelayTween = null;
    }


    // =========================================================
    // End Battle
    // =========================================================

    private void EndBattle()
    {
        KillTurnTween();

        isEndingTurn = false;
        isCurrentTurnStunned = false;

        CurrentCharacter = null;

        if (turnEndButton != null)
        {
            turnEndButton.SetActive(false);
        }

        Debug.Log(
            "전투 종료"
        );
    }
}
