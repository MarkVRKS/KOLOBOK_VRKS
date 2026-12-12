using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    [Header("Названия сцен уровней")]
    public string level1SceneName = "SampleScene";
    public string level2SceneName = "Level2";

    [Header("Кнопки выбора уровня и старта")]
    public Button level1Button;
    public Button level2Button;
    public Button playButton;

    [Header("Подсветка выбранного уровня")]
    public TextMeshProUGUI selectedLevelText;
    public Color normalButtonColor = new Color(0.24f, 0.28f, 0.34f, 1f);
    public Color selectedButtonColor = new Color(0.22f, 0.65f, 0.36f, 1f);

    [Header("Громкость фоновой музыки")]
    [Tooltip("Если пусто — ползунок создаётся автоматически под кнопкой «ИГРАТЬ»")]
    public Slider volumeSlider;
    public TextMeshProUGUI volumeLabel;

    private string selectedSceneName;
    private string selectedLabel;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (level1Button != null) {
            level1Button.onClick.RemoveAllListeners();
            level1Button.onClick.AddListener(SelectLevel1);
        }
        if (level2Button != null) {
            level2Button.onClick.RemoveAllListeners();
            level2Button.onClick.AddListener(SelectLevel2);
        }
        if (playButton != null) {
            playButton.onClick.RemoveAllListeners();
            playButton.onClick.AddListener(PlaySelectedLevel);
        }

        SelectLevel1();

        EnsureVolumeUI();
    }

    // ползунок громкости создаётся кодом, чтобы не трогать сцену меню
    private void EnsureVolumeUI()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        float startVolume = PlayerPrefs.GetFloat(
            AudioManager.VolumePrefsKey, AudioManager.DefaultVolume);

        if (volumeLabel == null) {
            GameObject labelGo = new GameObject("VolumeLabel", typeof(RectTransform));
            labelGo.transform.SetParent(canvas.transform, false);
            RectTransform lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.5f, 0.5f);
            lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.anchoredPosition = new Vector2(0f, -315f);
            lrt.sizeDelta = new Vector2(700f, 44f);

            volumeLabel = labelGo.AddComponent<TextMeshProUGUI>();
            volumeLabel.fontSize = 28;
            volumeLabel.alignment = TextAlignmentOptions.Center;
            volumeLabel.color = new Color(0.85f, 0.9f, 0.85f, 1f);
            if (TMP_Settings.defaultFontAsset != null) volumeLabel.font = TMP_Settings.defaultFontAsset;
        }

        if (volumeSlider == null) {
            GameObject sliderGo = new GameObject("VolumeSlider", typeof(RectTransform));
            sliderGo.transform.SetParent(canvas.transform, false);
            RectTransform srt = sliderGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0f, -370f);
            srt.sizeDelta = new Vector2(560f, 30f);

            // фон ползунка
            GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bg.transform.SetParent(sliderGo.transform, false);
            RectTransform brt = bg.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.1f, 0.12f, 0.15f, 0.9f);

            // «ручка» ползунка
            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            handle.transform.SetParent(sliderGo.transform, false);
            RectTransform hrt = handle.GetComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.pivot = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = new Vector2(26f, -6f);
            handle.GetComponent<Image>().color = selectedButtonColor;

            volumeSlider = sliderGo.AddComponent<Slider>();
            volumeSlider.direction = Slider.Direction.LeftToRight;
            volumeSlider.fillRect = null;
            volumeSlider.handleRect = hrt;
            volumeSlider.targetGraphic = handle.GetComponent<Image>();
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.wholeNumbers = false;
        }

        volumeSlider.onValueChanged.RemoveAllListeners();
        volumeSlider.value = startVolume;
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        OnVolumeChanged(startVolume);
    }

    private void OnVolumeChanged(float value)
    {
        if (volumeLabel != null) {
            volumeLabel.text = "Громкость музыки: " + Mathf.RoundToInt(value * 100f) + "%";
        }
        if (AudioManager.Instance != null) {
            AudioManager.Instance.SetVolume(value);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return)) {
            PlaySelectedLevel();
        }
    }

    public void SelectLevel1()
    {
        selectedSceneName = level1SceneName;
        selectedLabel = "Уровень 1 — Лесная поляна (10 монет)";
        RefreshVisuals(isLevel1: true);
    }

    public void SelectLevel2()
    {
        selectedSceneName = level2SceneName;
        selectedLabel = "Уровень 2 — Грязь и погоня (15 монет)";
        RefreshVisuals(isLevel1: false);
    }

    public void PlaySelectedLevel()
    {
        if (string.IsNullOrEmpty(selectedSceneName)) return;
        if (!Application.CanStreamedLevelBeLoaded(selectedSceneName)) {
            Debug.LogError($"[MainMenu] Сцена '{selectedSceneName}' не найдена в Build Settings (File > Build Settings)!");
            return;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(selectedSceneName);
    }

    private void RefreshVisuals(bool isLevel1)
    {
        if (selectedLevelText != null) {
            selectedLevelText.text = "Выбран: " + selectedLabel;
        }
        SetButtonColor(level1Button, isLevel1 ? selectedButtonColor : normalButtonColor);
        SetButtonColor(level2Button, !isLevel1 ? selectedButtonColor : normalButtonColor);
    }

    private void SetButtonColor(Button btn, Color color)
    {
        if (btn == null) return;

        // цвета идём через ColorBlock, иначе Button после наведения вернёт белый
        ColorBlock colors = btn.colors;
        colors.normalColor = color;
        colors.highlightedColor = new Color(
            Mathf.Min(color.r * 1.25f, 1f),
            Mathf.Min(color.g * 1.25f, 1f),
            Mathf.Min(color.b * 1.25f, 1f),
            color.a);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(color.r * 0.8f, color.g * 0.8f, color.b * 0.8f, color.a);
        btn.colors = colors;

        Image img = btn.GetComponent<Image>();
        if (img != null) img.color = color;
    }
}