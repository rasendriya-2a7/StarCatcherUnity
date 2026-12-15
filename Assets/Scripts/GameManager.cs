using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StarCatcher
{
    /// <summary>
    /// Manages game loop, spawning, score/lives/time HUD, and start/end panels.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Config")]
        public float duration = 60f;
        public float spawnEvery = 0.6f;
        public float meteorChance = 0.24f;
        public int starScore = 10;
        public int initialLives = 3;

        [Header("Prefabs")]
        public GameObject starPrefab;
        public GameObject meteorPrefab;

        [Header("UI")]
        public TMP_Text scoreText;
        public TMP_Text livesText;
        public TMP_Text timeText;
        public TMP_Text statusText;
        public TMP_Text startButtonLabel;
        public GameObject messagePanel;

        [Header("Effects & Audio")]
        public AudioSource audioSource;
        public AudioClip starCatchClip;
        public ParticleSystem starCatchEffectPrefab;

        [Header("Spawn Bounds")]
        public float spawnMinX = -8f;
        public float spawnMaxX = 8f;
        public float spawnY = 5.6f;

        public bool IsPlaying { get; private set; }
        public int Score => _score;
        public int Lives => _lives;
        public int HighScore => _highScore;

        private const string HighScoreKey = "StarCatcher_HighScore";

        private int _score;
        private int _lives;
        private int _highScore;
        private float _elapsed;
        private float _spawnTimer;
        private PlayerController _player;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _player = FindFirstObjectByType<PlayerController>();
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
            _highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        }

        private void Start()
        {
            _score = 0;
            _lives = initialLives;
            _elapsed = 0f;
            IsPlaying = false;
            _highScore = PlayerPrefs.GetInt(HighScoreKey, 0);

            if (startButtonLabel != null)
            {
                startButtonLabel.text = "Mulai permainan";
            }
            if (statusText != null)
            {
                statusText.text = "Siap dimainkan.";
            }

            ShowMessage("Siap menangkap bintang?", $"Klik Mulai permainan\nSkor tertinggi: {_highScore}");
            UpdateHud();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                StartGame();
                return;
            }

            if (!IsPlaying)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            _spawnTimer += Time.deltaTime;

            if (_spawnTimer >= spawnEvery)
            {
                _spawnTimer = 0f;
                SpawnItem();
            }

            UpdateHud();

            if (_lives <= 0 || _elapsed >= duration)
            {
                EndGame();
            }
        }

        public void StartGame()
        {
            ClearFallingItems();

            _score = 0;
            _lives = initialLives;
            _elapsed = 0f;
            _spawnTimer = 0f;
            IsPlaying = true;

            if (_player == null)
            {
                _player = FindFirstObjectByType<PlayerController>();
            }
            _player?.ResetPosition();

            if (messagePanel != null)
            {
                messagePanel.SetActive(false);
            }
            if (startButtonLabel != null)
            {
                startButtonLabel.text = "Mulai ulang";
            }
            if (statusText != null)
            {
                statusText.text = "Permainan berlangsung. Tangkap bintang kuning!";
            }

            UpdateHud();
        }

        public void HandleItemCaught(bool isMeteor, Vector3 position)
        {
            if (!IsPlaying)
            {
                return;
            }

            if (isMeteor)
            {
                _lives--;
            }
            else
            {
                _score += starScore;
                PlayStarCatchEffects(position);
            }

            UpdateHud();

            if (_lives <= 0)
            {
                EndGame();
            }
        }

        private void SpawnItem()
        {
            bool spawnMeteor = Random.value < meteorChance;
            GameObject prefab = spawnMeteor ? meteorPrefab : starPrefab;
            if (prefab == null)
            {
                return;
            }

            Vector3 spawnPos = new Vector3(Random.Range(spawnMinX, spawnMaxX), spawnY, 0f);
            GameObject instance = Instantiate(prefab, spawnPos, Quaternion.identity);
            var item = instance.GetComponent<FallingItem>();
            if (item != null)
            {
                item.isMeteor = spawnMeteor;
                item.fallSpeed = (130f + _elapsed * 2f + Random.Range(0f, 65f)) / 45f;
            }
        }

        private void PlayStarCatchEffects(Vector3 position)
        {
            if (audioSource != null && starCatchClip != null)
            {
                audioSource.PlayOneShot(starCatchClip);
            }

            if (starCatchEffectPrefab != null)
            {
                ParticleSystem fx = Instantiate(starCatchEffectPrefab, position, Quaternion.identity);
                fx.Play();
                if (Application.isPlaying)
                {
                    Destroy(fx.gameObject, 1.5f);
                }
                else
                {
                    DestroyImmediate(fx.gameObject);
                }
            }
        }

        private void EndGame()
        {
            IsPlaying = false;
            ClearFallingItems();
            UpdateHud();

            bool isNewHighScore = _score > _highScore;
            if (isNewHighScore)
            {
                _highScore = _score;
                PlayerPrefs.SetInt(HighScoreKey, _highScore);
                PlayerPrefs.Save();
            }

            string title = isNewHighScore ? "Rekor baru!" : "Permainan selesai";
            string subtitle = $"Skor akhir: {_score}\nSkor tertinggi: {_highScore}";
            ShowMessage(title, subtitle);

            if (statusText != null)
            {
                statusText.text = $"Selesai! Skor akhir {_score} (Tertinggi: {_highScore}). Tekan Mulai ulang untuk mencoba lagi.";
            }
        }

        private void UpdateHud()
        {
            if (scoreText != null)
            {
                scoreText.text = "Skor " + _score;
            }
            if (livesText != null)
            {
                livesText.text = "Nyawa " + Mathf.Max(0, _lives);
            }
            if (timeText != null)
            {
                int remaining = Mathf.Max(0, Mathf.CeilToInt(duration - _elapsed));
                timeText.text = remaining + " detik";
            }
        }

        private void ShowMessage(string title, string subtitle)
        {
            if (messagePanel == null)
            {
                return;
            }

            messagePanel.SetActive(true);
            TMP_Text[] texts = messagePanel.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length >= 1)
            {
                texts[0].text = title;
            }
            if (texts.Length >= 2)
            {
                texts[1].text = subtitle;
            }
        }

        private static void ClearFallingItems()
        {
            var items = FindObjectsByType<FallingItem>(FindObjectsSortMode.None);
            foreach (var item in items)
            {
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            }
        }
    }
}
