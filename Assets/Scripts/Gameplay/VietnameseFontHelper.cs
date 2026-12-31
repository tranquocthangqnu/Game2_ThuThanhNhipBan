using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace Game2.Gameplay
{
    public static class VietnameseFontHelper
    {
        private static TMP_FontAsset _cachedFont;

        public static TMP_FontAsset GetFont()
        {
            if (_cachedFont != null) return _cachedFont;

            // Ensure TMP_Settings is loaded if present in Resources
            try
            {
                var _ = Resources.Load<TMP_Settings>("TMP Settings");
            }
            catch { }

            string[] candidates = { "Segoe UI Bold", "Segoe UI", "Arial", "Roboto", "Tahoma", "DejaVu Sans" };
            try
            {
                Font osFont = Font.CreateDynamicFontFromOSFont(candidates, 48);
                if (osFont == null)
                    osFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

                if (osFont != null)
                {
                    _cachedFont = TMP_FontAsset.CreateFontAsset(osFont);
                    if (_cachedFont != null)
                    {
                        _cachedFont.name = "Game2_Vietnamese_OSFont";
                        try
                        {
                            if (TMP_Settings.instance != null)
                            {
                                if (TMP_Settings.fallbackFontAssets == null)
                                    TMP_Settings.fallbackFontAssets = new List<TMP_FontAsset>();
                                if (!TMP_Settings.fallbackFontAssets.Contains(_cachedFont))
                                    TMP_Settings.fallbackFontAssets.Insert(0, _cachedFont);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[VietnameseFontHelper] OS font TMP creation fallback: {e.Message}");
            }

            if (_cachedFont == null)
            {
                _cachedFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }
            return _cachedFont;
        }

        public static void ApplyTo(TMP_Text text)
        {
            if (text == null) return;
            var font = GetFont();
            if (font != null) text.font = font;
        }
    }
}
