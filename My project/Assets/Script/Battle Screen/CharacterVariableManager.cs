
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CharacterVariableManager : MonoBehaviour
{
    // =========================================================
    // Character List
    // =========================================================

    [Header("Character List")]

    [SerializeField] private GameObject show_and_hide;

    [SerializeField] private Transform scrollview_contents;

    [SerializeField] private GameObject icon_prefab;


    // =========================================================
    // Character Info
    // =========================================================

    [Header("Character Info")]

    [SerializeField] private Image character_image;

    [SerializeField] private TextMeshProUGUI character_name_text;

    [SerializeField] private TextMeshProUGUI character_level_text;


    // =========================================================
    // Character Stats
    // =========================================================

    [Header("Character Stats")]

    [SerializeField] private StatConfig statConfig;

    [SerializeField] private ShowCharacterInfo showCharacterInfoPrefab;

    // 기본 능력치
    [SerializeField] private Transform current_character_info;

    // 장비 능력치
    [SerializeField] private Transform equipment_character_info;


    // =========================================================
    // Player Deck
    // =========================================================

    [Header("Player Deck")]

    [SerializeField] private Transform card_content;

    [SerializeField] private GameObject card_prefab;


    // =========================================================
    // Current Character
    // =========================================================

    private PlayerCharacterData currentPCD;


    // =========================================================
    // Selected Character Icon
    // =========================================================

    private IconButton selectedCharacterIcon;

    private Color selectedColor = Color.red;

    private Color selectedCharacterNormalColor;


    // =========================================================
    // Start
    // =========================================================

    private IEnumerator Start()
    {
        yield return null;

        show_and_hide.SetActive(false);

        ShowPlayerCharacter();
    }


    // =========================================================
    // 초기 화면
    // =========================================================

    public void ShowInit()
    {
        show_and_hide.SetActive(false);

        currentPCD = null;

        selectedCharacterIcon = null;

        ShowPlayerCharacter();
    }


    // =========================================================
    // 캐릭터 목록 표시
    // =========================================================

    public void ShowPlayerCharacter()
    {
        foreach (Transform child in scrollview_contents)
        {
            Destroy(child.gameObject);
        }


        selectedCharacterIcon = null;


        List<PlayerCharacterData> pcdList =
            DataManager.Instance
                .GetAllData
                .battle_data
                .characters_in_battle_data_list;


        foreach (PlayerCharacterData pcd in pcdList)
        {
            if (pcd == null)
                continue;


            GameObject obj =
                Instantiate(
                    icon_prefab,
                    scrollview_contents,
                    false
                );


            IconButton iconButton =
                obj.GetComponent<IconButton>();


            if (iconButton == null)
                continue;


            Color normalColor =
                pcd.player_character_info
                    .icon_background_color;


            iconButton.SetColor(normalColor);


            iconButton.SetImage(
                pcd.player_character_info
                    .character_icon
            );


            PlayerCharacterData capturedPCD = pcd;

            IconButton capturedIcon = iconButton;


            iconButton.ActionAdd(() =>
            {
                // 이전 선택 복구
                if (selectedCharacterIcon != null)
                {
                    selectedCharacterIcon.SetColor(
                        selectedCharacterNormalColor
                    );
                }


                // 현재 선택
                selectedCharacterIcon = capturedIcon;

                selectedCharacterNormalColor = normalColor;

                selectedCharacterIcon.SetColor(selectedColor);


                // 캐릭터 정보 표시
                ShowCharacterInfo(capturedPCD);
            });
        }
    }


    // =========================================================
    // 캐릭터 정보 표시
    // =========================================================

    public void ShowCharacterInfo(PlayerCharacterData pcd)
    {
        if (pcd == null)
            return;


        currentPCD = pcd;


        show_and_hide.SetActive(true);


        // -----------------------------------------------------
        // 캐릭터 기본 정보
        // -----------------------------------------------------

        character_name_text.text =
            pcd.player_character_info.character_name;


        character_level_text.text =
            "Lv." + pcd.player_character_level;


        character_image.sprite =
            pcd.player_character_info.character_full_art;


        // -----------------------------------------------------
        // 캐릭터 능력치
        // -----------------------------------------------------

        ClearCharacterInfo();

        ShowCurrentLevelStats(pcd);

        ShowEquipmentStats(pcd);


        // -----------------------------------------------------
        // 캐릭터 덱
        // -----------------------------------------------------

        ShowCharacterDeck(pcd);
    }


    // =========================================================
    // 캐릭터 정보 UI 초기화
    // =========================================================

    private void ClearCharacterInfo()
    {
        ClearChildren(current_character_info);

        ClearChildren(equipment_character_info);
    }


    // =========================================================
    // 자식 오브젝트 제거
    // =========================================================

    private void ClearChildren(Transform parent)
    {
        if (parent == null)
            return;


        foreach (Transform child in parent)
        {
            Destroy(child.gameObject);
        }
    }


    // =========================================================
    // 현재 레벨 캐릭터 능력치
    // =========================================================

    private void ShowCurrentLevelStats(PlayerCharacterData pcd)
    {
        if (pcd == null)
            return;


        // -----------------------------------------------------
        // 레벨
        // -----------------------------------------------------

        ShowCharacterInfo levelInfo =
            Instantiate(
                showCharacterInfoPrefab,
                current_character_info
            );


        levelInfo.ShowInfo(
            "레벨",
            pcd.player_character_level.ToString()
        );


        // -----------------------------------------------------
        // 기본 능력치
        // -----------------------------------------------------

        int currentLevel =
            pcd.player_character_level;


        foreach (CharacterBaseStatType type
                 in Enum.GetValues(typeof(CharacterBaseStatType)))
        {
            CharacterBaseStatSort stat =
                statConfig.FindBaseStat(type);


            if (stat == null)
                continue;


            float value =
                pcd.player_character_info
                    .GetStatValue(type, currentLevel);


            bool isCardDraw =
                stat.statName == "카드 뽑기 개수";


            if (value == 0f && !isCardDraw)
                continue;


            ShowCharacterInfo info =
                Instantiate(
                    showCharacterInfoPrefab,
                    current_character_info
                );


            info.ShowInfo(
                stat.statName,
                value.ToString()
            );
        }
    }


    // =========================================================
    // 장비 능력치 표시
    // =========================================================

    private void ShowEquipmentStats(PlayerCharacterData pcd)
    {
        if (pcd == null)
            return;


        foreach (CharacterBaseStatType type
                 in Enum.GetValues(typeof(CharacterBaseStatType)))
        {
            CharacterBaseStatSort stat =
                statConfig.FindBaseStat(type);


            if (stat == null)
                continue;


            float value =
                GetEquipmentStat(pcd, type);


            if (value == 0f)
                continue;


            ShowCharacterInfo info =
                Instantiate(
                    showCharacterInfoPrefab,
                    equipment_character_info
                );


            info.ShowInfo(
                stat.statName,
                value.ToString()
            );
        }
    }


    // =========================================================
    // 장착 장비 능력치 합산
    // =========================================================

    private float GetEquipmentStat(
        PlayerCharacterData pcd,
        CharacterBaseStatType type)
    {
        if (pcd == null)
            return 0f;


        float total = 0f;


        foreach (var equipmentSlot in pcd.player_equipment_list)
        {
            if (equipmentSlot == null)
                continue;


            EquipmentInfo equipment =
                equipmentSlot.equipment_info;


            if (equipment == null)
                continue;


            foreach (CharacterBaseStatValue stat
                     in equipment.baseStatList)
            {
                if (stat == null)
                    continue;


                if (stat.type == type)
                {
                    total += stat.value;
                }
            }
        }


        return total;
    }


    // =========================================================
    // 캐릭터 덱 표시
    // =========================================================

    private void ShowCharacterDeck(PlayerCharacterData pcd)
    {
        if (pcd == null)
            return;


        // 기존 카드 제거
        foreach (Transform child in card_content)
        {
            Destroy(child.gameObject);
        }


        // -----------------------------------------------------
        // 캐릭터 덱 가져오기
        // -----------------------------------------------------

        List<CardAndLevel> deck =
            pcd.player_character_deck;


        if (deck == null)
            return;


        // -----------------------------------------------------
        // 카드 생성
        // -----------------------------------------------------

        foreach (CardAndLevel card in deck)
        {
            if (card == null)
                continue;


            GameObject newCard =
                Instantiate(
                    card_prefab,
                    card_content,
                    false
                );


            // -------------------------------------------------
            // CardView
            // -------------------------------------------------

            CardView view =
                newCard.GetComponent<CardView>();


            if (view != null)
            {
                view.CardInit(card);
            }


            // -------------------------------------------------
            // CardInteraction 비활성화
            // -------------------------------------------------

            CardInteraction interaction =
                newCard.GetComponent<CardInteraction>();


            if (interaction != null)
            {
                interaction.enabled = false;
            }
        }
    }
}
