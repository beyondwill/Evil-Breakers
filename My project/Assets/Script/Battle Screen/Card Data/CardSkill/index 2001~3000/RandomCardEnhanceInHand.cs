using UnityEngine;

// 손패 중 랜덤 카드 강화
[CreateAssetMenu(menuName = "Skill/RandomCardEnhanceInHand")]
public class RandomCardEnhanceInHand : SkillType
{
    public override void ExecuteEffects(SkillContext s)
    {
        var hand = CardManager.Instance.GetCurrentCharacter().hand_card_list;

        // 손패가 비어 있다면 종료
        if (hand.Count == 0)
        {
            Debug.Log("카드 없음!");
            return;
        }

        // 랜덤 인덱스 선택
        int random_choosed = Random.Range(0, hand.Count);

        // 해당 인덱스의 카드 선택
        CardVariable selectedCard = hand[random_choosed];

        Debug.Log($"선택된 카드: {selectedCard}");

        CardManager.Instance.CardUpgrade(selectedCard);
    }
}