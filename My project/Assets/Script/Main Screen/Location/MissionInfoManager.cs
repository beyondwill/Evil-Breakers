
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MissionInfoManager : MonoBehaviour
{
    [SerializeField] private Image location_image;

    [SerializeField] private Button strike_button;

    [Header("Hospital")]
    [SerializeField] private HospitalManager hospitalManager;

    [Header("Character UI")]
    [SerializeField] private Transform character_list_content;
    [SerializeField] private Transform party_content;

    [SerializeField] private GameObject character_icon_prefab;

    private const int MAX_CHARACTER_COUNT = 3;

    private List<PlayerCharacterData> selectedCharacters =
        new List<PlayerCharacterData>();

    private Dictionary<IconButton, PlayerCharacterData> characterIcons =
        new Dictionary<IconButton, PlayerCharacterData>();


    public void OnEnable()
    {
        strike_button.interactable = false;
    }


    public void OnDisable()
    {
        strike_button.interactable = false;
    }


    public void ShowMissionInfo(LocationInfo LI)
    {
        if (LI == null)
        {
            Debug.LogError("LocationInfo null");
            return;
        }

        selectedCharacters.Clear();

        RefreshCharacterUI();
    }


    private void RefreshCharacterUI()
    {
        CreateCharacterList();
        CreatePartyList();
    }


    // ========================================
    // 캐릭터 목록 생성
    // ========================================

    private void CreateCharacterList()
    {
        foreach (Transform child in character_list_content)
            Destroy(child.gameObject);

        characterIcons.Clear();

        List<PlayerCharacterData> characterList =
            DataManager.Instance.GetAllData.main_data.player_character_data_list;

        foreach (PlayerCharacterData character in characterList)
        {
            if (selectedCharacters.Contains(character))
                continue;

            GameObject obj = Instantiate(
                character_icon_prefab,
                character_list_content
            );

            IconButton icon = obj.GetComponent<IconButton>();

            if (icon == null)
            {
                Debug.LogError("IconButton 없음");
                continue;
            }

            icon.ButtonInit(
                -1,
                character.player_character_info.icon_background_color,
                character.player_character_info.character_icon,
                true
            );

            characterIcons.Add(icon, character);

            IconButton capturedIcon = icon;


            // 치료 중인 캐릭터
            if (hospitalManager != null &&
                hospitalManager.IsHealing(character))
            {
                icon.SetText("치료 중");
                icon.SetColor(Color.gray);
                icon.ToggleButtonActive(false);

                Debug.Log(
                    $"[Mission UI] 치료 중 캐릭터 생성: " +
                    $"{character.player_character_info.character_name}, " +
                    $"Unselectable Active: {icon.IsUnselectableActive()}, " +
                    $"Instance ID: {icon.GetInstanceID()}"
                );

                continue;
            }


            // 전투 불능 캐릭터
            if (character.current_health <= 0)
            {
                icon.SetText("전투 불능");
                icon.ToggleButtonActive(false);

                Debug.Log(
                    $"[Mission UI] 전투 불능 캐릭터 생성: " +
                    $"{character.player_character_info.character_name}, " +
                    $"Unselectable Active: {icon.IsUnselectableActive()}, " +
                    $"Instance ID: {icon.GetInstanceID()}"
                );

                continue;
            }


            // 일반 캐릭터
            icon.SetText("");
            icon.ToggleButtonActive(true);

            icon.ActionAdd(() =>
            {
                AddCharacter(capturedIcon);
            });
        }
    }


    // ========================================
    // 캐릭터 추가
    // ========================================

    private void AddCharacter(IconButton icon)
    {
        if (!characterIcons.ContainsKey(icon))
            return;

        PlayerCharacterData character =
            characterIcons[icon];

        if (hospitalManager != null &&
            hospitalManager.IsHealing(character))
        {
            Debug.Log("[Mission] 치료 중인 캐릭터는 선택할 수 없습니다.");
            return;
        }

        if (character.current_health <= 0)
        {
            Debug.Log("[Mission] 전투 불능 캐릭터는 선택할 수 없습니다.");
            return;
        }

        if (selectedCharacters.Count >= MAX_CHARACTER_COUNT)
        {
            Debug.Log("최대 3명 선택 가능");
            return;
        }

        selectedCharacters.Add(character);

        strike_button.interactable =
            selectedCharacters.Count > 0;

        RefreshCharacterUI();
    }


    // ========================================
    // 파티 목록 생성
    // ========================================

    private void CreatePartyList()
    {
        foreach (Transform child in party_content)
            Destroy(child.gameObject);

        foreach (PlayerCharacterData character in selectedCharacters)
        {
            GameObject obj = Instantiate(
                character_icon_prefab,
                party_content
            );

            IconButton icon = obj.GetComponent<IconButton>();

            if (icon == null)
            {
                Debug.LogError("IconButton 없음");
                continue;
            }

            icon.ButtonInit(
                -1,
                character.player_character_info.icon_background_color,
                character.player_character_info.character_icon,
                true
            );

            PlayerCharacterData capturedCharacter = character;

            icon.ActionAdd(() =>
            {
                RemoveCharacter(capturedCharacter);
            });
        }
    }


    // ========================================
    // 캐릭터 제거
    // ========================================

    private void RemoveCharacter(PlayerCharacterData character)
    {
        selectedCharacters.Remove(character);

        strike_button.interactable =
            selectedCharacters.Count > 0;

        RefreshCharacterUI();
    }


    // ========================================
    // 선택된 캐릭터 반환
    // ========================================

    public List<PlayerCharacterData> GetSelectedCharacters()
    {
        return selectedCharacters;
    }
}
