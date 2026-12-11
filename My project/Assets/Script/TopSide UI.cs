using TMPro;
using UnityEngine;

public class TopSideUI : MonoBehaviour
{
    public static TopSideUI Instance { get; private set; }

    // ==========================================
    // 외부 요소
    // ==========================================

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI locationText;
    [SerializeField] private TextMeshProUGUI currentStateText;
    [SerializeField] private TextMeshProUGUI moneyCount;
    [SerializeField] private TextMeshProUGUI timeCount;

    [SerializeField] private ZoneNodeConfig zoneNodeConfig;

    [Header("시간 변경 텍스트")]
    [SerializeField] private MakingText makingText;

    [Header("유물 아이콘")]
    [SerializeField] private Transform icons;
    [SerializeField] private IconButton iconButtonPrefab;


    // ==========================================
    // Unity
    // ==========================================

    private void Awake()
    {
        Instance = this;
    }


    private void OnEnable()
    {
        SubscribeTimeEvent();
    }


    private void Start()
    {
        SubscribeTimeEvent();

        SetLocationText();
        SetCurrentStateText();

        moneyCount.text =
            DataManager.Instance
                .GetAllData
                .main_data
                .money
                .ToString();

        RefreshTime();

        Debug.Log(
            "아이템 개수: " +
            DataManager.Instance.GetMainData.relicItems.Count
        );

        for (int i = 0;
             i < DataManager.Instance.GetMainData.relicItems.Count;
             i++)
        {
            IconButton IB = Instantiate(
                iconButtonPrefab,
                icons
            );

            IB.SetItemData(
                DataManager.Instance.GetMainData.relicItems[i]
            );
        }
    }


    private void OnDisable()
    {
        UnsubscribeTimeEvent();
    }


    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }


    // ==========================================
    // 시간 이벤트 구독
    // ==========================================

    private void SubscribeTimeEvent()
    {
        if (TurnManager.Instance == null)
            return;

        TurnManager.Instance.OnBattleTimeChanged -= OnTimeChanged;
        TurnManager.Instance.OnBattleTimeChanged += OnTimeChanged;
    }


    private void UnsubscribeTimeEvent()
    {
        if (TurnManager.Instance == null)
            return;

        TurnManager.Instance.OnBattleTimeChanged -= OnTimeChanged;
    }


    // ==========================================
    // 지역 명 설정
    // ==========================================

    public void SetLocationText()
    {
        locationText.text =
            DataManager.Instance
                .GetBattleData
                .map_data
                .hexMapDataSO
                .location_name;
    }


    // ==========================================
    // 현재 상황
    // ==========================================

    public void SetCurrentStateText()
    {
        SetCurrentStateText(
            DataManager.Instance.GetBattleData.zoneType
        );
    }


    public void SetCurrentStateText(
        HexNode.ZoneType zone,
        Area area = null)
    {
        currentStateText.text =
            zoneNodeConfig
                .GetZoneNodeData(zone)
                .zone_name;

        if (area != null)
        {
            currentStateText.text +=
                " : " + area.area_name;
        }
    }


    // ==========================================
    // 시간
    // ==========================================

    public void RefreshTime()
    {
        if (DataManager.Instance == null)
            return;

        if (TurnManager.Instance != null)
        {
            SetTimeText(
                TurnManager.Instance.CurrentBattleTime
            );

            return;
        }

        SetTimeText(
            DataManager.Instance.GetBattleData.GetTime()
        );
    }


    public void SetTimeText(int time)
    {
        timeCount.text = time.ToString();
    }


    // ==========================================
    // 시간 변경 이벤트
    // ==========================================

    private void OnTimeChanged(
        int time,
        int changeAmount)
    {
        SetTimeText(time);

        if (changeAmount != 0)
        {
            ShowTimeChange(changeAmount);
        }
    }


    // ==========================================
    // 시간 변경 텍스트
    // ==========================================

    public void ShowTimeChange(int amount)
    {
        if (makingText == null)
            return;

        makingText.TextInit(amount);
    }
}