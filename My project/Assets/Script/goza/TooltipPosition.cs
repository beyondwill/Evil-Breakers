
using UnityEngine;

public static class TooltipPosition
{
    public static void SetRightTop(
        RectTransform tooltip,
        RectTransform target,
        Vector2 offset)
    {
        if (tooltip == null || target == null)
            return;

        // 정보창의 Pivot을 왼쪽 위로 설정
        tooltip.pivot = new Vector2(0f, 1f);

        // 대상 카드의 월드 좌표 꼭짓점
        Vector3[] corners = new Vector3[4];

        target.GetWorldCorners(corners);

        // 오른쪽 위 꼭짓점
        Vector3 rightTop = corners[2];

        // 카드의 오른쪽 위에 정보창 배치
        tooltip.position = rightTop;

        // Offset 적용
        RectTransform parent =
            tooltip.parent as RectTransform;

        if (parent != null)
        {
            Vector3 offsetWorld =
                parent.TransformVector(
                    new Vector3(offset.x, offset.y, 0f)
                );

            tooltip.position += offsetWorld;
        }
    }
}
