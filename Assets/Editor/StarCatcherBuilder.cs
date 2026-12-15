using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace StarCatcher.Editor
{
    public static class StarCatcherBuilder
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        public static void Step1_ConfigureSprites()
        {
            string[] sprites =
            {
                "Assets/Sprites/Star.png",
                "Assets/Sprites/Meteor.png",
                "Assets/Sprites/Paddle.png"
            };

            foreach (string path in sprites)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogError("Missing TextureImporter for " + path);
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsToUnits = 100f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Step1_ConfigureSprites completed.");
        }

        public static void Step2_AddPlayer()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(13f / 255f, 32f / 255f, 53f / 255f, 1f);
            }

            var existingPlayer = GameObject.Find("Player");
            if (existingPlayer != null)
            {
                Object.DestroyImmediate(existingPlayer);
            }

            var paddleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Paddle.png");
            var playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, -3.9f, 0f);

            var sr = playerGo.AddComponent<SpriteRenderer>();
            sr.sprite = paddleSprite;
            sr.sortingOrder = 1;

            var box = playerGo.AddComponent<BoxCollider2D>();
            box.isTrigger = false;
            if (paddleSprite != null)
            {
                box.size = paddleSprite.bounds.size;
            }

            var rb = playerGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var controller = playerGo.AddComponent<PlayerController>();
            controller.minX = -8f;
            controller.maxX = 8f;
            controller.playerSpeed = 9.5f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Step2_AddPlayer completed.");
        }

        public static void Step3_AddPrefabs()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            CreateFallingPrefab("Star", "Assets/Sprites/Star.png", false, "Assets/Prefabs/Star.prefab");
            CreateFallingPrefab("Meteor", "Assets/Sprites/Meteor.png", true, "Assets/Prefabs/Meteor.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Step3_AddPrefabs completed.");
        }

        private static void CreateFallingPrefab(string name, string spritePath, bool isMeteor, string prefabPath)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            var go = new GameObject(name);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 2;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            if (sprite != null)
            {
                col.radius = Mathf.Min(sprite.bounds.extents.x, sprite.bounds.extents.y) * 0.9f;
            }

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;

            var falling = go.AddComponent<FallingItem>();
            falling.isMeteor = isMeteor;

            PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
        }

        public static void Step4_AddGameManager()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var existingGm = GameObject.Find("GameManager");
            if (existingGm != null)
            {
                Object.DestroyImmediate(existingGm);
            }

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.duration = 60f;
            gm.spawnEvery = 0.6f;
            gm.meteorChance = 0.24f;
            gm.starScore = 10;
            gm.initialLives = 3;
            gm.starPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Star.prefab");
            gm.meteorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Meteor.prefab");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Step4_AddGameManager completed.");
        }

        public static void Step5_AddUI()
        {
            EnsureTmpEssentials();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var existingCanvas = GameObject.Find("Canvas");
            if (existingCanvas != null)
            {
                Object.DestroyImmediate(existingCanvas);
            }
            var existingEventSystem = GameObject.Find("EventSystem");
            if (existingEventSystem != null)
            {
                Object.DestroyImmediate(existingEventSystem);
            }

            var gmGo = GameObject.Find("GameManager");
            var gm = gmGo != null ? gmGo.GetComponent<GameManager>() : null;
            var player = Object.FindFirstObjectByType<PlayerController>();

            // Canvas
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(800f, 450f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Color cyan = new Color(123f / 255f, 231f / 255f, 235f / 255f, 1f);
            Color lightText = new Color(230f / 255f, 243f / 255f, 255f / 255f, 1f);
            Color mutedText = new Color(167f / 255f, 187f / 255f, 207f / 255f, 1f);
            Color gold = new Color(247f / 255f, 195f / 255f, 94f / 255f, 1f);
            Color darkBlueBtn = new Color(23f / 255f, 49f / 255f, 75f / 255f, 1f);
            Color darkInk = new Color(20f / 255f, 32f / 255f, 46f / 255f, 1f);
            Color panelBg = new Color(8f / 255f, 19f / 255f, 33f / 255f, 0.85f);

            // Top HUD Texts: Skor, Nyawa, Waktu
            var skorText = CreateTmpText("Skor", canvasGo.transform, "Skor 0", 20f, FontStyles.Bold, cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -12f), new Vector2(200f, 32f),
                TextAlignmentOptions.MidlineLeft);

            var nyawaText = CreateTmpText("Nyawa", canvasGo.transform, "Nyawa 3", 20f, FontStyles.Normal, cyan,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(200f, 32f),
                TextAlignmentOptions.Center);

            var waktuText = CreateTmpText("Waktu", canvasGo.transform, "60 detik", 20f, FontStyles.Normal, cyan,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -12f), new Vector2(200f, 32f),
                TextAlignmentOptions.MidlineRight);

            // Status Text at bottom
            var statusText = CreateTmpText("Status", canvasGo.transform, "Siap dimainkan.", 14f, FontStyles.Bold, mutedText,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(760f, 24f),
                TextAlignmentOptions.Center);

            // MessagePanel (2 texts inside)
            var panelGo = new GameObject("MessagePanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            var panelRect = panelGo.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = new Vector2(0f, 20f);
            panelRect.sizeDelta = new Vector2(460f, 140f);
            var panelImg = panelGo.AddComponent<Image>();
            panelImg.color = panelBg;

            CreateTmpText("TitleText", panelGo.transform, "Siap menangkap bintang?", 26f, FontStyles.Bold, gold,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 28f), new Vector2(430f, 40f),
                TextAlignmentOptions.Center);

            CreateTmpText("SubtitleText", panelGo.transform, "Klik Mulai permainan\nSkor tertinggi: 0", 18f, FontStyles.Normal, lightText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(430f, 56f),
                TextAlignmentOptions.Center);

            // Buttons: Kiri, Mulai, Kanan
            var kiriBtn = CreateButton("Kiri", canvasGo.transform, "< Kiri", darkBlueBtn, Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 38f), new Vector2(120f, 40f));
            var kiriHold = kiriBtn.gameObject.AddComponent<HoldButton>();
            kiriHold.isLeft = true;
            kiriHold.player = player;

            var mulaiBtn = CreateButton("Mulai", canvasGo.transform, "Mulai permainan", gold, darkInk,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(180f, 40f));
            var mulaiLabel = mulaiBtn.GetComponentInChildren<TMP_Text>();
            if (gm != null)
            {
                UnityEventTools.AddPersistentListener(mulaiBtn.onClick, gm.StartGame);
            }

            var kananBtn = CreateButton("Kanan", canvasGo.transform, "Kanan >", darkBlueBtn, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 38f), new Vector2(120f, 40f));
            var kananHold = kananBtn.gameObject.AddComponent<HoldButton>();
            kananHold.isLeft = false;
            kananHold.player = player;

            // EventSystem with InputSystemUIInputModule
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Bind UI to GameManager
            if (gm != null)
            {
                gm.scoreText = skorText;
                gm.livesText = nyawaText;
                gm.timeText = waktuText;
                gm.statusText = statusText;
                gm.startButtonLabel = mulaiLabel;
                gm.messagePanel = panelGo;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Step5_AddUI completed.");
        }

        private static void EnsureTmpEssentials()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                return;
            }

            string pkgRoot = Path.GetFullPath("Library/PackageCache");
            if (!Directory.Exists(pkgRoot))
            {
                return;
            }

            string[] found = Directory.GetFiles(pkgRoot, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
            if (found.Length > 0)
            {
                AssetDatabase.ImportPackage(found[0], false);
                AssetDatabase.Refresh();
                Debug.Log("Imported TMP Essential Resources from " + found[0]);
            }
        }

        private static TMP_Text CreateTmpText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            FontStyles style,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            var font = ResolveTmpFont();
            if (font != null)
            {
                tmp.font = font;
            }
            return tmp;
        }

        private static TMP_FontAsset ResolveTmpFont()
        {
            var direct = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (direct != null)
            {
                return direct;
            }

            var fromResources = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fromResources != null)
            {
                return fromResources;
            }

            return TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color labelColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var textGo = new GameObject("Text (TMP)");
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 16f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = labelColor;
            tmp.alignment = TextAlignmentOptions.Center;
            var font = ResolveTmpFont();
            if (font != null)
            {
                tmp.font = font;
            }

            return btn;
        }

        public static void Step6_AddEffects()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Create StarCatchEffect prefab
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            const string effectPrefabPath = "Assets/Prefabs/StarCatchEffect.prefab";
            var fxGo = new GameObject("StarCatchEffect");
            var ps = fxGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new Color(247f / 255f, 195f / 255f, 94f / 255f, 1f);
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var psRenderer = fxGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.sortingOrder = 5;
            var particleMat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat")
                              ?? AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            if (particleMat != null)
            {
                psRenderer.sharedMaterial = particleMat;
            }

            var savedEffectPrefab = PrefabUtility.SaveAsPrefabAsset(fxGo, effectPrefabPath);
            Object.DestroyImmediate(fxGo);

            // Configure GameManager AudioSource, AudioClip, and ParticleSystem prefab
            var gm = Object.FindFirstObjectByType<GameManager>();
            if (gm == null)
            {
                throw new System.InvalidOperationException("GameManager not found in SampleScene.");
            }

            var audioSource = gm.GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gm.gameObject.AddComponent<AudioSource>();
            }
            audioSource.playOnAwake = false;

            var starClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/StarCatch.wav");
            if (starClip == null)
            {
                throw new System.InvalidOperationException("Missing AudioClip at Assets/Audio/StarCatch.wav.");
            }

            gm.audioSource = audioSource;
            gm.starCatchClip = starClip;
            gm.starCatchEffectPrefab = savedEffectPrefab.GetComponent<ParticleSystem>();

            // Ensure MessagePanel SubtitleText has enough room for 2 lines (score + high score)
            if (gm.messagePanel != null)
            {
                var titleTransform = gm.messagePanel.transform.Find("TitleText");
                if (titleTransform != null)
                {
                    var rt = titleTransform.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(0f, 28f);
                }

                var subTransform = gm.messagePanel.transform.Find("SubtitleText");
                if (subTransform != null)
                {
                    var rt = subTransform.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(0f, -20f);
                    rt.sizeDelta = new Vector2(430f, 56f);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Step6_AddEffects completed.");
        }

        public static void VerifyProject()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var cam = Camera.main;
            if (cam == null || !cam.orthographic || !Mathf.Approximately(cam.orthographicSize, 5f))
            {
                throw new System.Exception("Main Camera configuration invalid.");
            }

            var player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null || !player.CompareTag("Player"))
            {
                throw new System.Exception("Player missing or wrong tag.");
            }
            var playerBox = player.GetComponent<BoxCollider2D>();
            var playerRb = player.GetComponent<Rigidbody2D>();
            if (playerBox == null || playerBox.isTrigger || playerRb == null || playerRb.bodyType != RigidbodyType2D.Kinematic)
            {
                throw new System.Exception("Player Collider2D/Rigidbody2D invalid.");
            }

            var starPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Star.prefab");
            var meteorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Meteor.prefab");
            var effectPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/StarCatchEffect.prefab");
            if (starPrefab == null || meteorPrefab == null || effectPrefab == null)
            {
                throw new System.Exception("Missing prefabs (Star, Meteor, or StarCatchEffect).");
            }
            if (starPrefab.GetComponent<FallingItem>().isMeteor || !meteorPrefab.GetComponent<FallingItem>().isMeteor)
            {
                throw new System.Exception("FallingItem.isMeteor flag mismatch on prefabs.");
            }

            var gm = Object.FindFirstObjectByType<GameManager>();
            if (gm == null || gm.starPrefab == null || gm.meteorPrefab == null ||
                gm.scoreText == null || gm.livesText == null || gm.timeText == null ||
                gm.statusText == null || gm.startButtonLabel == null || gm.messagePanel == null ||
                gm.audioSource == null || gm.starCatchClip == null || gm.starCatchEffectPrefab == null)
            {
                throw new System.Exception("GameManager has unassigned references.");
            }

            var es = Object.FindFirstObjectByType<EventSystem>();
            if (es == null || es.GetComponent<InputSystemUIInputModule>() == null)
            {
                throw new System.Exception("EventSystem or InputSystemUIInputModule missing.");
            }

            // Exercise GameManager runtime logic cleanly and restore PlayerPrefs afterwards
            const string key = "StarCatcher_HighScore";
            bool hadKey = PlayerPrefs.HasKey(key);
            int prevHigh = PlayerPrefs.GetInt(key, 0);
            try
            {
                PlayerPrefs.DeleteKey(key);
                var awakeMethod = typeof(GameManager).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var startMethod = typeof(GameManager).GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                awakeMethod.Invoke(gm, null);
                startMethod.Invoke(gm, null);

                gm.StartGame();
                if (!gm.IsPlaying || gm.Score != 0 || gm.Lives != gm.initialLives)
                {
                    throw new System.Exception("StartGame failed to initialize state.");
                }

                gm.HandleItemCaught(false, Vector3.zero);
                if (gm.Score != gm.starScore)
                {
                    throw new System.Exception("Star catch did not award score.");
                }

                // Trigger 3 meteor hits to end game and test PlayerPrefs high score
                gm.HandleItemCaught(true, Vector3.zero);
                gm.HandleItemCaught(true, Vector3.zero);
                gm.HandleItemCaught(true, Vector3.zero);

                if (gm.IsPlaying || gm.Lives != 0 || gm.HighScore != gm.starScore || PlayerPrefs.GetInt(key, -1) != gm.starScore)
                {
                    throw new System.Exception($"EndGame/HighScore verification failed. HighScore={gm.HighScore}, Pref={PlayerPrefs.GetInt(key, -1)}");
                }

                var panelTexts = gm.messagePanel.GetComponentsInChildren<TMP_Text>(true);
                if (panelTexts.Length < 2 || panelTexts[0].text != "Rekor baru!" || !panelTexts[1].text.Contains("Skor tertinggi: " + gm.starScore))
                {
                    throw new System.Exception("MessagePanel did not display high score properly.");
                }
            }
            finally
            {
                if (hadKey)
                {
                    PlayerPrefs.SetInt(key, prevHigh);
                }
                else
                {
                    PlayerPrefs.DeleteKey(key);
                }
                PlayerPrefs.Save();

                // Clean up any spawned particle objects and reload scene clean
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            Debug.Log("ALL_VERIFICATIONS_PASSED");
        }
    }
}
