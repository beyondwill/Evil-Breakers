using UnityEngine;

[System.Serializable]
public class CardVariable
{
    public CardData original_card_info;     // 원본 카드 정보
    public int current_card_cost;           // 현재 카드 비용
    public int cardLevel;                   // 카드 레벨
    public bool can_use;                    // 카드를 낼 수 있는가?
    public bool isUpgraded = false;         // 카드가 업그레이드 되었는가?

    public CardVariable(CardAndLevel CAL)
    {
        original_card_info = CAL.cardData;
        current_card_cost = CAL.cardData.card_cost;
        cardLevel = CAL.level;
        isUpgraded = false;
    }

    public CardVariable(CardData CD)
    {
        original_card_info = CD;
    }
}