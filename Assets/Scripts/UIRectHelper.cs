using UnityEngine;

public static class UIRectHelper
{
    public static bool IsRectOverlap(RectTransform rtA, RectTransform rtB)
    {
        Rect rA = GetWorldRect(rtA);
        Rect rB = GetWorldRect(rtB);
        return rA.Overlaps(rB);
    }
    public static Rect GetWorldRect(RectTransform rt)
    {
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        float minX = Mathf.Min(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
        float maxX = Mathf.Max(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
        float minY = Mathf.Min(corners[0].y, corners[1].y, corners[2].y, corners[3].y);
        float maxY = Mathf.Max(corners[0].y, corners[1].y, corners[2].y, corners[3].y);
        return new Rect(minX, minY, maxX - minX, maxY - minY);
    }

    public static Vector2 GetAnchoredPosToReach(RectTransform card, RectTransform target, RectTransform cardParent)
    {
        Vector2 worldDelta = (Vector2)target.position - (Vector2)card.position;
        return card.anchoredPosition + (Vector2) cardParent.InverseTransformVector(worldDelta);
    }

}
