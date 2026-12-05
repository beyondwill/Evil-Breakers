using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Equipment")]
public class EquipmentInfo : ItemData
{
    #if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();

            itemType = ItemType.Equipment;
        }
    #endif

    public EquipmentType equipmentType;

    // 장착하는데 필요한 속성
    public Element needElement;

    // 장비가 제공하는 기본 스탯
    public List<CharacterBaseStatValue> baseStatList = new();

    // 장비 장착하고 게임 시작하자마자 발동되는 효과
    public List<SkillEntry> SkillEntryList;

    public List<PassiveSkillData> passiveSkillDatas = new();
}