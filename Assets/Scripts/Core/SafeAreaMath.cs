using UnityEngine;

namespace Game2.Core
{
    /// <summary>
    /// Computes normalized UI safe-area anchors from Screen.safeArea, Screen.cutouts,
    /// and tall-portrait minimum insets (in Unity bottom-left screen coordinates).
    /// </summary>
    public static class SafeAreaMath
    {
        public static void ComputeNormalizedAnchors(
            int screenWidth,
            int screenHeight,
            Rect safeArea,
            Rect[] cutouts,
            bool useCaptureOverride,
            out Vector2 anchorMin,
            out Vector2 anchorMax)
        {
            anchorMin = Vector2.zero;
            anchorMax = Vector2.one;
            if (screenWidth <= 0 || screenHeight <= 0) return;

            float safeMinX = 0f;
            float safeMinY = 0f;
            float safeMaxX = 1f;
            float safeMaxY = 1f;

            if (!useCaptureOverride)
            {
                if (safeArea.width > 0f && safeArea.height > 0f)
                {
                    safeMinX = safeArea.x / screenWidth;
                    safeMinY = safeArea.y / screenHeight;
                    safeMaxX = (safeArea.x + safeArea.width) / screenWidth;
                    safeMaxY = (safeArea.y + safeArea.height) / screenHeight;
                }

                if (cutouts != null)
                {
                    for (int i = 0; i < cutouts.Length; i++)
                    {
                        Rect c = cutouts[i];
                        if (c.width <= 0f || c.height <= 0f) continue;

                        if (c.y + c.height >= screenHeight * 0.85f && c.y > screenHeight * 0.5f)
                            safeMaxY = Mathf.Min(safeMaxY, c.y / screenHeight);

                        if (c.y <= screenHeight * 0.15f && c.y + c.height < screenHeight * 0.5f)
                            safeMinY = Mathf.Max(safeMinY, (c.y + c.height) / screenHeight);

                        if (c.x <= screenWidth * 0.15f && c.x + c.width < screenWidth * 0.5f)
                            safeMinX = Mathf.Max(safeMinX, (c.x + c.width) / screenWidth);

                        if (c.x + c.width >= screenWidth * 0.85f && c.x > screenWidth * 0.5f)
                            safeMaxX = Mathf.Min(safeMaxX, c.x / screenWidth);
                    }
                }
            }

            // Guarantee visible notch/punch-hole top inset & gesture-bar bottom inset on tall portrait phones (9:19.5, 9:20)
            float aspectHOverW = (float)screenHeight / screenWidth;
            float minTop = aspectHOverW >= 1.95f ? 0.036f : 0.008f;
            float minBottom = aspectHOverW >= 1.95f ? 0.026f : 0.010f;

            float finalMinX = Mathf.Clamp(safeMinX, 0f, 0.25f);
            float finalMaxX = Mathf.Clamp(safeMaxX, 0.75f, 1f);
            float finalMinY = Mathf.Clamp(Mathf.Max(safeMinY, minBottom), 0f, 0.35f);
            float finalMaxY = Mathf.Clamp(Mathf.Min(safeMaxY, 1f - minTop), 0.65f, 1f);

            anchorMin = new Vector2(finalMinX, finalMinY);
            anchorMax = new Vector2(finalMaxX, finalMaxY);
        }
    }
}
