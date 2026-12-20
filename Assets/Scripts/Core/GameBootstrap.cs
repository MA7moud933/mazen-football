using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MazenFootball
{
    /// <summary>
    /// Single entry point. Put this component on one empty GameObject in
    /// Assets/Scenes/Main.unity and press Play: stadium, ball, players, HUD
    /// and controls are built at runtime. Assign humanoidPlayerPrefab when
    /// licensed 3D player models/animations are available.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Production assets (optional)")]
        [Tooltip("Humanoid player prefab with Animator Controller. Leave empty to use the procedural placeholder.")]
        public GameObject humanoidPlayerPrefab;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            QualitySettings.vSyncCount = 0;

            BuildLighting();
            var stadiumRoot = new GameObject("Stadium");
            StadiumBuilder.Build(stadiumRoot.transform);

            BallController ball = BuildBall();
            BroadcastCamera broadcastCamera = BuildCamera(ball.transform);
            Canvas hudCanvas = BuildCanvas("HUDCanvas", 10);
            Canvas controlsCanvas = BuildCanvas("ControlsCanvas", 20);

            var controls = gameObject.AddComponent<MobileControls>();
            controls.Build(controlsCanvas);
            controls.SetVisible(false);

            var hud = gameObject.AddComponent<MatchHUD>();
            hud.Build(hudCanvas);

            var audio = gameObject.AddComponent<SimpleAudio>();
            var playersRoot = new GameObject("Players");
            GameObject marker = BuildControlledMarker();

            var match = gameObject.AddComponent<MatchManager>();
            match.Initialize(ball, controls, hud, audio, playersRoot.transform, humanoidPlayerPrefab, marker);
            broadcastCamera.target = ball.transform;
        }

        private static void BuildLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.35f, 0.45f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.2f, 0.12f);
            Camera.main.backgroundColor = new Color(0.35f, 0.58f, 0.85f);

            var sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        }

        private static BallController BuildBall()
        {
            var ballGo = new GameObject("Ball");
            ballGo.transform.position = new Vector3(0f, 0.22f, 0f);
            var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.name = "BallVisual";
            Object.Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(ballGo.transform, false);
            visual.transform.localScale = Vector3.one * 0.44f;
            visual.GetComponent<Renderer>().material = CreateBallMaterial();
            SphereCollider collider = ballGo.AddComponent<SphereCollider>();
            collider.radius = 0.22f;
            var physics = new PhysicMaterial("BallPhysics")
            {
                bounciness = 0.55f,
                dynamicFriction = 0.45f,
                staticFriction = 0.5f,
                bounceCombine = PhysicMaterialCombine.Average
            };
            collider.material = physics;
            ballGo.AddComponent<Rigidbody>();
            return ballGo.AddComponent<BallController>();
        }

        private static Material CreateBallMaterial()
        {
            var texture = new Texture2D(128, 64, TextureFormat.RGBA32, true);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 128; x++)
            {
                bool patch = ((x / 16) + (y / 16)) % 2 == 0 && (x % 16 > 3 && x % 16 < 13);
                texture.SetPixel(x, y, patch ? new Color(0.06f, 0.06f, 0.1f) : Color.white);
            }
            texture.Apply();
            return new Material(Shader.Find("Standard")) { mainTexture = texture };
        }

        private static BroadcastCamera BuildCamera(Transform ball)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                var cameraGo = new GameObject("Main Camera");
                camera = cameraGo.AddComponent<Camera>();
                cameraGo.tag = "MainCamera";
            }
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 320f;
            camera.transform.position = new Vector3(0f, 30f, -58f);
            BroadcastCamera broadcast = camera.gameObject.AddComponent<BroadcastCamera>();
            broadcast.target = ball;
            return broadcast;
        }

        private static Canvas BuildCanvas(string name, int sortingOrder)
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<StandaloneInputModule>();
            }
            var go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static GameObject BuildControlledMarker()
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "ControlledMarker";
            Object.Destroy(marker.GetComponent<Collider>());
            marker.transform.localScale = new Vector3(1.25f, 0.015f, 1.25f);
            var material = new Material(Shader.Find("Standard"))
            {
                color = new Color(1f, 0.85f, 0.1f, 0.75f)
            };
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = 3000;
            marker.GetComponent<Renderer>().material = material;
            marker.SetActive(false);
            return marker;
        }
    }
}
