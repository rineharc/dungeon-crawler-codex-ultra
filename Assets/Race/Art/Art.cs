using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    // Actors and carved architecture share color and emission lookup textures.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class Art
    {
        const int Size = 64;
        static readonly Dictionary<(string, int), Vector2> Swatches = new Dictionary<(string, int), Vector2>();
        static Texture2D ink, light;
        static Material material, relief, weave;
        static bool dirty;

        static Texture2D Sheet(string label) => new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = label, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };

        static void EnsureSheets()
        {
            if (ink && light) return;
            ink = Sheet("Starfall enamels");
            light = Sheet("Starfall luminescence");
            Swatches.Clear();
            material = null;
            relief = null;
            weave = null;
        }

        // Call before assigning Palette so all new paint is uploaded together.
        public static Vector2 Paint(string hex, float glow = 0f)
        {
            EnsureSheets();
            int level = Mathf.Clamp(Mathf.RoundToInt(glow * 32), 0, 32);
            var key = (hex, level);
            if (Swatches.TryGetValue(key, out Vector2 uv)) return uv;
            if (Swatches.Count == Size * Size)
                throw new InvalidOperationException("Starfall palette full. Reuse existing swatches.");
            if (!ColorUtility.TryParseHtmlString("#" + hex, out Color color))
                throw new ArgumentException("Expected RRGGBB, got " + hex);
            int x = Swatches.Count % Size, y = Swatches.Count / Size;
            ink.SetPixel(x, y, color);
            Color emission = (color.linear * (level / 32f)).gamma;
            // The emission sheet has a free linear channel. Keep the metal
            // polish with its swatch, including on parts with fabric and trim.
            emission.a = hex switch
            {
                Gleam => 1f, Gilt => .89f, Bronze => .72f, Iron => .55f,
                _ => 0
            };
            light.SetPixel(x, y, emission);
            uv = new Vector2((x + .5f) / Size, (y + .5f) / Size);
            Swatches.Add(key, uv);
            dirty = true;
            return uv;
        }

        static Material Weave
        {
            get
            {
                var palette=Palette;
                if (!weave)
                {
                    weave=new Material(Resources.Load<Shader>("Sunfall/Weave")) {name="Sunfall figures"};
                    weave.SetTexture("_BaseMap",palette.GetTexture("_BaseMap"));
                    weave.SetTexture("_EmissionMap",light);
                    weave.SetTexture("_Grain",Resources.Load<Texture2D>("Sunfall/Travertine"));
                }
                return weave;
            }
        }

        public static Material Relief
        {
            get
            {
                var palette=Palette;
                if (!relief)
                {
                    relief=new Material(Look.Limestone) { name="Sunfall carvings" };
                    relief.EnableKeyword("_ORNAMENT");
                    relief.SetTexture("_Swatches",palette.GetTexture("_BaseMap"));
                    relief.SetTexture("_Glow",light);
                }
                return relief;
            }
        }

        public static Material Palette
        {
            get
            {
                EnsureSheets();
                if (dirty)
                {
                    ink.Apply(false);
                    light.Apply(false);
                    dirty = false;
                }
                if (!material)
                {
                    material = new Material(Look.Mat("FFFFFF", 1f)) { name = "Starfall palette" };
                    material.SetTexture("_BaseMap", ink);
                    material.SetColor("_BaseColor", Color.white);
                    material.EnableKeyword("_EMISSION");
                    material.SetTexture("_EmissionMap", light);
                    material.SetColor("_EmissionColor", Color.white);
                    material.SetFloat("_Smoothness", .11f);
                    material.enableInstancing = true;
                }
                return material;
            }
        }
    }
}
