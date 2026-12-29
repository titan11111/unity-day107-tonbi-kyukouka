using UnityEngine;
namespace Tonbi
{
    public static class TonbiFont
    {
        static Font font;
        public static Font Get()
        {
            if (!font) font = Resources.Load<Font>("Fonts/MPLUS1p-Regular");
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }
}
