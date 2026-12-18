using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

[Serializable]
public class ShadowRefugeSaveData
{
    public float px, py, pz, ry;
    public int health;
    public int collectedRelics;
    public bool hasPickaxe;
    public int healthPotions;
    public int shadowElixirs;
    public bool hasLantern;
    public bool lanternActive;
    public List<string> collectedIds = new List<string>();
    public List<string> brokenGrateIds = new List<string>();
    public List<string> deadEnemyIds = new List<string>();
}

public class GameManager3D : MonoBehaviour
{
    public static GameManager3D Instance;
    public const string SaveKey = "ShadowRefuge3D_SaveData_v1";
    public const string LoadOnStartKey = "ShadowRefuge3D_LoadOnStart";

    [Header("Налаштування квесту")]
    public int requiredRelics = 3;
    private int collectedRelics = 0;

    [Header("Елементи інтерфейсу (HUD)")]
    public TMP_Text relicsText;
    public TMP_Text interactPromptText;
    public TMP_Text notificationText;
    public TMP_Text objectiveText;

    [Header("Панелі вікон")]
    public GameObject notePanel;
    public TMP_Text noteTitleText;
    public TMP_Text noteBodyText;
    public GameObject pausePanel;
    public GameObject victoryPanel;

    [Header("Посилання на гравця")]
    public FirstPersonController playerController;

    [Header("Звукові ефекти")]
    public AudioSource sfxSource;
    public AudioClip pickupClip;
    public AudioClip paperClip;
    public AudioClip catMeowClip;
    public AudioClip doorLockedClip;
    public AudioClip victoryClip;

    public bool IsGameWon => isGameWon;

