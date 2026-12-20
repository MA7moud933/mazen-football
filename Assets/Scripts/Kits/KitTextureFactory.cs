using UnityEngine;

namespace MazenFootball
{
    /// <summary>
    /// Generates placeholder kit textures from team colours/patterns.
    /// Production kits should be authored as 1024x1024 (or 2048) textures mapped
    /// to the Humanoid model's UVs, with the Arabic team name baked into the
    /// chest and back areas by an image editor / texture pipeline so Arabic
    /// letter shaping is correct. See README section "خامات التشيرت".
    /// </summary>
    public static class KitTextureFactory
    {
        public static Material CreateKitMaterial(TeamInfo team, bool goalkeeper)
        {
            Color primary = goalkeeper ? new Color(0.1f, 0.85f, 0.35f) : team.Primary;
            Color secondary = goalkeeper ? Color.black : team.Secondary;
            var texture = new Texture2D(256, 256, TextureFormat.RGBA32, true);
            for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                Color c = primary;
                switch (team.pattern)
                {
                    case "stripes": if ((x / 32) % 2 == 0) c = secondary; break;
                    case "hoops": if ((y / 36) % 2 == 0) c = secondary; break;
                    case "halves": if (x >= 128) c = secondary; break;
                    case "checker": if (((x / 32) + (y / 32)) % 2 == 0) c = secondary; break;
                    case "sash": if (Mathf.Abs((x + y) - 256) < 34) c = secondary; break;
                    default: if (y > 218) c = secondary; break; // plain with trim
                }
                texture.SetPixel(x, y, c);
            }
            texture.Apply();
            var material = new Material(Shader.Find("Standard")) { mainTexture = texture };
            material.SetFloat("_Glossiness", 0.25f);
            return material;
        }

        public static Material CreateSolidMaterial(Color color, float glossiness = 0.2f)
        {
            var material = new Material(Shader.Find("Standard")) { color = color };
            material.SetFloat("_Glossiness", glossiness);
            return material;
        }

        /// <summary>
        /// Arabic name plate for chest/back. NOTE: Unity's legacy TextMesh does not
        /// shape Arabic letters; this is a placeholder. Production build must use
        /// a shaped Arabic font (TextMeshPro + Arabic shaping, or baked texture).
        /// </summary>
        public static GameObject CreateNamePlate(string text, Color color, float characterSize = 0.055f)
        {
            var go = new GameObject("NamePlate");
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = characterSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            Font font = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf"));
            if (font != null)
            {
                mesh.font = font;
                go.GetComponent<MeshRenderer>().material = font.material;
            }
            return go;
        }
    }
}
