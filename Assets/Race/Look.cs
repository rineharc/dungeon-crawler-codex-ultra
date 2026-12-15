using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Look
    {
        static readonly Dictionary<(string,float),Material> cache = new Dictionary<(string,float),Material>();
        public static Material Mat(string hex, float glow = 0)
        {
            var key = (hex,glow);
            if (cache.TryGetValue(key, out var old) && old) return old;
            var m = new Material(Resources.Load<Material>(glow>0?"Stone":"Plain")) { name = hex };
            ColorUtility.TryParseHtmlString("#"+hex,out var c);
            m.SetColor("_BaseColor",c);
            m.SetFloat("_Smoothness",.08f);
            if (glow > 0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c.linear * glow);
            }
            cache[key] = m;
            return m;
        }
    }
}
