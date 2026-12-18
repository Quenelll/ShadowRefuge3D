using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Панелі")]
    public GameObject menuPanel;
    public GameObject controlsPanel;
    public GameObject loadingPanel;

    [Header("Кнопки")]
    public Button continueButton;

    [Header("Екран завантаження / Сюжетні слайди")]
    public Image slideBackdropImage;
    public TMP_Text slideChapterText;
    public TMP_Text slideStoryText;
    public Slider progressSlider;
    public TMP_Text progressPercentText;
    public TMP_Text skipHintText;

    [Header("Налаштування")]
    public string gameSceneName = "ShadowRefugeScene";
    public float slideDuration = 3.2f;

    private bool skipRequested = false;

    private readonly string[] chapterTitles = new string[]
    {
        "РОЗДІЛ I - ПІДВАЛ ПРИХИСТКУ",
        "РОЗДІЛ II - ПОКИНУТА ТАВЕРНА",
        "РОЗДІЛ III - БАШТА ВАРТОВОГО"
    };

    private readonly string[] storyTexts = new string[]
    {
        "Тінь огорнула Забутий Тракт і запечатала вихід стародавніми рунами.\nТи прокидаєшся у темному підвалі, де поруч чекає лише вірний кіт Вакіч...",
        "Знайди шахтарське кайло, ліхтар та зілля. Виламай іржаві прути перед сходами\nта прорвися до покинутої таверни, де вже патрулюють Темні Лицарі.",
        "Піднімися ще вище - на третій поверх, у Башту Вартового.\nЗдолай Капітана Тіні, збери всі 3 Руни та відчини Браму Прихистку!"
    };

    private readonly Color[] slideColors = new Color[]
    {
        new Color(0.06f, 0.08f, 0.14f, 1f),
        new Color(0.12f, 0.07f, 0.08f, 1f),
        new Color(0.05f, 0.11f, 0.16f, 1f)
    };

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        if (menuPanel != null) menuPanel.SetActive(true);
        if (controlsPanel != null) controlsPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(false);

        if (continueButton != null)
            continueButton.interactable = PlayerPrefs.HasKey(GameManager3D.SaveKey);
    }

    void Update()
    {
        if (loadingPanel != null && loadingPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                skipRequested = true;
        }
    }

    public void StartNewGame()
    {
        PlayerPrefs.SetInt(GameManager3D.LoadOnStartKey, 0);
        PlayerPrefs.Save();
        StartCoroutine(PlayStoryAndLoad());
    }

    public void ContinueGame()
    {
        if (!PlayerPrefs.HasKey(GameManager3D.SaveKey)) return;
        PlayerPrefs.SetInt(GameManager3D.LoadOnStartKey, 1);
        PlayerPrefs.Save();
        StartCoroutine(PlayStoryAndLoad());
    }

    public void ToggleControls()
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(!controlsPanel.activeSelf);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private IEnumerator PlayStoryAndLoad()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(true);

        AsyncOperation op = SceneManager.LoadSceneAsync(gameSceneName);
        op.allowSceneActivation = false;

        int totalSlides = storyTexts.Length;
        float totalStoryTime = totalSlides * slideDuration;
        float elapsed = 0f;
        skipRequested = false;

        while (elapsed < totalStoryTime && !skipRequested)
        {
            elapsed += Time.deltaTime;
            int idx = Mathf.Clamp(Mathf.FloorToInt(elapsed / slideDuration), 0, totalSlides - 1);

            if (slideChapterText != null) slideChapterText.text = chapterTitles[idx];
            if (slideStoryText != null) slideStoryText.text = storyTexts[idx];
            if (slideBackdropImage != null)
                slideBackdropImage.color = Color.Lerp(slideBackdropImage.color, slideColors[idx], Time.deltaTime * 3.5f);

            float asyncProgress = Mathf.Clamp01(op.progress / 0.9f);
            float visualProgress = Mathf.Min(asyncProgress, Mathf.Clamp01(elapsed / totalStoryTime));
            if (progressSlider != null) progressSlider.value = visualProgress;
            if (progressPercentText != null) progressPercentText.text = $"Завантаження... {Mathf.RoundToInt(visualProgress * 100f)}%";

            yield return null;
        }

        while (op.progress < 0.9f)
        {
            float p = Mathf.Clamp01(op.progress / 0.9f);
            if (progressSlider != null) progressSlider.value = p;
            if (progressPercentText != null) progressPercentText.text = $"Завантаження... {Mathf.RoundToInt(p * 100f)}%";
            yield return null;
        }

        if (progressSlider != null) progressSlider.value = 1f;
        if (progressPercentText != null) progressPercentText.text = "Завантаження... 100%";
        yield return new WaitForSeconds(0.15f);

        op.allowSceneActivation = true;
    }
}
