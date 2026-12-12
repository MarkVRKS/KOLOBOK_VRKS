using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Префабы")]
    public GameObject coinPrefab;
    public GameObject treePrefab;
    public GameObject mudPatchPrefab;

    [Header("Арена и рандомные деревья внутри")]
    public float arenaHalfSize = 35f;
    public int arenaTreeCount = 12;
    public float minTreeSpacing = 15f;
    public float centerSafeRadius = 9f;

    [Header("Грязь (замедление на 3 сек)")]
    public int mudPatchCount = 0;
    public float minMudSpacing = 6f;
    public float mudSlowMultiplier = 0.4f;
    public float mudSlowDuration = 3f;

    [Header("Монеты")]
    public int totalCoins = 10;
    public int coinsOnTrees = 5;
    public float groundCoinHeight = 1.25f;

    [Header("Переход на следующий уровень")]
    [Tooltip("Имя сцены следующего уровня (например, Level2). Оставь пустым на последнем уровне")]
    public string nextLevelSceneName = "";
    public Button nextLevelButton;

    [Header("Интерфейс (UI)")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI timerText;
    public GameObject endPanel;
    public TextMeshProUGUI endTitleText;
    public TextMeshProUGUI endDetailsText;
    public Button restartButton;

    [Header("Меню паузы")]
    public GameObject pausePanel;
    public Button resumeButton;
    public Button pauseRestartButton;

    [Header("Возврат в главное меню (выбор уровня)")]
    [Tooltip("Имя сцены главного меню")]
    public string mainMenuSceneName = "MainMenu";
    [Tooltip("Если пусто — кнопка будет создана автоматически в правом нижнем углу")]
    public Button menuButton;

    public bool IsGameActive { get; private set; } = true;
    public bool IsPaused { get; private set; } = false;

    private bool isGameEnded = false;
    private int score = 0;
    private float elapsedTime = 0f;
    private readonly List<Vector3> spawnedTreePositions = new List<Vector3>();
    private readonly List<Vector3> spawnedMudPositions = new List<Vector3>();
    private readonly List<Transform> availableBranchPoints = new List<Transform>();

    void Start()
    {
        Time.timeScale = 1f;
        IsGameActive = true;
        IsPaused = false;
        isGameEnded = false;

        if (endPanel != null) endPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(false);

        if (restartButton != null) {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(RestartGame);
        }
        if (nextLevelButton != null) {
            nextLevelButton.onClick.RemoveAllListeners();
            nextLevelButton.onClick.AddListener(LoadNextLevel);
        }
        if (resumeButton != null) {
            resumeButton.onClick.RemoveAllListeners();
            resumeButton.onClick.AddListener(ResumeGame);
        }
        if (pauseRestartButton != null) {
            pauseRestartButton.onClick.RemoveAllListeners();
            pauseRestartButton.onClick.AddListener(RestartGame);
        }

        EnsureMenuButton();

        SpawnArenaTrees();
        SpawnMudPatches();
        SpawnCoins();
        UpdateScoreText();
        UpdateTimerText();
    }

    void Update()
    {
        if (isGameEnded) {
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return)) {
                RestartGame();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) {
            TogglePause();
        }

        if (IsPaused) return;

        elapsedTime += Time.deltaTime;
        UpdateTimerText();
    }

    public void TogglePause()
    {
        if (isGameEnded) return;
        if (IsPaused) ResumeGame();
        else PauseGame();
    }

    public void PauseGame()
    {
        if (isGameEnded || IsPaused) return;
        IsPaused = true;
        IsGameActive = false;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (pausePanel != null) pausePanel.SetActive(true);
        ShowMenuButton(true);
    }

    public void ResumeGame()
    {
        if (isGameEnded || !IsPaused) return;
        IsPaused = false;
        IsGameActive = true;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        ShowMenuButton(false);
    }

    // кнопка возврата в главное меню, создаётся сама если её не повесили в инспекторе
    private void EnsureMenuButton()
    {
        if (menuButton == null) {
            menuButton = CreateRuntimeMenuButton();
        }
        if (menuButton != null) {
            menuButton.onClick.RemoveAllListeners();
            menuButton.onClick.AddListener(LoadMainMenu);
            menuButton.gameObject.SetActive(false);
        }
    }

    private void ShowMenuButton(bool visible)
    {
        if (menuButton != null) menuButton.gameObject.SetActive(visible);
    }

    private Button CreateRuntimeMenuButton()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) {
            Debug.LogWarning("[GameManager] Нет Canvas — кнопка «Меню уровней» не создана.");
            return null;
        }

        GameObject go = new GameObject("MenuButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-30f, 30f);
        rt.sizeDelta = new Vector2(330f, 74f);

        Image img = go.GetComponent<Image>();
        img.color = new Color(0.24f, 0.28f, 0.34f, 0.95f);

        GameObject txtGo = new GameObject("Text (TMP)", typeof(RectTransform));
        txtGo.transform.SetParent(go.transform, false);
        RectTransform trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        TextMeshProUGUI txt = txtGo.AddComponent<TextMeshProUGUI>();
        txt.text = "Меню уровней";
        txt.fontSize = 30;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        if (TMP_Settings.defaultFontAsset != null) txt.font = TMP_Settings.defaultFontAsset;

        return go.GetComponent<Button>();
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName)) {
            SceneManager.LoadScene(mainMenuSceneName);
        } else {
            Debug.LogError($"[GameManager] Сцена главного меню '{mainMenuSceneName}' не найдена в Build Settings!");
        }
    }

    private void SpawnArenaTrees()
    {
        if (treePrefab == null) return;
        int attempts = 0;
        int maxAttempts = arenaTreeCount * 40;
        float limit = arenaHalfSize - 4f;
        while (spawnedTreePositions.Count < arenaTreeCount && attempts < maxAttempts) {
            attempts++;
            Vector3 candidate = new Vector3(Random.Range(-limit, limit), 0f, Random.Range(-limit, limit));
            if (candidate.magnitude < centerSafeRadius) continue;
            bool tooClose = false;
            foreach (Vector3 pos in spawnedTreePositions) {
                if (Vector3.Distance(candidate, pos) < minTreeSpacing) {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;
            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject tree = Instantiate(treePrefab, candidate, rot);
            spawnedTreePositions.Add(candidate);
            TreeClimbZone zone = tree.GetComponentInChildren<TreeClimbZone>();
            if (zone != null && zone.coinSpawnPoints != null) {
                availableBranchPoints.AddRange(zone.coinSpawnPoints);
            }
        }
    }

    private void SpawnMudPatches()
    {
        if (mudPatchPrefab == null || mudPatchCount <= 0) return;

        int attempts = 0;
        int maxAttempts = mudPatchCount * 45;
        float limit = arenaHalfSize - 4f;

        while (spawnedMudPositions.Count < mudPatchCount && attempts < maxAttempts) {
            attempts++;
            Vector3 candidate = new Vector3(Random.Range(-limit, limit), 0.03f, Random.Range(-limit, limit));
            if (candidate.magnitude < 5.5f) continue;

            bool nearTree = false;
            foreach (Vector3 treePos in spawnedTreePositions) {
                if (Vector2.Distance(new Vector2(candidate.x, candidate.z), new Vector2(treePos.x, treePos.z)) < 3.6f) {
                    nearTree = true;
                    break;
                }
            }
            if (nearTree) continue;

            bool tooCloseToMud = false;
            foreach (Vector3 mudPos in spawnedMudPositions) {
                if (Vector3.Distance(candidate, mudPos) < minMudSpacing) {
                    tooCloseToMud = true;
                    break;
                }
            }
            if (tooCloseToMud) continue;

            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject patch = Instantiate(mudPatchPrefab, candidate, rot);
            spawnedMudPositions.Add(candidate);

            float scaleXZ = Random.Range(0.85f, 1.45f);
            patch.transform.localScale = new Vector3(scaleXZ, 1f, scaleXZ * Random.Range(0.8f, 1.25f));

            MudPatch mud = patch.GetComponent<MudPatch>();
            if (mud != null) {
                mud.slowMultiplier = mudSlowMultiplier;
                mud.slowDuration = mudSlowDuration;
            }
        }
    }

    private void SpawnCoins()
    {
        if (coinPrefab == null) return;
        int spawned = 0;
        int targetTreeCoins = Mathf.Min(coinsOnTrees, totalCoins, availableBranchPoints.Count);
        for (int i = 0; i < targetTreeCoins; i++) {
            int idx = Random.Range(0, availableBranchPoints.Count);
            Transform point = availableBranchPoints[idx];
            availableBranchPoints.RemoveAt(idx);
            Instantiate(coinPrefab, point.position, Quaternion.identity);
            spawned++;
        }
        float limit = arenaHalfSize - 3f;
        int attempts = 0;
        while (spawned < totalCoins && attempts < 400) {
            attempts++;
            Vector3 pos = new Vector3(Random.Range(-limit, limit), groundCoinHeight, Random.Range(-limit, limit));
            bool insideTree = false;
            foreach (Vector3 treePos in spawnedTreePositions) {
                if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(treePos.x, treePos.z)) < 4.5f) {
                    insideTree = true;
                    break;
                }
            }
            if (insideTree) continue;
            Instantiate(coinPrefab, pos, Quaternion.identity);
            spawned++;
        }
        while (spawned < totalCoins) {
            Vector3 fallbackPos = new Vector3(Random.Range(-6f, 6f), groundCoinHeight, Random.Range(-6f, 6f));
            Instantiate(coinPrefab, fallbackPos, Quaternion.identity);
            spawned++;
        }
    }

    public void AddScore() {
        if (!IsGameActive) return;
        score++;
        UpdateScoreText();
        if (score >= totalCoins) {
            bool hasNext = !string.IsNullOrEmpty(nextLevelSceneName);
            ShowEndScreen(
                "Уровень пройден!",
                hasNext
                    ? $"Собраны все {totalCoins} монет!\nВремя прохождения: {FormatTime(elapsedTime)}"
                    : $"Собраны все {totalCoins} монет!\nВремя прохождения: {FormatTime(elapsedTime)}\n\nНажми кнопку ниже или клавишу R",
                hasNext
            );
        }
    }

    public void TriggerGameOver()
    {
        if (!IsGameActive) return;
        ShowEndScreen(
            "Лиса поймала Колобка!",
            $"Собрано монет: {score} / {totalCoins}\nВремя: {FormatTime(elapsedTime)}\n\nНажми кнопку ниже или клавишу R",
            false
        );
    }

    private void ShowEndScreen(string title, string details, bool showNextLevel)
    {
        isGameEnded = true;
        IsPaused = false;
        IsGameActive = false;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(true);
        if (endTitleText != null) endTitleText.text = title;
        if (endDetailsText != null) endDetailsText.text = details;
        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(showNextLevel);
        ShowMenuButton(true);
    }

    public void LoadNextLevel()
    {
        if (string.IsNullOrEmpty(nextLevelSceneName)) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextLevelSceneName);
    }

    public void RestartGame() {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void UpdateScoreText() {
        if (scoreText != null) {
            scoreText.text = $"Монеты: {score} / {totalCoins}";
        }
    }

    private void UpdateTimerText() {
        if (timerText != null) {
            timerText.text = "Время: " + FormatTime(elapsedTime);
        }
    }

    private string FormatTime(float time) {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        int tenths = Mathf.FloorToInt((time * 10f) % 10f);
        return $"{minutes:00}:{seconds:00}.{tenths}";
    }
}