using UnityEngine;

namespace MazenFootball
{
    /// <summary>
    /// Procedural pitch + stadium placeholder (105x68 m pitch, goals on x axis).
    /// Replace with an authored stadium model, PBR grass, crowd cards and
    /// baked lighting for production quality.
    /// </summary>
    public static class StadiumBuilder
    {
        public const float PitchLength = 105f;
        public const float PitchWidth = 68f;
        public const float GoalWidth = 7.32f;
        public const float GoalHeight = 2.44f;

        public static void Build(Transform parent)
        {
            BuildPitch(parent);
            BuildGoal(parent, -PitchLength / 2f, 1f);
            BuildGoal(parent, PitchLength / 2f, -1f);
            BuildStands(parent);
            BuildBoards(parent);
            BuildFloodlights(parent);
        }

        private static void BuildPitch(Transform parent)
        {
            // Mowing stripes.
            for (int i = 0; i < 14; i++)
            {
                float x = -PitchLength / 2f + (i + 0.5f) * (PitchLength / 14f);
                Color green = i % 2 == 0 ? new Color(0.13f, 0.48f, 0.18f) : new Color(0.16f, 0.56f, 0.21f);
                Box(parent, new Vector3(x, -0.02f, 0f), new Vector3(PitchLength / 14f, 0.04f, PitchWidth + 14f),
                    KitTextureFactory.CreateSolidMaterial(green), "GrassStripe");
            }
            // Surround apron.
            Box(parent, new Vector3(0f, -0.06f, 0f), new Vector3(PitchLength + 30f, 0.04f, PitchWidth + 30f),
                KitTextureFactory.CreateSolidMaterial(new Color(0.09f, 0.34f, 0.13f)), "Apron");

            Material line = KitTextureFactory.CreateSolidMaterial(Color.white);
            float hl = PitchLength / 2f, hw = PitchWidth / 2f;
            Line(parent, new Vector3(0f, 0.01f, -hw), new Vector3(PitchLength, 0.02f, 0.18f), line);
            Line(parent, new Vector3(0f, 0.01f, hw), new Vector3(PitchLength, 0.02f, 0.18f), line);
            Line(parent, new Vector3(-hl, 0.01f, 0f), new Vector3(0.18f, 0.02f, PitchWidth), line);
            Line(parent, new Vector3(hl, 0.01f, 0f), new Vector3(0.18f, 0.02f, PitchWidth), line);
            Line(parent, new Vector3(0f, 0.01f, 0f), new Vector3(0.18f, 0.02f, PitchWidth), line);
            // Centre circle (segmented).
            for (int i = 0; i < 40; i++)
            {
                float a = i / 40f * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * 9.15f, 0.01f, Mathf.Sin(a) * 9.15f);
                GameObject seg = Line(parent, pos, new Vector3(1.5f, 0.02f, 0.18f), line);
                seg.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            // Penalty + six-yard boxes, both ends.
            foreach (float sign in new[] { -1f, 1f })
            {
                BoxOutline(parent, sign * hl - sign * 8.25f, 0f, 16.5f, 40.32f, line);
                BoxOutline(parent, sign * hl - sign * 2.75f, 0f, 5.5f, 18.32f, line);
                Spot(parent, new Vector3(sign * hl - sign * 11f, 0.02f, 0f), line);
            }
            Spot(parent, new Vector3(0f, 0.02f, 0f), line);
        }

        private static void BoxOutline(Transform parent, float centreX, float centreZ, float depth, float width, Material line)
        {
            Line(parent, new Vector3(centreX, 0.01f, centreZ - width / 2f), new Vector3(depth, 0.02f, 0.18f), line);
            Line(parent, new Vector3(centreX, 0.01f, centreZ + width / 2f), new Vector3(depth, 0.02f, 0.18f), line);
            float innerX = centreX + (centreX < 0 ? depth / 2f : -depth / 2f);
            Line(parent, new Vector3(innerX, 0.01f, centreZ), new Vector3(0.18f, 0.02f, width), line);
        }

        private static void BuildGoal(Transform parent, float x, float facing)
        {
            Material post = KitTextureFactory.CreateSolidMaterial(Color.white, 0.6f);
            float half = GoalWidth / 2f;
            Cylinder(parent, new Vector3(x, GoalHeight / 2f, -half), 0.06f, GoalHeight, post);
            Cylinder(parent, new Vector3(x, GoalHeight / 2f, half), 0.06f, GoalHeight, post);
            GameObject bar = Cylinder(parent, new Vector3(x, GoalHeight, 0f), 0.06f, GoalWidth, post);
            bar.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var netMaterial = new Material(Shader.Find("Standard"))
            {
                color = new Color(1f, 1f, 1f, 0.22f)
            };
            netMaterial.SetFloat("_Mode", 3f); // transparent
            netMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            netMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            netMaterial.SetInt("_ZWrite", 0);
            netMaterial.DisableKeyword("_ALPHATEST_ON");
            netMaterial.EnableKeyword("_ALPHABLEND_ON");
            netMaterial.renderQueue = 3000;
            float depth = 2.2f;
            Box(parent, new Vector3(x - facing * depth / 2f, GoalHeight / 2f, 0f),
                new Vector3(depth, GoalHeight, GoalWidth), netMaterial, "Net");
        }

