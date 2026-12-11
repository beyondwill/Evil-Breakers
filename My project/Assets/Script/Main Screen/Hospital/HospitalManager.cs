
using System.Collections.Generic;
using UnityEngine;

public class HospitalManager : MonoBehaviour
{
    [Header("Hospital Slots")]
    [SerializeField] private IconButton[] hospitalSlotIcons;

    [Header("Character List")]
    [SerializeField] private Transform characterListContent;
    [SerializeField] private CharacterHeal characterPrefab;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color highlightColor = Color.yellow;
    [SerializeField] private Color selectedColor = Color.gray;

    private List<PlayerCharacterData> characterList =
        new List<PlayerCharacterData>();

    // 치료 슬롯에 배정된 캐릭터
    private PlayerCharacterData[] hospitalCharacters;

    // 오른쪽 캐릭터 UI 목록
    private List<CharacterHeal> characterUIList =
        new List<CharacterHeal>();

    // 현재 선택한 캐릭터
    private PlayerCharacterData selectedCharacter;


    // ========================================
    // 초기화
    // ========================================

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (hospitalSlotIcons == null ||
            hospitalSlotIcons.Length == 0)
        {
            Debug.LogError("[Hospital] 병원 슬롯이 연결되지 않았습니다.");
            return;
        }

        if (characterListContent == null || characterPrefab == null)
        {
            Debug.LogError("[Hospital] 캐릭터 목록 UI가 연결되지 않았습니다.");
            return;
        }

        if (DataManager.Instance == null ||
            DataManager.Instance.GetAllData == null ||
            DataManager.Instance.GetAllData.main_data == null)
        {
            Debug.LogError("[Hospital] DataManager 데이터가 없습니다.");
            return;
        }

        hospitalCharacters =
            new PlayerCharacterData[hospitalSlotIcons.Length];

        characterList.Clear();

        characterList.AddRange(
            DataManager.Instance.GetAllData.main_data.player_character_data_list
        );

        ResetSlotColors();

        CreateCharacterList();

        RefreshHospitalSlots();

