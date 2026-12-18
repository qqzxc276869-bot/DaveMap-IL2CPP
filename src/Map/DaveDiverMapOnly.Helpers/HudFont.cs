using UnityEngine;
namespace DaveDiverMapOnly.Helpers;
internal static class HudFont
{
    static Font _current;
    public static Font Current
    {
        get
        {
            if (_current != null) return _current;
            try { _current = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 18); } catch { }
            if (_current == null) try { _current = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (_current == null) try { _current = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            return _current;
        }
    }
}
