using UnityEngine;

namespace Game2.Gameplay
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private static bool _hasCaptureOverride;
        private static int _captureW;
        private static int _captureH;

        private RectTransform _rt;
        private Rect _lastSafe;
        private Vector2Int _lastScreen;
        private bool _lastOverrideState;

        public static void SetCaptureResolutionOverride(int w, int h)
        {
            _hasCaptureOverride = true;
            _captureW = w;
            _captureH = h;
        }

        public static void ClearCaptureResolutionOverride()
        {
            _hasCaptureOverride = false;
        }

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (_lastOverrideState != _hasCaptureOverride ||
                _lastSafe != Screen.safeArea ||
                _lastScreen.x != Screen.width ||
                _lastScreen.y != Screen.height)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();

            int effW = _hasCaptureOverride ? _captureW : Screen.width;
            int effH = _hasCaptureOverride ? _captureH : Screen.height;
            if (effW <= 0 || effH <= 0) return;

            _lastOverrideState = _hasCaptureOverride;
            _lastSafe = Screen.safeArea;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);

            float safeMinX = 0f;
            float safeMaxX = 1f;
            float safeMinY = 0f;
            float safeMaxY = 1f;

            if (!_hasCaptureOverride && Screen.width > 0 && Screen.height > 0)
            {
                Rect safe = Screen.safeArea;
                safeMinX = safe.position.x / Screen.width;
                safeMinY = safe.position.y / Screen.height;
                safeMaxX = (safe.position.x + safe.size.x) / Screen.width;
                safeMaxY = (safe.position.y + safe.size.y) / Screen.height;
            }

            // Guarantee visible notch/punch-hole top inset & gesture-bar bottom inset on tall portrait phones (9:19.5, 9:20)
            float aspectHOverW = (float)effH / effW;
            float minTop = aspectHOverW >= 1.95f ? 0.036f : 0.008f;
            float minBottom = aspectHOverW >= 1.95f ? 0.026f : 0.010f;

            float finalMinY = Mathf.Max(safeMinY, minBottom);
            float finalMaxY = Mathf.Min(safeMaxY, 1f - minTop);

            _rt.anchorMin = new Vector2(safeMinX, finalMinY);
            _rt.anchorMax = new Vector2(safeMaxX, finalMaxY);
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
