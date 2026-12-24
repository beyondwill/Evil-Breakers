
using UnityEngine;

public static class HexMath
{
    // =========================================================
    // Hex Direction
    // Odd-R Offset Coordinate
    // =========================================================

    public static Vector2Int[] EvenRowDirs =
    {
        new Vector2Int(+1, 0),
        new Vector2Int(0, -1),
        new Vector2Int(-1, -1),
        new Vector2Int(-1, 0),
        new Vector2Int(-1, 1),
        new Vector2Int(0, 1),
    };

    public static Vector2Int[] OddRowDirs =
    {
        new Vector2Int(+1, 0),
        new Vector2Int(+1, -1),
        new Vector2Int(0, -1),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(+1, 1),
    };


    // =========================================================
    // Hex Coordinate -> UI Position
    // Pointy Top
    // =========================================================

    public static Vector2 HexToUI(int col, int row, float size)
    {
        float x = size * (
            Mathf.Sqrt(3f) *
            (col + (row % 2 == 0 ? 0f : 0.5f))
        );

        float y = size * (3f / 2f * row);

        return new Vector2(x, -y);
    }


    // =========================================================
    // Odd-R Offset -> Axial
    // =========================================================

    public static Vector2Int OffsetToAxial(Vector2Int offset)
    {
        int q = offset.x - (offset.y - (offset.y & 1)) / 2;
        int r = offset.y;

        return new Vector2Int(q, r);
    }


    // =========================================================
    // Hex Distance
    // =========================================================

    public static int GetDistance(Vector2Int a, Vector2Int b)
    {
        Vector2Int axialA = OffsetToAxial(a);
        Vector2Int axialB = OffsetToAxial(b);

        int dq = axialA.x - axialB.x;
        int dr = axialA.y - axialB.y;

        return (
            Mathf.Abs(dq) +
            Mathf.Abs(dr) +
            Mathf.Abs(dq + dr)
        ) / 2;
    }
}
