
using UnityEngine;
using UnityEngine.EventSystems;

public class ShowInfoUI : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Info")]
    public InfoData infoData;

    [Header("Tooltip Position")]
    public TooltipAnchor tooltipAnchor = TooltipAnchor.TopRight;
    public TooltipDirection toolTipDirection = TooltipDirection.Down;

    [Header("Tooltip Offset")]
    public Vector2 tooltipOffset = new Vector2(10f, -10f);

    private RectTransform rectTransform;

    private bool isPointerOver;
    private bool isPointerDown;


    private void Awake()
    {
        rectTransform = transform as RectTransform;
    }


    // ========================================
    // 마우스 진입
    // ========================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerOver = true;

        if (!isPointerDown)
            ShowInfo();
    }


    // ========================================
    // 마우스 이탈
    // ========================================

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerOver = false;

        HideInfo();
    }


    // ========================================
    // 마우스 누름
    // ========================================

    public void OnPointerDown(PointerEventData eventData)
    {
        isPointerDown = true;

        HideInfo();
    }


    // ========================================
    // 마우스 뗌
    // ========================================

    public void OnPointerUp(PointerEventData eventData)
    {
        isPointerDown = false;

        if (isPointerOver)
            ShowInfo();
    }


    // ========================================
    // 정보 표시
    // ========================================

    public void ShowInfo()
    {
        if (infoData == null)
            return;

        if (InfoListBox.Instance == null)
            return;

        InfoListBox.Instance.ShowInfo(
            infoData,
            rectTransform,
            tooltipAnchor,
            toolTipDirection,
            tooltipOffset
        );
    }


    // ========================================
    // 정보 숨기기
    // ========================================

    public void HideInfo()
    {
        if (InfoListBox.Instance == null)
            return;

        InfoListBox.Instance.Hide();
    }
}
