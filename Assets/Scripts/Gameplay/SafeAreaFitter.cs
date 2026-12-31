using UnityEngine;
using Game2.Core;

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
        private int _lastCutoutCount = -1;
        private bool _lastOverrideState;
        private bool _hasAppliedOnce;
        private Vector2 _appliedAnchorMin;
        private Vector2 _appliedAnchorMax;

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

        private void OnEnable()
        {
            Apply();
        }

        private void Start()
        {
            Apply();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_rt == null) return;
            if (!_hasAppliedOnce || _rt.anchorMin != _appliedAnchorMin || _rt.anchorMax != _appliedAnchorMax)
                Apply();
        }

        private void Update()
        {
            int cutoutCount = Screen.cutouts != null ? Screen.cutouts.Length : 0;
            if (!_hasAppliedOnce ||
                _lastOverrideState != _hasCaptureOverride ||
                _lastSafe != Screen.safeArea ||
                _lastScreen.x != Screen.width ||
                _lastScreen.y != Screen.height ||
                _lastCutoutCount != cutoutCount ||
                (_rt != null && (_rt.anchorMin != _appliedAnchorMin || _rt.anchorMax != _appliedAnchorMax)))
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt == null) return;

            int effW = _hasCaptureOverride ? _captureW : Screen.width;
            int effH = _hasCaptureOverride ? _captureH : Screen.height;
            if (effW <= 0 || effH <= 0) return;

            Rect[] cutouts = _hasCaptureOverride ? null : Screen.cutouts;
            int cutoutCount = cutouts != null ? cutouts.Length : 0;

            SafeAreaMath.ComputeNormalizedAnchors(
                effW,
                effH,
                Screen.safeArea,
                cutouts,
                _hasCaptureOverride,
                out Vector2 aMin,
                out Vector2 aMax);

            bool changed = !_hasAppliedOnce || aMin != _appliedAnchorMin || aMax != _appliedAnchorMax;
            _hasAppliedOnce = true;
            _lastOverrideState = _hasCaptureOverride;
            _lastSafe = Screen.safeArea;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            _lastCutoutCount = cutoutCount;
            _appliedAnchorMin = aMin;
            _appliedAnchorMax = aMax;

            _rt.anchorMin = aMin;
            _rt.anchorMax = aMax;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;

            if (changed)
            {
                Debug.Log($"[SafeAreaFitter] Screen={effW}x{effH} Safe={Screen.safeArea} Cutouts={cutoutCount} Anchors=({aMin.x:0.000},{aMin.y:0.000})..({aMax.x:0.000},{aMax.y:0.000})");
            }
        }
    }
}
