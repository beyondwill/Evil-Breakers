
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum InventoryCategory
{
    All,
    Weapon,
    Armor,
    Accessory,
    Relic,
    Consumable,
    ETC
}

public class InventoryManager : MonoBehaviour
{
    // =========================================================
    // Prefab
    // =========================================================

    [Header("Prefab")]
    [SerializeField] private IconButton iconPrefab;
    [SerializeField] private Transform itemIconContent;


    // =========================================================
    // Item Information
    // =========================================================

    [Header("Item Information")]
    [SerializeField] private GameObject itemInformationPanel;

    [SerializeField] private Image itemImage;
    [SerializeField] private TextMeshProUGUI itemNameText;
    [SerializeField] private TextMeshProUGUI itemDescriptionText;
    [SerializeField] private TextMeshProUGUI itemStoryText;
    [SerializeField] private TextMeshProUGUI itemSortText;
    [SerializeField] private TextMeshProUGUI itemRareText;


    // =========================================================
    // Icon Settings
    // =========================================================

    [Header("Icon Settings")]
    [SerializeField] private Color iconColor = Color.white;


    // =========================================================
    // Variables
    // =========================================================

    private List<IconButton> iconList = new List<IconButton>();

    private IconButton selectedButton;

    private InventoryItem selectedItem;

    private InventoryCategory currentCategory =
        InventoryCategory.All;

    private List<InventoryItem> displayItemList =
        new List<InventoryItem>();


    // =========================================================
    // Initialization
    // =========================================================

    private void Awake()
    {
        ClearInformation();
    }


    private void Start()
    {
        ShowAll();
    }

    // =========================================================
    // Inventory
    // =========================================================

    public void RefreshInventory()
    {
        ClearIcons();

        ClearInformation();

        displayItemList.Clear();


        // =====================================================
        // 일반 인벤토리 아이템
        // =====================================================

        List<InventoryItem> inventory =
            DataManager.Instance.GetMainData.inventoryItemList;

        foreach (InventoryItem item in inventory)
        {
            if (item == null ||
                item.IsEmpty ||
                item.amount <= 0)
            {
                continue;
            }

            displayItemList.Add(item);
        }


        // =====================================================
        // 장비 목록
        // =====================================================

        List<EquipmentInfo> equipmentList =
            DataManager.Instance.GetMainData.equipmentInfoList;

        foreach (EquipmentInfo equipment in equipmentList)
        {
            if (equipment == null)
                continue;

            InventoryItem equipmentItem =
                new InventoryItem(equipment, 1);

            displayItemList.Add(equipmentItem);
        }


        // =====================================================
        // 아이콘 생성
        // =====================================================

        for (int i = 0; i < displayItemList.Count; i++)
        {
            InventoryItem item = displayItemList[i];

            if (!IsCategoryMatch(item.item))
                continue;

            CreateIcon(item, i);
        }
    }


    // =========================================================
    // 아이콘 생성
    // =========================================================

    private void CreateIcon(InventoryItem item, int index)
    {
        IconButton icon = Instantiate(
            iconPrefab,
            itemIconContent
        );

        icon.ButtonInit(
            index,
            iconColor,
            item.item.icon
        );

        icon.SetAmount(item.amount);

        icon.SetItemData(item.item);

        icon.ActionAdd(() =>
        {
            SelectIcon(icon, item);
        });

        iconList.Add(icon);
    }


    // =========================================================
    // 기존 아이콘 삭제
    // =========================================================

    private void ClearIcons()
    {
        selectedButton = null;
        selectedItem = null;

        if (TooltipUI.Instance != null)
            TooltipUI.Instance.Hide();

        for (int i = 0; i < iconList.Count; i++)
        {
            if (iconList[i] != null)
                Destroy(iconList[i].gameObject);
        }

        iconList.Clear();
    }


    // =========================================================
    // Category
    // =========================================================

    public void SetCategory(InventoryCategory category)
    {
        currentCategory = category;

        RefreshInventory();
    }


    // =========================================================
    // 카테고리 필터링
    // =========================================================

