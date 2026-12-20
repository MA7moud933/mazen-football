using UnityEngine;

namespace MazenFootball
{
    /// <summary>
    /// Builds a larger-than-PLS articulated placeholder player from primitives.
    /// To reach PLS/DLS quality, assign a Humanoid prefab (model + rig +
    /// Animator Controller) in GameBootstrap.humanoidPlayerPrefab; gameplay
    /// code stays identical because both paths return IPlayerAnimator.
    /// </summary>
    public static class PlayerVisualFactory
    {
        private static readonly Color[] SkinTones =
        {
            new Color(0.98f, 0.80f, 0.64f), new Color(0.85f, 0.62f, 0.44f),
            new Color(0.68f, 0.46f, 0.30f), new Color(0.48f, 0.32f, 0.20f)
        };

        public static GameObject Build(TeamInfo team, int shirtNumber, bool goalkeeper, out IPlayerAnimator animator)
        {
            var root = new GameObject(team.name + " #" + shirtNumber);
            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);

            Material kit = KitTextureFactory.CreateKitMaterial(team, goalkeeper);
            Material shorts = KitTextureFactory.CreateSolidMaterial(goalkeeper ? Color.black : team.Secondary);
            Material skin = KitTextureFactory.CreateSolidMaterial(SkinTones[shirtNumber % SkinTones.Length], 0.35f);
            Material hair = KitTextureFactory.CreateSolidMaterial(new Color(0.08f, 0.05f, 0.04f));
            Material boots = KitTextureFactory.CreateSolidMaterial(new Color(0.05f, 0.05f, 0.08f), 0.6f);

            // Torso (jersey) — deliberately chunky/large silhouette.
            GameObject torso = Primitive(PrimitiveType.Capsule, body.transform, new Vector3(0f, 1.18f, 0f),
                new Vector3(0.62f, 0.52f, 0.42f), kit, "Torso");
            // Head + hair cap.
            Primitive(PrimitiveType.Sphere, body.transform, new Vector3(0f, 1.78f, 0f),
                new Vector3(0.34f, 0.38f, 0.34f), skin, "Head");
            Primitive(PrimitiveType.Sphere, body.transform, new Vector3(0f, 1.88f, -0.03f),
                new Vector3(0.36f, 0.26f, 0.36f), hair, "Hair");
            // Shorts.
            Primitive(PrimitiveType.Cylinder, body.transform, new Vector3(0f, 0.82f, 0f),
                new Vector3(0.52f, 0.22f, 0.42f), shorts, "Shorts");

            Transform leftArm = Limb(body.transform, new Vector3(-0.38f, 1.42f, 0f), kit, skin, "LeftArm");
            Transform rightArm = Limb(body.transform, new Vector3(0.38f, 1.42f, 0f), kit, skin, "RightArm");
            Transform leftLeg = Limb(body.transform, new Vector3(-0.17f, 0.78f, 0f), skin, boots, "LeftLeg", true);
            Transform rightLeg = Limb(body.transform, new Vector3(0.17f, 0.78f, 0f), skin, boots, "RightLeg", true);

            // Team name in Arabic on chest and back + shirt number on back.
            Color plateColor = ContrastColor(team.Primary);
            GameObject chest = KitTextureFactory.CreateNamePlate(team.name, plateColor, 0.045f);
            chest.transform.SetParent(torso.transform, false);
            chest.transform.localPosition = new Vector3(0f, 0.18f, 0.55f);
            chest.transform.localScale = new Vector3(1.6f, 1.6f, 1f);

            GameObject back = KitTextureFactory.CreateNamePlate(team.name, plateColor, 0.045f);
            back.transform.SetParent(torso.transform, false);
            back.transform.localPosition = new Vector3(0f, 0.42f, -0.55f);
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            back.transform.localScale = new Vector3(1.6f, 1.6f, 1f);

            GameObject number = KitTextureFactory.CreateNamePlate(shirtNumber.ToString(), plateColor, 0.09f);
            number.transform.SetParent(torso.transform, false);
            number.transform.localPosition = new Vector3(0f, -0.05f, -0.56f);
            number.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            number.transform.localScale = new Vector3(1.6f, 1.6f, 1f);

            var procedural = root.AddComponent<ProceduralPlayerAnimator>();
            procedural.leftArm = leftArm;
            procedural.rightArm = rightArm;
            procedural.leftLeg = leftLeg;
            procedural.rightLeg = rightLeg;
            procedural.torso = body.transform;
            animator = procedural;
            return root;
        }

        /// <summary>
        /// Production path: instantiate a licensed Humanoid prefab, apply the kit
        /// material to renderers whose name contains Jersey/Shirt/Torso, and drive
        /// its Animator through the shared interface.
        /// </summary>
        public static GameObject BuildFromPrefab(GameObject prefab, TeamInfo team, int shirtNumber, bool goalkeeper, out IPlayerAnimator animator)
        {
            GameObject root = Object.Instantiate(prefab);
            root.name = team.name + " #" + shirtNumber;
            Material kit = KitTextureFactory.CreateKitMaterial(team, goalkeeper);
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                string n = renderer.gameObject.name.ToLowerInvariant();
                if (n.Contains("jersey") || n.Contains("shirt") || n.Contains("torso"))
                    renderer.material = kit;
            }
            var humanoid = root.AddComponent<HumanoidPlayerAnimator>();
            humanoid.Bind(root.GetComponentInChildren<Animator>());
            animator = humanoid;
            return root;
        }

        private static Transform Limb(Transform parent, Vector3 pivot, Material upper, Material lower, string name, bool leg = false)
        {
            var pivotGo = new GameObject(name + "Pivot");
            pivotGo.transform.SetParent(parent, false);
            pivotGo.transform.localPosition = pivot;
            float length = leg ? 0.72f : 0.58f;
            Primitive(PrimitiveType.Capsule, pivotGo.transform, new Vector3(0f, -length * 0.28f, 0f),
                new Vector3(leg ? 0.20f : 0.16f, length * 0.30f, leg ? 0.20f : 0.16f), upper, name + "Upper");
            Primitive(PrimitiveType.Capsule, pivotGo.transform, new Vector3(0f, -length * 0.78f, 0f),
                new Vector3(leg ? 0.16f : 0.13f, length * 0.26f, leg ? 0.16f : 0.13f), lower, name + "Lower");
            if (leg)
                Primitive(PrimitiveType.Cube, pivotGo.transform, new Vector3(0f, -length - 0.02f, 0.08f),
                    new Vector3(0.16f, 0.09f, 0.34f), lower, name + "Boot");
            return pivotGo.transform;
        }

        private static GameObject Primitive(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, string name)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = material;
            return go;
        }

        private static Color ContrastColor(Color background)
        {
            float luminance = 0.299f * background.r + 0.587f * background.g + 0.114f * background.b;
            return luminance > 0.55f ? Color.black : Color.white;
        }
    }
}
