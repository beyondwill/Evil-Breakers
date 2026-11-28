
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// =========================================================
// 툴팁 기준점
// =========================================================

public enum TooltipAnchor
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,

    Center,
    CenterTop,
    CenterBottom,
    CenterLeft,
    CenterRight
}


// =========================================================
// 툴팁이 쌓이는 방향
// =========================================================

public enum TooltipDirection
{
    Up,
    Down,
    Left,
    Right
}


public class InfoListBox : MonoBehaviour
{
    public static InfoListBox Instance { get; private set; }

    [Header("Prefab")]
    [SerializeField] private InfoUI infoUIPrefab;

    [Header("Container")]
    [SerializeField] private RectTransform infoContainer;

    [Header("Default Position")]
    [SerializeField] private Vector2 offset = new Vector2(10f, -10f);

    private readonly List<InfoUI> infoList = new List<InfoUI>();


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }


    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }


    // =========================================================
    // SHOW INFOS - 기본 방식
    // =========================================================

    public void ShowInfos(
        List<InfoData> infos,
        RectTransform target)
    {
        ShowInfos(
            infos,
            target,
            TooltipAnchor.TopRight,
            TooltipDirection.Down,
            offset
        );
    }


    // =========================================================
    // SHOW INFOS - 기준점 및 방향 지정
    // =========================================================

    public void ShowInfos(
        List<InfoData> infos,
        RectTransform target,
        TooltipAnchor anchor,
        TooltipDirection direction)
    {
        ShowInfos(
            infos,
            target,
            anchor,
            direction,
            offset
        );
    }


    // =========================================================
    // SHOW INFOS - Offset 직접 지정
    // =========================================================

    public void ShowInfos(
        List<InfoData> infos,
        RectTransform target,
        TooltipAnchor anchor,
        TooltipDirection direction,
        Vector2 customOffset)
    {
        if (infos == null || target == null)
            return;

        ClearInfos();

        gameObject.SetActive(true);

        foreach (InfoData info in infos)
        {
            if (info == null)
                continue;

            InfoUI ui = Instantiate(
                infoUIPrefab,
                infoContainer
            );

            ui.ShowInfo(info);

            infoList.Add(ui);
        }

        if (infoList.Count == 0)
        {
            Hide();
            return;
        }

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            infoContainer
        );

        SetTooltipPosition(
            infoContainer,
            target,
            anchor,
            direction,
            customOffset
        );
    }


    // =========================================================
    // SHOW BUFF INFOS - 기본 방식
    // =========================================================

    public void ShowBuffInfos(
        List<CharacterBuffValue> buffs,
        StatConfig statConfig,
        RectTransform target)
    {
        ShowBuffInfos(
            buffs,
            statConfig,
            target,
            TooltipAnchor.TopRight,
            TooltipDirection.Down,
            offset
        );
    }


    // =========================================================
    // SHOW BUFF INFOS - 기준점 및 방향 지정
    // =========================================================

    public void ShowBuffInfos(
        List<CharacterBuffValue> buffs,
        StatConfig statConfig,
        RectTransform target,
        TooltipAnchor anchor,
        TooltipDirection direction)
    {
        ShowBuffInfos(
            buffs,
            statConfig,
            target,
            anchor,
            direction,
            offset
        );
    }


    // =========================================================
    // SHOW BUFF INFOS - Offset 직접 지정
    // =========================================================

    public void ShowBuffInfos(
        List<CharacterBuffValue> buffs,
        StatConfig statConfig,
        RectTransform target,
        TooltipAnchor anchor,
        TooltipDirection direction,
        Vector2 customOffset)
    {
        if (buffs == null || statConfig == null || target == null)
            return;

        List<InfoData> infos = new List<InfoData>();

        foreach (CharacterBuffValue buff in buffs)
        {
            if (buff == null)
                continue;

            if (Mathf.Approximately(buff.value, 0))
                continue;

            InfoData info = statConfig.FindBuff(buff.type);

            if (info == null)
                continue;

            infos.Add(info);
        }

        if (infos.Count == 0)
        {
            Hide();
            return;
        }

        ShowInfos(
            infos,
            target,
            anchor,
            direction,
            customOffset
        );
    }


    // =========================================================
    // TOOLTIP POSITION
    // =========================================================

    private void SetTooltipPosition(
        RectTransform tooltip,
        RectTransform target,
        TooltipAnchor anchor,
        TooltipDirection direction,
        Vector2 customOffset)
    {
        if (tooltip == null || target == null)
            return;

        // 최초 위치 배치
        SetPosition(
            tooltip,
            target,
            anchor,
            direction,
            customOffset
        );

        // 좌우 화면 이탈 검사
        if (IsOutsideHorizontalScreen(tooltip))
        {
            TooltipAnchor mirroredAnchor = MirrorAnchor(anchor);

            TooltipDirection mirroredDirection = MirrorDirection(direction);

            Vector2 mirroredOffset = new Vector2(
                -customOffset.x,
                customOffset.y
            );

            SetPosition(
                tooltip,
                target,
                mirroredAnchor,
                mirroredDirection,
                mirroredOffset
            );
        }

        // 세로 화면 경계 보정
        ClampVerticalPosition(tooltip);
    }


    // =========================================================
    // POSITION
    // =========================================================

    private void SetPosition(
        RectTransform tooltip,
        RectTransform target,
        TooltipAnchor anchor,
        TooltipDirection direction,
        Vector2 customOffset)
    {
        Vector3[] corners = new Vector3[4];

        target.GetWorldCorners(corners);

        Vector3 targetPoint = anchor switch
        {
            TooltipAnchor.BottomLeft => corners[0],
            TooltipAnchor.TopLeft => corners[1],
            TooltipAnchor.TopRight => corners[2],
            TooltipAnchor.BottomRight => corners[3],

            TooltipAnchor.Center =>
                (corners[0] + corners[2]) * 0.5f,

            TooltipAnchor.CenterTop =>
                (corners[1] + corners[2]) * 0.5f,

            TooltipAnchor.CenterBottom =>
                (corners[0] + corners[3]) * 0.5f,

            TooltipAnchor.CenterLeft =>
                (corners[0] + corners[1]) * 0.5f,

            TooltipAnchor.CenterRight =>
                (corners[2] + corners[3]) * 0.5f,

            _ => corners[2]
        };

        Vector2 pivot = direction switch
        {
            TooltipDirection.Up =>
                new Vector2(GetHorizontalPivot(anchor), 0f),

            TooltipDirection.Down =>
                new Vector2(GetHorizontalPivot(anchor), 1f),

            TooltipDirection.Left =>
                new Vector2(1f, 0.5f),

            TooltipDirection.Right =>
                new Vector2(0f, 0.5f),

            _ => new Vector2(0.5f, 0.5f)
        };

        tooltip.pivot = pivot;

        tooltip.position = targetPoint;

        RectTransform parent = tooltip.parent as RectTransform;

        if (parent != null)
        {
            Vector3 offsetWorld = parent.TransformVector(
                new Vector3(customOffset.x, customOffset.y, 0f)
            );

            tooltip.position += offsetWorld;
        }
    }


    // =========================================================
    // HORIZONTAL PIVOT
    // =========================================================

    private float GetHorizontalPivot(TooltipAnchor anchor)
    {
        return anchor switch
        {
            TooltipAnchor.TopRight => 0f,
            TooltipAnchor.BottomRight => 0f,
            TooltipAnchor.CenterRight => 0f,

            TooltipAnchor.TopLeft => 1f,
            TooltipAnchor.BottomLeft => 1f,
            TooltipAnchor.CenterLeft => 1f,

            _ => 0.5f
        };
    }


    // =========================================================
    // VERTICAL SCREEN BOUNDS
    // =========================================================

    private void ClampVerticalPosition(RectTransform tooltip)
    {
        if (tooltip == null)
            return;

        Canvas canvas = tooltip.GetComponentInParent<Canvas>();

        if (canvas == null)
            return;

        RectTransform parent = tooltip.parent as RectTransform;

        if (parent == null)
            return;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        Vector3[] corners = new Vector3[4];

        tooltip.GetWorldCorners(corners);

        float minY = float.MaxValue;
        float maxY = float.MinValue;

        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                corners[i]
            );

            minY = Mathf.Min(minY, screenPoint.y);
            maxY = Mathf.Max(maxY, screenPoint.y);
        }

        float correctionY = 0f;

        // 아래쪽 화면을 벗어남
        if (minY < 0f)
        {
            correctionY = -minY;
        }

        // 위쪽 화면을 벗어남
        else if (maxY > Screen.height)
        {
            correctionY = Screen.height - maxY;
        }

        if (Mathf.Approximately(correctionY, 0f))
            return;

        // 화면 좌표의 이동량을 부모 로컬 좌표로 변환
        Vector2 screenCenter = RectTransformUtility.WorldToScreenPoint(
            uiCamera,
            tooltip.position
        );

        Vector2 screenTarget = screenCenter + new Vector2(0f, correctionY);

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            screenCenter,
            uiCamera,
            out Vector2 localStart
        ) &&
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            screenTarget,
            uiCamera,
            out Vector2 localEnd
        ))
        {
            tooltip.localPosition +=
                (Vector3)(localEnd - localStart);
        }
    }


    // =========================================================
    // HORIZONTAL SCREEN BOUNDS CHECK
    // =========================================================

    private bool IsOutsideHorizontalScreen(RectTransform tooltip)
    {
        Canvas canvas = tooltip.GetComponentInParent<Canvas>();

        Camera uiCamera = null;

        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }

        Vector3[] corners = new Vector3[4];

        tooltip.GetWorldCorners(corners);

        float minX = float.MaxValue;
        float maxX = float.MinValue;

        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                corners[i]
            );

            minX = Mathf.Min(minX, screenPoint.x);
            maxX = Mathf.Max(maxX, screenPoint.x);
        }

        return minX < 0f || maxX > Screen.width;
    }


    // =========================================================
    // MIRROR ANCHOR
    // =========================================================

    private TooltipAnchor MirrorAnchor(TooltipAnchor anchor)
    {
        return anchor switch
        {
            TooltipAnchor.TopLeft => TooltipAnchor.TopRight,
            TooltipAnchor.TopRight => TooltipAnchor.TopLeft,

            TooltipAnchor.BottomLeft => TooltipAnchor.BottomRight,
            TooltipAnchor.BottomRight => TooltipAnchor.BottomLeft,

            TooltipAnchor.CenterLeft => TooltipAnchor.CenterRight,
            TooltipAnchor.CenterRight => TooltipAnchor.CenterLeft,

            _ => anchor
        };
    }


    // =========================================================
    // MIRROR DIRECTION
    // =========================================================

    private TooltipDirection MirrorDirection(TooltipDirection direction)
    {
        return direction switch
        {
            TooltipDirection.Left => TooltipDirection.Right,
            TooltipDirection.Right => TooltipDirection.Left,

            _ => direction
        };
    }


    // =========================================================
    // CLEAR
    // =========================================================

    public void ClearInfos()
    {
        foreach (InfoUI ui in infoList)
        {
            if (ui != null)
                Destroy(ui.gameObject);
        }

        infoList.Clear();
    }


    // =========================================================
    // HIDE
    // =========================================================

    public void Hide()
    {
        ClearInfos();

        gameObject.SetActive(false);
    }


    // =========================================================
    // SHOW SINGLE INFO - 기본 방식
    // =========================================================

    public void ShowInfo(
        InfoData info,
        RectTransform target,
        TooltipAnchor anchor,
        TooltipDirection direction)
    {
        ShowInfo(
            info,
            target,
            anchor,
            direction,
            offset
        );
    }


    // =========================================================
    // SHOW SINGLE INFO - Offset 직접 지정
    // =========================================================

    public void ShowInfo(
        InfoData info,
        RectTransform target,
        TooltipAnchor anchor,
        TooltipDirection direction,
        Vector2 customOffset)
    {
        if (info == null || target == null)
            return;

        ShowInfos(
            new List<InfoData> { info },
            target,
            anchor,
            direction,
            customOffset
        );
    }
}