        Debug.Log("[Hospital] 초기화 완료");
    }


    // ========================================
    // 캐릭터 목록 생성
    // ========================================

    private void CreateCharacterList()
    {
        foreach (Transform child in characterListContent)
        {
            Destroy(child.gameObject);
        }

        characterUIList.Clear();

        foreach (PlayerCharacterData character in characterList)
        {
            if (character == null)
                continue;

            CharacterHeal ui = Instantiate(
                characterPrefab,
                characterListContent
            );

            ui.SetCharacter(
                character,
                OnCharacterSelected,
                IsHealing(character)
            );

            characterUIList.Add(ui);
        }
    }


    // ========================================
    // 캐릭터 선택
    // ========================================

    private void OnCharacterSelected(PlayerCharacterData character)
    {
        if (character == null)
            return;

        Debug.Log(
            $"[Hospital] 캐릭터 선택: {character.player_character_info.character_name}"
        );

        ResetSlotColors();

        selectedCharacter = character;

        foreach (CharacterHeal ui in characterUIList)
        {
            bool isSelected =
                ui.GetCharacterData() == selectedCharacter;

            ui.SetSelected(
                isSelected,
                selectedColor,
                normalColor
            );
        }

        if (NeedsHealing(character) && !IsHealing(character))
        {
            RegisterHospitalSlotEvents();
        }
        else
        {
            if (!NeedsHealing(character))
            {
                Debug.Log("[Hospital] 치료가 필요하지 않은 캐릭터입니다.");
            }
            else if (IsHealing(character))
            {
                Debug.Log("[Hospital] 이미 치료 중인 캐릭터입니다.");
            }
        }
    }


    // ========================================
    // 병원 슬롯 이벤트 등록
    // ========================================

    private void RegisterHospitalSlotEvents()
    {
        if (hospitalSlotIcons == null ||
            hospitalCharacters == null)
            return;

        for (int i = 0; i < hospitalSlotIcons.Length; i++)
        {
            if (hospitalSlotIcons[i] == null)
                continue;

            int index = i;

            hospitalSlotIcons[i].ActionRemove();

            // 이미 캐릭터가 배정된 슬롯
            if (hospitalCharacters[i] != null)
            {
                // 클릭하면 퇴원
                hospitalSlotIcons[i].ActionAdd(() =>
                {
                    OnHospitalSlotClick(index);
                });

                hospitalSlotIcons[i].ToggleButtonActive(true);
                hospitalSlotIcons[i].SetColor(normalColor);

                continue;
            }

            // 빈 슬롯
            if (selectedCharacter != null &&
                NeedsHealing(selectedCharacter) &&
                !IsHealing(selectedCharacter))
            {
                hospitalSlotIcons[i].ActionAdd(() =>
                {
                    OnHospitalSlotClick(index);
                });

                hospitalSlotIcons[i].ToggleButtonActive(true);
                hospitalSlotIcons[i].SetColor(highlightColor);
            }
            else
            {
                hospitalSlotIcons[i].ToggleButtonActive(false);
                hospitalSlotIcons[i].SetColor(normalColor);
            }
        }
    }


    // ========================================
    // 슬롯 이벤트 제거 및 색상 초기화
    // ========================================

    private void ResetSlotColors()
    {
        if (hospitalSlotIcons == null)
            return;

        for (int i = 0; i < hospitalSlotIcons.Length; i++)
        {
            if (hospitalSlotIcons[i] == null)
                continue;

            hospitalSlotIcons[i].ActionRemove();
            hospitalSlotIcons[i].ToggleButtonActive(false);
            hospitalSlotIcons[i].SetColor(normalColor);
        }
    }


    // ========================================
    // 슬롯 클릭
    // ========================================

    private void OnHospitalSlotClick(int index)
    {
        Debug.Log($"[Hospital] 슬롯 클릭됨: {index}");

        if (index < 0 || index >= hospitalCharacters.Length)
        {
            Debug.LogError("[Hospital] 잘못된 슬롯 인덱스입니다.");
            return;
        }

        // ------------------------------------
        // 이미 캐릭터가 있다면 퇴원 처리
        // ------------------------------------

        if (hospitalCharacters[index] != null)
        {
            PlayerCharacterData removedCharacter =
                hospitalCharacters[index];

            hospitalCharacters[index] = null;

            Debug.Log(
                $"[Hospital] {removedCharacter.player_character_info.character_name} 퇴원 완료"
            );

            ResetSlotColors();

            // 슬롯 및 오른쪽 목록 갱신
            RefreshHospitalSlots();
            RefreshCharacterList();

            return;
        }

        // ------------------------------------
        // 빈 슬롯이라면 캐릭터 배정
        // ------------------------------------

        if (selectedCharacter == null)
        {
            Debug.Log("[Hospital] 선택된 캐릭터가 없습니다.");
            return;
        }

        if (!NeedsHealing(selectedCharacter))
        {
            Debug.Log("[Hospital] 치료가 필요하지 않은 캐릭터입니다.");
            ResetSlotColors();
            return;
        }

        if (IsHealing(selectedCharacter))
        {
            Debug.Log("[Hospital] 이미 치료 중인 캐릭터입니다.");
            ResetSlotColors();
            return;
        }

        PlayerCharacterData assignedCharacter = selectedCharacter;

        hospitalCharacters[index] = assignedCharacter;

        Debug.Log(
            $"[Hospital] {assignedCharacter.player_character_info.character_name} " +
            $"슬롯 {index} 배정 완료"
        );

        // 선택 초기화
        selectedCharacter = null;

        ResetSlotColors();

        // UI 갱신
        RefreshHospitalSlots();
        RefreshCharacterList();
        ClearCharacterSelection();
    }


    // ========================================
    // 캐릭터 선택 표시 초기화
    // ========================================

    private void ClearCharacterSelection()
    {
        foreach (CharacterHeal ui in characterUIList)
        {
            ui.SetSelected(
                false,
                selectedColor,
                normalColor
            );
        }
    }


    // ========================================
    // 치료 슬롯 UI 갱신
    // ========================================

    private void RefreshHospitalSlots()
    {
        for (int i = 0; i < hospitalSlotIcons.Length; i++)
        {
            if (hospitalSlotIcons[i] == null)
                continue;

            PlayerCharacterData character =
                hospitalCharacters[i];

            if (character != null)
            {
                hospitalSlotIcons[i].SetCharacterData(character);
            }
            else
            {
                hospitalSlotIcons[i].SetCharacterData(
                    (PlayerCharacterData)null
                );
            }

            hospitalSlotIcons[i].SetSelected(false);
            hospitalSlotIcons[i].SetColor(normalColor);
            hospitalSlotIcons[i].ToggleButtonActive(false);
        }

        // 슬롯 상태에 맞춰 클릭 이벤트 재등록
        RegisterHospitalSlotEvents();
    }


    // ========================================
    // 오른쪽 캐릭터 목록 UI 갱신
    // ========================================

    private void RefreshCharacterList()
    {
        foreach (CharacterHeal ui in characterUIList)
        {
            PlayerCharacterData character =
                ui.GetCharacterData();

            ui.SetHealing(IsHealing(character));
        }
    }


    // ========================================
    // 치료 여부 확인
    // ========================================

    public bool IsHealing(PlayerCharacterData character)
    {
        if (character == null || hospitalCharacters == null)
            return false;

        foreach (PlayerCharacterData hospitalCharacter in hospitalCharacters)
        {
            if (hospitalCharacter == character)
                return true;
        }

        return false;
    }


    // ========================================
    // 치료 필요 여부 확인
    // ========================================

    private bool NeedsHealing(PlayerCharacterData character)
    {
        if (character == null ||
            character.player_character_info == null)
            return false;

        int maxHP = (int)character.player_character_info.GetStatValue(
            CharacterBaseStatType.MaxHealth
        );

        return character.current_health < maxHP;
    }

    // ========================================
    // 전투 진입 시 병원 캐릭터 전체 회복
    // ========================================

    public void HealAllHospitalCharacters()
    {
        if (hospitalCharacters == null)
            return;

        int healedCount = 0;

        foreach (PlayerCharacterData character in hospitalCharacters)
        {
            if (character == null)
                continue;

            if (character.player_character_info == null)
                continue;

            int maxHP = (int)character.player_character_info.GetStatValue(
                CharacterBaseStatType.MaxHealth
            );

            character.current_health = maxHP;

            healedCount++;

            Debug.Log(
                $"[Hospital] {character.player_character_info.character_name} " +
                $"회복 완료: {maxHP}/{maxHP}"
            );
        }

        Debug.Log($"[Hospital] 전체 회복 완료: {healedCount}명");

        // 병원 슬롯 비우기
        for (int i = 0; i < hospitalCharacters.Length; i++)
        {
            hospitalCharacters[i] = null;
        }

        selectedCharacter = null;

        ResetSlotColors();
        RefreshHospitalSlots();
        RefreshCharacterList();
    }
}