    private bool IsCategoryMatch(ItemData item)
    {
        if (item == null)
            return false;

        switch (currentCategory)
        {
            // 전체
            case InventoryCategory.All:
                return true;


            // 무기
            case InventoryCategory.Weapon:
                return item.itemType == ItemType.Equipment
                    && item is EquipmentInfo weapon
                    && weapon.equipmentType == EquipmentType.Weapon;


            // 방어구
            case InventoryCategory.Armor:
                return item.itemType == ItemType.Equipment
                    && item is EquipmentInfo armor
                    && armor.equipmentType == EquipmentType.Armor;


            // 장신구
            case InventoryCategory.Accessory:
                return item.itemType == ItemType.Equipment
                    && item is EquipmentInfo accessory
                    && accessory.equipmentType == EquipmentType.Accessory;


            // 유물
            case InventoryCategory.Relic:
                return item.itemType == ItemType.Relic;


            // 소모품
            case InventoryCategory.Consumable:
                return item.itemType == ItemType.Consumable;


            // 기타 (일반 + 퀘스트)
            case InventoryCategory.ETC:
                return item.itemType == ItemType.Normal
                    || item.itemType == ItemType.Quest;
        }

        return false;
    }


    // =========================================================
    // 상단 버튼 연결용 함수
    // =========================================================

    public void ShowAll()
    {
        SetCategory(InventoryCategory.All);
    }

    public void ShowWeapon()
    {
        SetCategory(InventoryCategory.Weapon);
    }

    public void ShowArmor()
    {
        SetCategory(InventoryCategory.Armor);
    }

    public void ShowAccessory()
    {
        SetCategory(InventoryCategory.Accessory);
    }

    public void ShowRelic()
    {
        SetCategory(InventoryCategory.Relic);
    }

    public void ShowConsumable()
    {
        SetCategory(InventoryCategory.Consumable);
    }

    public void ShowETC()
    {
        SetCategory(InventoryCategory.ETC);
    }


    // =========================================================
    // Selection
    // =========================================================

    private void SelectIcon(IconButton button, InventoryItem item)
    {
        // 이전 선택 해제
        if (selectedButton != null)
        {
            selectedButton.SetSelected(false);
        }

        // 새로운 선택
        selectedButton = button;
        selectedItem = item;

        selectedButton.SetSelected(true);

        // 아이템 정보 표시
        ShowInformation(item.item);
    }


    // =========================================================
    // Information
    // =========================================================

    private void ShowInformation(ItemData item)
    {
        if (item == null)
            return;

        // 정보 패널 활성화
        if (itemInformationPanel != null)
            itemInformationPanel.SetActive(true);

        // 이미지
        if (itemImage != null)
        {
            itemImage.sprite = item.icon;
            itemImage.enabled = item.icon != null;
        }

        // 이름
        if (itemNameText != null)
            itemNameText.text = item.itemName;

        // 설명
        if (itemDescriptionText != null)
            itemDescriptionText.text = item.description;

        // 아이템 종류
        if (itemSortText != null)
            itemSortText.text = GetItemTypeName(item);

        // 아이템 등급
        if (itemRareText != null)
            itemRareText.text = GetRarityName(item.itemRarity);
    }


    // =========================================================
    // Item Type
    // =========================================================

    private string GetItemTypeName(ItemData item)
    {
        switch (item.itemType)
        {
            case ItemType.Normal:
                return "일반";

            case ItemType.Equipment:
                return "장비";

            case ItemType.Relic:
                return "유물";

            case ItemType.Consumable:
                return "소모품";

            case ItemType.Quest:
                return "퀘스트";
        }

        return "알 수 없음";
    }


    // =========================================================
    // Item Rarity
    // =========================================================

    private string GetRarityName(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Common:
                return "일반";

            case ItemRarity.Advanced:
                return "고급";

            case ItemRarity.Rare:
                return "희귀";

            case ItemRarity.Epic:
                return "영웅";

            case ItemRarity.Legendary:
                return "전설";

            case ItemRarity.Myth:
                return "신화";
        }

        return "알 수 없음";
    }


    // =========================================================
    // Clear Information
    // =========================================================

    private void ClearInformation()
    {
        if (itemInformationPanel != null)
            itemInformationPanel.SetActive(false);

        if (itemImage != null)
        {
            itemImage.sprite = null;
            itemImage.enabled = false;
        }

        if (itemNameText != null)
            itemNameText.text = "";

        if (itemDescriptionText != null)
            itemDescriptionText.text = "";

        if (itemStoryText != null)
            itemStoryText.text = "";

        if (itemSortText != null)
            itemSortText.text = "";

        if (itemRareText != null)
            itemRareText.text = "";
    }


    // =========================================================
    // Getter
    // =========================================================

    public InventoryItem GetSelectedItem()
    {
        return selectedItem;
    }

    public ItemData GetSelectedItemData()
    {
        return selectedItem != null
            ? selectedItem.item
            : null;
    }
}