        private static void BuildStands(Transform parent)
        {
            Material concrete = KitTextureFactory.CreateSolidMaterial(new Color(0.32f, 0.34f, 0.38f));
            Material crowd = CreateCrowdMaterial();
            for (int tier = 0; tier < 3; tier++)
            {
                float y = 4f + tier * 4.5f;
                float offset = 14f + tier * 6f;
                Box(parent, new Vector3(0f, y, -PitchWidth / 2f - offset), new Vector3(PitchLength + 44f, 4.2f, 6f), tier == 1 ? crowd : concrete, "StandNear");
                Box(parent, new Vector3(0f, y, PitchWidth / 2f + offset), new Vector3(PitchLength + 44f, 4.2f, 6f), tier == 1 ? crowd : concrete, "StandFar");
                Box(parent, new Vector3(-PitchLength / 2f - offset, y, 0f), new Vector3(6f, 4.2f, PitchWidth + 30f), tier == 1 ? crowd : concrete, "StandLeft");
                Box(parent, new Vector3(PitchLength / 2f + offset, y, 0f), new Vector3(6f, 4.2f, PitchWidth + 30f), tier == 1 ? crowd : concrete, "StandRight");
            }
        }

        private static Material CreateCrowdMaterial()
        {
            var texture = new Texture2D(256, 64, TextureFormat.RGBA32, true);
            var random = new System.Random(42);
            Color[] palette =
            {
                new Color(0.85f, 0.25f, 0.25f), new Color(0.25f, 0.45f, 0.9f),
                new Color(0.95f, 0.85f, 0.3f), new Color(0.9f, 0.9f, 0.9f),
                new Color(0.2f, 0.7f, 0.4f), new Color(0.95f, 0.6f, 0.25f)
            };
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 256; x++)
                texture.SetPixel(x, y, palette[random.Next(palette.Length)]);
            texture.Apply();
            return new Material(Shader.Find("Standard")) { mainTexture = texture };
        }

        private static void BuildBoards(Transform parent)
        {
            string[] messages = { "Mazen football", "دوري المحافظات و الاحياء", "العب لمحافظتك", "ديربي الأحياء" };
            Color[] colours = { new Color(0.05f, 0.25f, 0.6f), new Color(0.75f, 0.1f, 0.15f), new Color(0.05f, 0.5f, 0.3f), new Color(0.1f, 0.1f, 0.12f) };
            for (int i = 0; i < 12; i++)
            {
                float x = -55f + i * 10f;
                foreach (float zSign in new[] { -1f, 1f })
                {
                    GameObject board = Box(parent, new Vector3(x, 0.55f, zSign * (PitchWidth / 2f + 4f)),
                        new Vector3(9.6f, 1.1f, 0.25f), KitTextureFactory.CreateSolidMaterial(colours[i % colours.Length]), "AdBoard");
                    GameObject label = KitTextureFactory.CreateNamePlate(messages[i % messages.Length], Color.white, 0.09f);
                    label.transform.SetParent(board.transform, false);
                    label.transform.localPosition = new Vector3(0f, 0f, zSign < 0 ? 0.55f : -0.55f);
                    if (zSign > 0) label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    label.transform.localScale = new Vector3(0.35f, 0.9f, 1f);
                }
            }
        }

        private static void BuildFloodlights(Transform parent)
        {
            Material pole = KitTextureFactory.CreateSolidMaterial(new Color(0.2f, 0.2f, 0.22f));
            Material lamp = KitTextureFactory.CreateSolidMaterial(Color.white, 1f);
            foreach (float xSign in new[] { -1f, 1f })
            foreach (float zSign in new[] { -1f, 1f })
            {
                Vector3 basePos = new Vector3(xSign * (PitchLength / 2f + 16f), 0f, zSign * (PitchWidth / 2f + 16f));
                Cylinder(parent, basePos + Vector3.up * 13f, 0.35f, 26f, pole);
                Box(parent, basePos + Vector3.up * 26.5f, new Vector3(5f, 2.4f, 0.5f), lamp, "FloodlightHead");
                var lightGo = new GameObject("Floodlight");
                lightGo.transform.SetParent(parent, false);
                lightGo.transform.position = basePos + Vector3.up * 26f;
                Light spot = lightGo.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.intensity = 0.55f;
                spot.range = 130f;
                spot.spotAngle = 65f;
                spot.shadows = LightShadows.None;
                lightGo.transform.LookAt(Vector3.zero);
            }
        }

        private static GameObject Box(Transform parent, Vector3 position, Vector3 scale, Material material, string name)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = material;
            return go;
        }

        private static GameObject Line(Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            return Box(parent, position, scale, material, "Line");
        }

        private static void Spot(Transform parent, Vector3 position, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Spot";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(0.45f, 0.02f, 0.45f);
            go.GetComponent<Renderer>().material = material;
        }

        private static GameObject Cylinder(Transform parent, Vector3 position, float radius, float height, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Post";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
            go.GetComponent<Renderer>().material = material;
            return go;
        }
    }
}
