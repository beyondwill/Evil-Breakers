
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerCharacterManager : MonoBehaviour
{
    [SerializeField] private StatConfig statConfig;

    [Header("Character Info")]
    [SerializeField] private ShowCharacterInfo showCharacterInfoPrefab;

    [SerializeField] private Transform current_character_info;
    [SerializeField] private Transform next_level_character_info;
    [SerializeField] private Transform equipment_character_info;

    [Header("Equipment Slot")]
    [SerializeField] private List<IconButton> equipment_button_list;

    [SerializeField] private IconButton equipment_current_button;
    [SerializeField] private IconButton equipment_nextlevel_button;

    [SerializeField] private Button upgradeButton;

    [Header("Equipment Window")]
    [SerializeField] private GameObject equipment_window;
    [SerializeField] private GameObject equipmentContent;
    [SerializeField] private GameObject equipments;
    [SerializeField] private GameObject upgrades;

    [Header("Character")]
    [SerializeField] private Image character_image;
    [SerializeField] private TextMeshProUGUI player_character_name_text;
    [SerializeField] private TextMeshProUGUI player_character_level_text;
    [SerializeField] private TextMeshProUGUI wrongText;

    [Header("Character List")]
    [SerializeField] private GameObject show_and_hide;
    [SerializeField] private GameObject scrollview_contents;

    [Header("Prefab")]
    [SerializeField] private GameObject icon_prefab;
    [SerializeField] private Sprite no_equipment_icon;

    [Header("Equipment Detail UI")]
    [SerializeField] private GameObject equipment_info_window;

    private PlayerCharacterData currentCharacter;

    // 0 = 무기, 1 = 방어구, 2 이상 = 장신구
    private int selectedEquipmentSlot = -1;

    private EquipmentInfo nextUpgradeEquipment;

    private bool canUpgrade = false;

    public PlayerCharacterData et;

    private void Start()
    {
        // 처음 열었을 때 캐릭터 정보 숨김
        show_and_hide.SetActive(false);

        // 장비 관련 창 숨김
        equipment_window.SetActive(false);
        equipment_info_window.SetActive(false);

        equipments.SetActive(false);
        upgrades.SetActive(false);

        // 캐릭터 스탯 정보 영역 숨김
        current_character_info.gameObject.SetActive(false);
        next_level_character_info.gameObject.SetActive(false);
        equipment_character_info.gameObject.SetActive(false);

        InitEquipmentButton();
        InitUpgradeButton();

        ShowEquipmentList();
        ShowPlayerCharacter();

        if (upgradeButton != null)
            upgradeButton.interactable = false;

        HideWrongText();

        if (wrongText != null)
            wrongText.raycastTarget = false;
    }

    public void ShowInit()
    {
        show_and_hide.SetActive(false);

        equipment_window.SetActive(false);
        equipment_info_window.SetActive(false);

        equipments.SetActive(false);
        upgrades.SetActive(false);

        current_character_info.gameObject.SetActive(false);
        next_level_character_info.gameObject.SetActive(false);
        equipment_character_info.gameObject.SetActive(false);

        currentCharacter = null;
        selectedEquipmentSlot = -1;

        ShowPlayerCharacter();
    }

    private void InitUpgradeButton()
    {
        if (upgradeButton == null)
            return;

        upgradeButton.onClick.RemoveListener(UpgradeEquipment);
        upgradeButton.onClick.AddListener(UpgradeEquipment);
    }

    private void ClearCharacterInfo()
    {
        ClearChildren(current_character_info);
        ClearChildren(equipment_character_info);
        ClearChildren(next_level_character_info);
    }

    private void ClearChildren(Transform parent)
    {
        if (parent == null)
            return;

        foreach (Transform child in parent)
            Destroy(child.gameObject);
    }

    private void InitEquipmentButton()
    {
        for (int i = 0; i < equipment_button_list.Count; i++)
        {
            int index = i;

            equipment_button_list[i].ActionAdd(() =>
            {
                SelectEquipmentSlot(index);
                ShowEquipmentInfo(index);
            });
        }
    }

    private void ShowEquipmentInfo(int slot)
    {
        if (currentCharacter == null)
            return;

        if (slot < 0 ||
            slot >= currentCharacter.player_equipment_list.Count)
            return;

        if (slot <= 1)
            return;

        EquipmentInfo equipment =
            currentCharacter.player_equipment_list[slot].equipment_info;

        if (equipment == null)
            return;

        equipment_info_window.SetActive(true);

        Debug.Log(equipment.name);
    }

    public void ShowPlayerCharacter()
    {
        foreach (Transform child in scrollview_contents.transform)
            Destroy(child.gameObject);

        List<PlayerCharacterData> list =
            DataManager.Instance.GetAllData.main_data.player_character_data_list;

        foreach (PlayerCharacterData PCD in list)
        {
            GameObject obj =
                Instantiate(icon_prefab, scrollview_contents.transform, false);

            IconButton icon = obj.GetComponent<IconButton>();

            icon.SetColor(PCD.player_character_info.icon_background_color);
            icon.SetImage(PCD.player_character_info.character_icon);

            PlayerCharacterData captured = PCD;

            icon.ActionAdd(() =>
            {
                ShowCharacterInfo(captured);
            });
        }
    }

    public void ShowCharacterInfo(PlayerCharacterData PCD)
    {
        ClearCharacterInfo();

        currentCharacter = PCD;

        show_and_hide.SetActive(true);
        equipment_info_window.SetActive(true);

        // 숨겨 두었던 스탯 정보 영역 표시
        current_character_info.gameObject.SetActive(true);
        next_level_character_info.gameObject.SetActive(true);
        equipment_character_info.gameObject.SetActive(true);

        player_character_name_text.text =
            PCD.player_character_info.character_name;

        player_character_level_text.text =
            "Lv." + PCD.player_character_level;

        character_image.sprite =
            PCD.player_character_info.character_full_art;

        ShowCurrentLevelStats(PCD);
        ShowEquipmentStats();
        ShowNextLevelStats(PCD);
        ShowEquippedEquipment();

        SelectEquipmentSlot(0, false);
    }

    public void ShowCharacterInfo()
    {
        ShowCharacterInfo(et);
    }

    private void ShowCurrentLevelStats(PlayerCharacterData PCD)
    {
        ShowCharacterInfo currentLevelInfo =
            Instantiate(showCharacterInfoPrefab, current_character_info);

        currentLevelInfo.ShowInfo(
            "레벨",
            PCD.player_character_level.ToString());

        int currentLevel = PCD.player_character_level;

        foreach (CharacterBaseStatType type in
                 Enum.GetValues(typeof(CharacterBaseStatType)))
        {
            CharacterBaseStatSort stat = statConfig.FindBaseStat(type);

            if (stat == null)
                continue;

            float value =
                PCD.player_character_info.GetStatValue(type, currentLevel);

            bool isCardDraw = stat.statName == "카드 뽑기 개수";

            if (value == 0f || isCardDraw)
                continue;

            ShowCharacterInfo SCI =
                Instantiate(showCharacterInfoPrefab, current_character_info);

            SCI.ShowInfo(stat.statName, value.ToString());
        }
    }

    private void ShowEquipmentStats()
    {
        if (currentCharacter == null)
            return;

        foreach (CharacterBaseStatType type in
                 Enum.GetValues(typeof(CharacterBaseStatType)))
        {
            CharacterBaseStatSort stat = statConfig.FindBaseStat(type);

            if (stat == null)
                continue;

            float equipmentValue = GetEquipmentStat(type);

            if (equipmentValue == 0f)
                continue;

            ShowCharacterInfo SCI =
                Instantiate(showCharacterInfoPrefab, equipment_character_info);

            SCI.ShowInfo(stat.statName, equipmentValue.ToString());
        }
    }

    private float GetEquipmentStat(CharacterBaseStatType type)
    {
        if (currentCharacter == null)
            return 0f;

        float total = 0f;

        foreach (var equipmentSlot in currentCharacter.player_equipment_list)
        {
            if (equipmentSlot == null)
                continue;

            EquipmentInfo equipment = equipmentSlot.equipment_info;

            if (equipment == null)
                continue;

            foreach (CharacterBaseStatValue stat in equipment.baseStatList)
            {
                if (stat == null)
                    continue;

                if (stat.type == type)
                    total += stat.value;
            }
        }

        return total;
    }

    private void ShowNextLevelStats(PlayerCharacterData PCD)
    {
        ShowCharacterInfo nextLevelInfo =
            Instantiate(showCharacterInfoPrefab, next_level_character_info);

        nextLevelInfo.ShowInfo(
            "레벨",
            (PCD.player_character_level + 1).ToString());

        int nextLevel = PCD.player_character_level + 1;

        foreach (CharacterBaseStatType type in
                 Enum.GetValues(typeof(CharacterBaseStatType)))
        {
            CharacterBaseStatSort stat = statConfig.FindBaseStat(type);

            if (stat == null)
                continue;

            float value =
                PCD.player_character_info.GetStatValue(type, nextLevel);

            bool isCardDraw = stat.statName == "카드 뽑기 개수";

            if (value == 0f || isCardDraw)
                continue;

            ShowCharacterInfo SCI =
                Instantiate(showCharacterInfoPrefab, next_level_character_info);

            SCI.ShowInfo(stat.statName, value.ToString());
        }
    }

    private void ShowEquippedEquipment()
    {
        if (currentCharacter == null)
            return;

        for (int i = 0; i < equipment_button_list.Count; i++)
        {
            if (i >= currentCharacter.player_equipment_list.Count)
                continue;

            EquipmentInfo equipment =
                currentCharacter.player_equipment_list[i].equipment_info;

            if (equipment == null)
                equipment_button_list[i].SetImage(no_equipment_icon);
            else
                equipment_button_list[i].SetImage(equipment.icon);

            ItemTooltipTrigger tooltip =
                equipment_button_list[i].GetComponent<ItemTooltipTrigger>();

            if (tooltip != null)
                tooltip.SetItem(equipment);

            equipment_button_list[i].ToggleButtonActive(true);

            if (i == selectedEquipmentSlot && equipment_window.activeSelf)
                equipment_button_list[i].SetColor(Color.red);
            else
                equipment_button_list[i].SetColor(Color.black);
        }
    }

    private void SelectEquipmentSlot(int slot, bool pickup = true)
    {
        if (currentCharacter == null)
            return;

        if (slot < 0 ||
            slot >= currentCharacter.player_equipment_list.Count)
            return;

        EquipmentInfo currentEquipment =
            currentCharacter.player_equipment_list[slot].equipment_info;

        if (selectedEquipmentSlot == slot &&
            pickup &&
            currentEquipment != null)
        {
            UnequipEquipment(slot);
            return;
        }

        selectedEquipmentSlot = slot;

        equipment_window.SetActive(true);
        equipments.SetActive(true);
        equipment_info_window.SetActive(true);

        upgrades.SetActive(false);
        HideNextUpgradeEquipment();

        ShowEquipmentList();
        ShowEquippedEquipment();
    }

    private EquipmentType GetEquipmentTypeForSlot(int slot)
    {
        if (slot == 0)
            return EquipmentType.Weapon;

        if (slot == 1)
            return EquipmentType.Armor;

        if (slot >= 2)
            return EquipmentType.Accessory;

        return EquipmentType.None;
    }

    private void ShowUpgradeInfo(int slot)
    {
        canUpgrade = false;
        nextUpgradeEquipment = null;

        if (upgradeButton != null)
            upgradeButton.interactable = false;

        HideWrongText();

        if (currentCharacter == null)
        {
            HideNextUpgradeEquipment();
            return;
        }

        if (slot < 0 || slot > 1)
        {
            HideNextUpgradeEquipment();
            return;
        }

        if (equipment_current_button == null ||
            equipment_nextlevel_button == null)
            return;

        EquipmentInfo currentEquipment =
            currentCharacter.player_equipment_list[slot].equipment_info;

        if (currentEquipment == null)
        {
            HideNextUpgradeEquipment();
            return;
        }

        equipment_current_button.gameObject.SetActive(true);
        equipment_current_button.SetImage(currentEquipment.icon);

        ItemTooltipTrigger currentTooltip =
            equipment_current_button.GetComponent<ItemTooltipTrigger>();

        if (currentTooltip != null)
            currentTooltip.SetItem(currentEquipment);

        List<ItemData> itemList;

        if (slot == 0)
            itemList = currentCharacter.player_character_info.weaponItemDataList;
        else
            itemList = currentCharacter.player_character_info.armorItemDataList;

        if (itemList == null || itemList.Count == 0)
        {
            HideNextUpgradeEquipment();
            return;
        }

        int currentIndex = FindItemIndex(itemList, currentEquipment);

        if (currentIndex == -1)
        {
            HideNextUpgradeEquipment();
            return;
        }

        int nextIndex = currentIndex + 1;

        if (nextIndex >= itemList.Count)
        {
            HideNextUpgradeEquipment();
            return;
        }

        ItemData nextItem = itemList[nextIndex];

        if (nextItem == null)
        {
            HideNextUpgradeEquipment();
            return;
        }

        EquipmentInfo nextEquipment = nextItem as EquipmentInfo;

        if (nextEquipment == null)
        {
            HideNextUpgradeEquipment();
            return;
        }

        nextUpgradeEquipment = nextEquipment;

        equipment_nextlevel_button.gameObject.SetActive(true);
        equipment_nextlevel_button.SetImage(nextEquipment.icon);

        ItemTooltipTrigger nextTooltip =
            equipment_nextlevel_button.GetComponent<ItemTooltipTrigger>();

        if (nextTooltip != null)
            nextTooltip.SetItem(nextEquipment);

        Button nextEquipmentButton =
            equipment_nextlevel_button.GetComponent<Button>();

        if (nextEquipmentButton != null)
            nextEquipmentButton.interactable = true;

        int nextEquipmentLevel = nextIndex + 1;

        if (currentCharacter.player_character_level >= nextEquipmentLevel)
        {
            canUpgrade = true;

            if (upgradeButton != null)
                upgradeButton.interactable = true;

            HideWrongText();
        }
        else
        {
            canUpgrade = false;

            if (upgradeButton != null)
                upgradeButton.interactable = false;

            ShowWrongText("레벨이 부족합니다.");
        }
    }

    private void ShowWrongText(string message)
    {
        if (wrongText == null)
            return;

        wrongText.text = message;
        wrongText.gameObject.SetActive(true);
        wrongText.raycastTarget = false;
    }

    private void HideWrongText()
    {
        if (wrongText == null)
            return;

        wrongText.text = "";
        wrongText.gameObject.SetActive(false);
        wrongText.raycastTarget = false;
    }

    private void HideNextUpgradeEquipment()
    {
        canUpgrade = false;
        nextUpgradeEquipment = null;

        if (equipment_nextlevel_button != null)
        {
            equipment_nextlevel_button.gameObject.SetActive(false);

            ItemTooltipTrigger tooltip =
                equipment_nextlevel_button.GetComponent<ItemTooltipTrigger>();

            if (tooltip != null)
                tooltip.SetItem(null);
        }

        if (upgradeButton != null)
            upgradeButton.interactable = false;

        HideWrongText();
    }

    private int FindItemIndex(
        List<ItemData> itemList,
        EquipmentInfo currentEquipment)
    {
        if (itemList == null || currentEquipment == null)
            return -1;

        for (int i = 0; i < itemList.Count; i++)
        {
            if (itemList[i] == currentEquipment)
                return i;
        }

        for (int i = 0; i < itemList.Count; i++)
        {
            if (itemList[i] == null)
                continue;

            if (itemList[i].name == currentEquipment.name)
                return i;

            if (itemList[i].itemName == currentEquipment.itemName)
                return i;
        }

        return -1;
    }

    public void UpgradeEquipment()
    {
        if (!canUpgrade)
            return;

        if (currentCharacter == null)
            return;

        if (nextUpgradeEquipment == null)
            return;

        if (selectedEquipmentSlot < 0 || selectedEquipmentSlot > 1)
            return;

        if (selectedEquipmentSlot >=
            currentCharacter.player_equipment_list.Count)
            return;

        EquipmentInfo currentEquipment =
            currentCharacter.player_equipment_list[selectedEquipmentSlot].equipment_info;

        if (currentEquipment == null)
            return;

        List<ItemData> itemList;

        if (selectedEquipmentSlot == 0)
            itemList = currentCharacter.player_character_info.weaponItemDataList;
        else
            itemList = currentCharacter.player_character_info.armorItemDataList;

        if (itemList == null || itemList.Count == 0)
            return;

        int currentIndex = FindItemIndex(itemList, currentEquipment);

        if (currentIndex == -1)
            return;

        int nextIndex = currentIndex + 1;

        if (nextIndex >= itemList.Count)
            return;

        EquipmentInfo actualNextEquipment =
            itemList[nextIndex] as EquipmentInfo;

        if (actualNextEquipment == null)
            return;

        if (actualNextEquipment != nextUpgradeEquipment)
            return;

        int nextEquipmentLevel = nextIndex + 1;

        if (currentCharacter.player_character_level < nextEquipmentLevel)
        {
            canUpgrade = false;

            if (upgradeButton != null)
                upgradeButton.interactable = false;

            ShowWrongText("레벨이 부족합니다.");
            return;
        }

        currentCharacter.player_equipment_list[selectedEquipmentSlot].equipment_info =
            actualNextEquipment;

        if (selectedEquipmentSlot == 0)
            currentCharacter.current_weapon_level = nextEquipmentLevel;
        else if (selectedEquipmentSlot == 1)
            currentCharacter.current_armor_level = nextEquipmentLevel;

        SaveCharacterEquipment();

        RefreshCharacterStats();
        ShowEquippedEquipment();
        ShowUpgradeInfo(selectedEquipmentSlot);

        Debug.Log(
            "장비 업그레이드 : " +
            currentEquipment.itemName +
            " → " +
            actualNextEquipment.itemName);
    }

    private void UnequipEquipment(int slot)
    {
        if (currentCharacter == null)
            return;

        if (slot < 0 ||
            slot >= currentCharacter.player_equipment_list.Count)
            return;

        EquipmentInfo equipment =
            currentCharacter.player_equipment_list[slot].equipment_info;

        if (equipment == null)
            return;

        DataManager.Instance.GetAllData.main_data.equipmentInfoList.Add(equipment);

        currentCharacter.player_equipment_list[slot].equipment_info = null;

        SaveCharacterEquipment();
        RefreshCharacterStats();
        ShowEquippedEquipment();
        ShowEquipmentList();

        if (slot <= 1)
            ShowUpgradeInfo(slot);
    }

    private void ShowEquipmentList()
    {
        foreach (Transform child in equipmentContent.transform)
            Destroy(child.gameObject);

        List<EquipmentInfo> allEquipmentList =
            DataManager.Instance.GetAllData.main_data.equipmentInfoList;

        List<EquipmentInfo> equipmentList = new List<EquipmentInfo>();

        EquipmentType filterType =
            GetEquipmentTypeForSlot(selectedEquipmentSlot);

        foreach (EquipmentInfo equipment in allEquipmentList)
        {
            if (equipment == null)
                continue;

            if (filterType == EquipmentType.None ||
                equipment.equipmentType == filterType)
            {
                equipmentList.Add(equipment);
            }
        }

        foreach (EquipmentInfo equipment in equipmentList)
        {
            GameObject obj =
                Instantiate(icon_prefab, equipmentContent.transform, false);

            IconButton icon = obj.GetComponent<IconButton>();

            if (equipment.icon != null)
                icon.SetImage(equipment.icon);
            else
                icon.SetEmpty();

            ItemTooltipTrigger tooltip =
                obj.GetComponent<ItemTooltipTrigger>();

            if (tooltip != null)
                tooltip.SetItem(equipment);

            EquipmentInfo capturedEquipment = equipment;

            icon.ActionAdd(() =>
            {
                EquipEquipment(capturedEquipment);
            });
        }
    }

    private void EquipEquipment(EquipmentInfo equipment)
    {
        if (currentCharacter == null || equipment == null)
            return;

        if (selectedEquipmentSlot < 0 ||
            selectedEquipmentSlot >= currentCharacter.player_equipment_list.Count)
            return;

        EquipmentType requiredType =
            GetEquipmentTypeForSlot(selectedEquipmentSlot);

        if (equipment.equipmentType != requiredType)
            return;

        EquipmentInfo oldEquipment =
            currentCharacter.player_equipment_list[selectedEquipmentSlot].equipment_info;

        if (oldEquipment == equipment)
            return;

        if (oldEquipment != null)
        {
            DataManager.Instance.GetAllData.main_data.equipmentInfoList.Add(oldEquipment);
        }

        DataManager.Instance.GetAllData.main_data.equipmentInfoList.Remove(equipment);

        currentCharacter.player_equipment_list[selectedEquipmentSlot].equipment_info =
            equipment;

        SaveCharacterEquipment();
        RefreshCharacterStats();
        ShowEquippedEquipment();
        ShowEquipmentList();

        if (selectedEquipmentSlot <= 1)
            ShowUpgradeInfo(selectedEquipmentSlot);
    }

    private void RefreshCharacterStats()
    {
        if (currentCharacter == null)
            return;

        ClearChildren(current_character_info);
        ClearChildren(equipment_character_info);
        ClearChildren(next_level_character_info);

        ShowCurrentLevelStats(currentCharacter);
        ShowEquipmentStats();
        ShowNextLevelStats(currentCharacter);
    }

    public void ResetEquipmentSlotColor()
    {
        for (int i = 0; i < equipment_button_list.Count; i++)
            equipment_button_list[i].SetColor(Color.black);

        selectedEquipmentSlot = -1;

        equipments.SetActive(false);
        upgrades.SetActive(false);

        canUpgrade = false;
        nextUpgradeEquipment = null;

        if (upgradeButton != null)
            upgradeButton.interactable = false;

        if (equipment_nextlevel_button != null)
            equipment_nextlevel_button.gameObject.SetActive(false);

        HideWrongText();
    }

    private void SaveCharacterEquipment()
    {
        DataManager.Instance.SaveData();
    }
}