    private bool isNoteOpen = false;
    private bool isPaused = false;
    private bool isGameWon = false;
    private float notificationTimer = 0f;
    private int noteOpenedFrame = -1;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        if (sfxSource == null)
            sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();
    }

    void Start()
    {
        if (playerController == null)
            playerController = FindAnyObjectByType<FirstPersonController>();

        UpdateRelicsUI();
        UpdateObjectiveUI();
        HideInteractPrompt();
        if (notificationText != null) notificationText.text = "";
        LockCursor(true);

        if (PlayerPrefs.GetInt(LoadOnStartKey, 0) == 1)
        {
            PlayerPrefs.SetInt(LoadOnStartKey, 0);
            PlayerPrefs.Save();
            LoadProgress();
        }
        else
        {
            ShowNotification("Поговори з котом Вакічем та знайди шахтарське кайло у підвалі!", 4.5f);
        }
    }

    void Update()
    {
        if (isGameWon) return;

        if (isNoteOpen)
        {
            if (Time.frameCount > noteOpenedFrame && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)))
            {
                CloseNotePanel();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
            return;
        }

        if (!isPaused)
        {
            if (Input.GetKeyDown(KeyCode.F5))
                SaveProgress();
            else if (Input.GetKeyDown(KeyCode.F9))
                LoadProgress();
        }

        if (notificationTimer > 0f)
        {
            notificationTimer -= Time.deltaTime;
            if (notificationTimer <= 0f && notificationText != null)
            {
                notificationText.text = "";
            }
        }
    }

    public bool IsGameplayBlocked()
    {
        return isNoteOpen || isPaused || isGameWon || Time.timeScale == 0f;
    }

    public void CollectRelic(string itemName)
    {
        collectedRelics++;
        PlaySFX(pickupClip);
        UpdateRelicsUI();
        UpdateObjectiveUI();

        if (collectedRelics >= requiredRelics)
        {
            ShowNotification($"Знайдено: {itemName}. Усі руни зібрано - відчини Браму Прихистку в таверні!", 4.5f);
        }
        else
        {
            ShowNotification($"Знайдено: {itemName} ({collectedRelics}/{requiredRelics})");
        }
    }

    public bool HasAllRelics() => collectedRelics >= requiredRelics;
    public int GetCollectedCount() => collectedRelics;

    public void OpenNotePanel(string title, string content, bool isCat)
    {
        isNoteOpen = true;
        noteOpenedFrame = Time.frameCount;

        if (notePanel != null) notePanel.SetActive(true);
        if (noteTitleText != null) noteTitleText.text = title;
        if (noteBodyText != null) noteBodyText.text = content;

        PlaySFX(isCat ? catMeowClip : paperClip);
        HideInteractPrompt();
        SetPlayerControl(false);
        LockCursor(false);
    }

    public void CloseNotePanel()
    {
        isNoteOpen = false;
        if (notePanel != null) notePanel.SetActive(false);
        SetPlayerControl(true);
        LockCursor(true);
    }

    public void ShowInteractPrompt(string prompt)
    {
        if (isNoteOpen || isPaused || isGameWon) return;
        if (interactPromptText != null)
        {
            interactPromptText.text = prompt;
            interactPromptText.gameObject.SetActive(true);
        }
    }

    public void HideInteractPrompt()
    {
        if (interactPromptText != null)
        {
            interactPromptText.gameObject.SetActive(false);
        }
    }

    public void ShowNotification(string message, float duration = 3.5f)
    {
        if (notificationText != null)
        {
            notificationText.text = message;
            notificationTimer = duration;
        }
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        if (pausePanel != null) pausePanel.SetActive(isPaused);
        Time.timeScale = isPaused ? 0f : 1f;
        SetPlayerControl(!isPaused);
        LockCursor(!isPaused);
    }

    public void SaveProgress()
    {
        if (playerController == null) return;

        var data = new ShadowRefugeSaveData();
        Vector3 p = playerController.transform.position;
        data.px = p.x;
        data.py = p.y;
        data.pz = p.z;
        data.ry = playerController.transform.eulerAngles.y;
        data.collectedRelics = collectedRelics;

        var combat = playerController.GetComponent<PlayerCombat>();
        data.health = combat != null ? combat.CurrentHealth : 100;

        if (InventorySystem.Instance != null)
        {
            data.hasPickaxe = InventorySystem.Instance.hasPickaxe;
            data.healthPotions = InventorySystem.Instance.healthPotions;
            data.shadowElixirs = InventorySystem.Instance.shadowElixirs;
            data.hasLantern = InventorySystem.Instance.hasLantern;
            data.lanternActive = InventorySystem.Instance.lanternActive;
        }

        foreach (var item in FindObjectsByType<InteractableItem>(FindObjectsInactive.Include))
        {
            if (item.type == InteractableItem.InteractionType.Relic && !item.gameObject.activeSelf)
                data.collectedIds.Add(item.gameObject.name);
        }

        foreach (var pk in FindObjectsByType<InventoryPickup>(FindObjectsInactive.Include))
        {
            if (!pk.gameObject.activeSelf)
                data.collectedIds.Add(pk.pickupId);
        }

        foreach (var gr in FindObjectsByType<BreakableGrate>(FindObjectsInactive.Include))
        {
            if (gr.IsBroken)
                data.brokenGrateIds.Add(gr.grateId);
        }

        foreach (var en in FindObjectsByType<ShadowEnemy>(FindObjectsInactive.Include))
        {
            if (en.IsDead)
                data.deadEnemyIds.Add(en.enemyId);
        }

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
        PlaySFX(paperClip);
        ShowNotification("Гру збережено! ([F9] - завантажити)", 2.5f);
    }

    public void LoadProgress()
    {
        if (!PlayerPrefs.HasKey(SaveKey))
        {
            ShowNotification("Збережень ще немає ([F5] - зберегти).", 2.5f);
            return;
        }

        var data = JsonUtility.FromJson<ShadowRefugeSaveData>(PlayerPrefs.GetString(SaveKey));
        if (data == null) return;

        if (playerController != null)
        {
            var cc = playerController.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerController.transform.position = new Vector3(data.px, data.py, data.pz);
            playerController.transform.rotation = Quaternion.Euler(0f, data.ry, 0f);
            if (cc != null) cc.enabled = true;

            var combat = playerController.GetComponent<PlayerCombat>();
            if (combat != null) combat.SetHealth(data.health);
        }

        collectedRelics = data.collectedRelics;
        UpdateRelicsUI();
        UpdateObjectiveUI();

        InventorySystem.Instance?.ApplyLoadedState(
            data.hasPickaxe, data.healthPotions, data.shadowElixirs, data.hasLantern, data.lanternActive);

        HashSet<string> collectedSet = new HashSet<string>(data.collectedIds);
        foreach (var item in FindObjectsByType<InteractableItem>(FindObjectsInactive.Include))
        {
            if (item.type == InteractableItem.InteractionType.Relic)
                item.gameObject.SetActive(!collectedSet.Contains(item.gameObject.name));
        }

        foreach (var pk in FindObjectsByType<InventoryPickup>(FindObjectsInactive.Include))
        {
            pk.gameObject.SetActive(!collectedSet.Contains(pk.pickupId));
        }

        HashSet<string> grateSet = new HashSet<string>(data.brokenGrateIds);
        foreach (var gr in FindObjectsByType<BreakableGrate>(FindObjectsInactive.Include))
        {
            if (grateSet.Contains(gr.grateId))
                gr.SetBrokenInstant();
        }

        HashSet<string> deadSet = new HashSet<string>(data.deadEnemyIds);
        foreach (var en in FindObjectsByType<ShadowEnemy>(FindObjectsInactive.Include))
        {
            if (deadSet.Contains(en.enemyId))
                en.SetDeadInstant();
        }

        if (isPaused) TogglePause();
        PlaySFX(pickupClip);
        ShowNotification("Збереження завантажено!", 2.5f);
    }

    public void WinGame()
    {
        if (isGameWon) return;
        isGameWon = true;
        PlaySFX(victoryClip);
        HideInteractPrompt();
        if (victoryPanel != null) victoryPanel.SetActive(true);
        SetPlayerControl(false);
        LockCursor(false);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        PlayerPrefs.SetInt(LoadOnStartKey, 0);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        LockCursor(false);
        if (SceneManager.sceneCountInBuildSettings > 1)
            SceneManager.LoadScene(0);
        else
            RestartLevel();
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }

    void UpdateRelicsUI()
    {
        if (relicsText != null)
            relicsText.text = $"Руни Тіні: {collectedRelics} / {requiredRelics}";
    }

    public void UpdateObjectiveUI()
    {
        if (objectiveText == null) return;
        if (collectedRelics >= requiredRelics)
            objectiveText.text = "Ціль: Відчини Браму Прихистку в таверні (2-й поверх)";
        else
            objectiveText.text = "Ціль: Збери 3 Руни Тіні (Підвал -> Таверна -> Башта Вартового)  |  [F5] Зберегти";
    }

    void SetPlayerControl(bool canMove)
    {
        if (playerController != null)
            playerController.enabled = canMove;
    }

    void LockCursor(bool isLocked)
    {
        Cursor.lockState = isLocked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !isLocked;
    }
}
