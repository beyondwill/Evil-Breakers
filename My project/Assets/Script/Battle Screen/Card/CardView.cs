
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;
using UnityEngine.EventSystems;

public class CardView : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("UI")]
    [SerializeField] private GameObject cost_box;
    [SerializeField] private Image card_background;
    [SerializeField] private Image card_image;
    [SerializeField] private TextMeshProUGUI card_name;
    [SerializeField] private TextMeshProUGUI card_type;
    [SerializeField] private TextMeshProUGUI card_cost;
    [SerializeField] private TextMeshProUGUI card_text;
    [SerializeField] private TextMeshProUGUI card_level;
    [SerializeField] private TextMeshProUGUI card_number;

    [Header("State")]
    [SerializeField] private GameObject Playable;
    [SerializeField] private GameObject UnplayableNocondition;
    [SerializeField] private GameObject Special;

    [Header("Localization")]
    [SerializeField] private string localizationTable = "UI_Text";

    [Header("Info")]
    [SerializeField] private StatConfig statConfig;

    [SerializeField] private CharacterColorConfig CCC;

    // 현재 런타임 카드
    private CardVariable currentCard;

    // 현재 표시 중인 CardData
    private CardData currentCardData;

    private Dictionary<string, Func<int, int>> valueFunctions;

    // Hover 정보창
    private CardMoving cardMoving;
    private bool isPointerInside;


    // =========================================================
    // 초기화
    // =========================================================

    private void Awake()
    {
        InitializeValueFunctions();

        cardMoving = GetComponent<CardMoving>();
    }


    private void OnDisable()
    {
        isPointerInside = false;

        if (cardMoving != null)
        {
            cardMoving.OnHoverCompleted -= HandleHoverCompleted;
        }

        if (InfoListBox.Instance != null)
        {
            InfoListBox.Instance.Hide();
        }
    }


    // =========================================================
    // 수치 함수
    // =========================================================

    private void InitializeValueFunctions()
    {
        valueFunctions = new Dictionary<string, Func<int, int>>
        {
            { "DMG", DMG }
        };
    }


    // =========================================================
    // 데미지 계산
    // =========================================================

    private int DMG(int value)
    {
        if (CardManager.Instance == null)
            return value;

        PlayerCharacterVariable character =
            CardManager.Instance.GetCurrentCharacter();

        if (character == null)
            return value;

        int attack =
            (int)character.statContainer.GetBaseStat(
                CharacterBaseStatType.Attack
            );

        int strength =
            (int)character.statContainer.GetBuff(
                CharacterBuffType.Strength
            );

        int cardDamage = value;

        int damage =
            cardDamage
            + attack
            + strength;

        return damage;
    }


    // =========================================================
    // 카드 설명 번역
    // =========================================================

    private string GetLocalizedCardDescription(CardData CD)
    {
        if (CD == null)
            return "";

        string originalText = CD.card_description;

        if (string.IsNullOrEmpty(originalText))
            return originalText;

        string localizedText =
            LocalizationSettings.StringDatabase.GetLocalizedString(
                localizationTable,
                originalText
            );

        if (string.IsNullOrEmpty(localizedText) ||
            localizedText.Contains("No translation found"))
        {
            return originalText;
        }

        return localizedText;
    }


    // =========================================================
    // 카드 이름 번역
    // =========================================================

    private string GetLocalizedCardName(CardData CD)
    {
        if (CD == null)
            return "";

        string originalName = CD.card_name;

        if (string.IsNullOrEmpty(originalName))
            return originalName;

        string localizedName =
            LocalizationSettings.StringDatabase.GetLocalizedString(
                localizationTable,
                originalName
            );

        if (string.IsNullOrEmpty(localizedName) ||
            localizedName.Contains("No translation found"))
        {
            return originalName;
        }

        return localizedName;
    }


    // =========================================================
    // 카드 타입 번역
    // =========================================================

    private string GetLocalizedCardType(CardData CD)
    {
        if (CD == null)
            return "";

        string key =
            $"CardType_{CD.cardType}";

        string localizedText =
            LocalizationSettings.StringDatabase.GetLocalizedString(
                localizationTable,
                key
            );

        if (string.IsNullOrEmpty(localizedText) ||
            localizedText.Contains("No translation found"))
        {
            return CD.cardType.ToString();
        }

        return localizedText;
    }


    // =========================================================
    // 명중률 텍스트 번역
    // =========================================================

    private string GetLocalizedAccuracyText()
    {
        string localizedText =
            LocalizationSettings.StringDatabase.GetLocalizedString(
                localizationTable,
                "Accuracy"
            );

        if (string.IsNullOrEmpty(localizedText) ||
            localizedText.Contains("No translation found"))
        {
            return "명중률";
        }

        return localizedText;
    }


    // =========================================================
    // 카드 초기화 - CardData
    // =========================================================

    public void CardInit(CardAndLevel CAL)
    {
        CardData CD = CAL.cardData;

        currentCard = null;
        currentCardData = CD;

        card_image.sprite = CD.card_image;

        card_name.text =
            GetLocalizedCardName(CD);

        card_type.text =
            GetLocalizedCardType(CD);

        card_cost.text =
            CD.card_cost.ToString();

        card_level.text =
            CAL.level.ToString();

        card_text.text =
            MakeBaseText(
                GetLocalizedCardDescription(CD)
            );

        card_background.color =
            CCC.FindClassColor(CD.characterClass);

        //ShowPlayable();
        ShowUnplayableNoCondition(false);
    }


    // =========================================================
    // 카드 초기화 - CardVariable
    // =========================================================

    public void CardInit(CardVariable CV)
    {
        currentCard = CV;

        CardData CD =
            CV.original_card_info;

        currentCardData = CD;

        card_image.sprite = CD.card_image;

        card_name.text =
            GetLocalizedCardName(CD);

        card_type.text =
            GetLocalizedCardType(CD);

        card_cost.text =
            CV.current_card_cost.ToString();

        card_text.text =
            MakeBaseText(
                GetLocalizedCardDescription(CD)
            );

        card_level.text =
            CV.cardLevel.ToString();

        card_background.color =
            CCC.FindClassColor(CD.characterClass);
    }


    // =========================================================
    // 카드 정보 업데이트
    // =========================================================

    public void CardInfoUpdate()
    {
        if (currentCard == null)
            return;

        CardInit(currentCard);
    }


    // =========================================================
    // 언어 변경 시 호출
    // =========================================================

    public void RefreshLocalization()
    {
        CardData CD = null;

        if (currentCard != null)
        {
            CD = currentCard.original_card_info;
        }
        else if (currentCardData != null)
        {
            CD = currentCardData;
        }

        if (CD == null)
            return;

        card_name.text =
            GetLocalizedCardName(CD);

        card_type.text =
            GetLocalizedCardType(CD);

        card_text.text =
            MakeBaseText(
                GetLocalizedCardDescription(CD)
            );

        if (currentCard != null)
        {
            card_cost.text =
                currentCard.current_card_cost.ToString();
        }
        else
        {
            card_cost.text =
                CD.card_cost.ToString();
        }
    }


    // =========================================================
    // 카드 설명 / 동적 수치
    // =========================================================

    public string MakeBaseText(string text)
    {
        string result = text;

        result = Regex.Replace(
            result,
            @"\{([A-Za-z]+)(\d+)\}",
            match =>
            {
                string functionName =
                    match.Groups[1].Value;

                int value =
                    int.Parse(
                        match.Groups[2].Value
                    );

                if (currentCard != null &&
                    valueFunctions.TryGetValue(
                        functionName,
                        out Func<int, int> function))
                {
                    return function(value).ToString();
                }

                return value.ToString();
            });

        if (currentCard != null)
        {
            if (currentCard.original_card_info.useAccuracy)
            {
                int accuracy =
                    (int)(
                        currentCard.original_card_info.accuracy
                        +
                        CardManager.Instance
                            .GetCurrentCharacter()
                            .statContainer
                            .GetBaseStat(
                                CharacterBaseStatType.Accuracy
                            )
                    );

                result +=
                    "\n" +
                    GetLocalizedAccuracyText() +
                    ": " +
                    accuracy +
                    "%";
            }
            else
            {
                result +=
                    "\n" +
                    GetLocalizedAccuracyText() +
                    ": 100%";
            }
        }

        return result;
    }


    // =========================================================
    // 런타임 카드 텍스트
    // =========================================================

    public string MakeRuntimeText(CharacterVariable CV)
    {
        if (currentCard == null)
            return "";

        return MakeBaseText(
            GetLocalizedCardDescription(
                currentCard.original_card_info
            )
        );
    }


    // =========================================================
    // 카드 상태 표시
    // =========================================================

    public void ShowUnplayable()
    {
        Playable.SetActive(false);
        Special.SetActive(false);
    }


    public void ShowPlayable()
    {
        Playable.SetActive(true);
        Special.SetActive(false);
        card_cost.color = Color.white;
        ShowUnplayableNoCondition(false);
    }


    public void ShowSpecial()
    {
        Playable.SetActive(false);
        Special.SetActive(true);
    }


    public void ShowUnplayableNoCondition(bool b = true)
    {
        UnplayableNocondition.SetActive(b);
    }


    public void RefreshPlayableState()
    {
        if (currentCard == null)
        {
            ShowUnplayable();
            return;
        }

        if (CardManager.Instance == null)
        {
            ShowUnplayable();
            return;
        }

        if (!(CardManager.Instance.CanStartCard(currentCard) == CardPossibleSort.Possible))
        {
            ShowUnplayable();

            switch (CardManager.Instance.CanStartCard(currentCard))
            {
                case CardPossibleSort.NoCondition:
                    ShowUnplayableNoCondition();
                    break;

                case CardPossibleSort.NoEnergy:
                    card_cost.color = Color.red;
                    break;
            }

            return;
        }

        if (CardManager.Instance.CheckSpecialCondition(currentCard))
        {
            ShowSpecial();
            return;
        }

        ShowPlayable();
    }


    // =========================================================
    // 카드 정보 표시
    // =========================================================

    private void ShowCardInfos()
    {
        if (currentCardData == null)
            return;

        if (currentCardData.infoDataList == null)
            return;

        if (InfoListBox.Instance == null)
            return;

        List<InfoData> infos = new List<InfoData>();

        foreach (InfoData info in currentCardData.infoDataList)
        {
            if (info == null)
                continue;

            infos.Add(info);
        }

        if (infos.Count > 0)
        {
            InfoListBox.Instance.ShowInfos(
                infos,
                transform as RectTransform,
                TooltipAnchor.TopRight,
                TooltipDirection.Down,
                new Vector2(20f, -10f)
            );
        }
        else
        {
            InfoListBox.Instance.Hide();
        }
    }


    // =========================================================
    // Hover 애니메이션 완료
    // =========================================================

    private void HandleHoverCompleted()
    {
        if (!isPointerInside)
            return;

        if (cardMoving != null)
        {
            cardMoving.OnHoverCompleted -= HandleHoverCompleted;
        }

        ShowCardInfos();
    }


    // =========================================================
    // 마우스 진입
    // =========================================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerInside = true;

        if (cardMoving == null)
            cardMoving = GetComponent<CardMoving>();

        if (cardMoving == null)
        {
            ShowCardInfos();
            return;
        }

        if (cardMoving.IsHoverCompleted)
        {
            ShowCardInfos();
            return;
        }

        cardMoving.OnHoverCompleted -= HandleHoverCompleted;
        cardMoving.OnHoverCompleted += HandleHoverCompleted;
    }


    // =========================================================
    // 마우스 이탈
    // =========================================================

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerInside = false;

        if (cardMoving != null)
        {
            cardMoving.OnHoverCompleted -= HandleHoverCompleted;
        }

        if (InfoListBox.Instance != null)
        {
            InfoListBox.Instance.Hide();
        }
    }

    // =========================================================
    // 숫자 설정
    // =========================================================
    public void SetNumber(int number)
    {
        card_number.gameObject.SetActive(true);
        card_number.text = number.ToString();
    }
}
