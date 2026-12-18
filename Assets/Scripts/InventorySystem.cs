using System;
using UnityEngine;
using TMPro;

public class InventorySystem : MonoBehaviour
{
    public static InventorySystem Instance;

    public enum ItemKind
    {
        Pickaxe,
        HealthPotion,
        ShadowElixir,
        Lantern
    }

    [Header("Стан інвентарю")]
    public bool hasPickaxe = false;
    public int healthPotions = 0;
    public int shadowElixirs = 0;
    public bool hasLantern = false;
    public bool lanternActive = false;

    [Header("Ефекти предметів")]
    public int potionHealAmount = 40;
    public float elixirDuration = 15f;

    [Header("Посилання")]
    public TMP_Text inventoryHudText;
    public Light playerLanternLight;
    public PlayerCombat playerCombat;
    public AudioClip potionDrinkClip;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (playerCombat == null)
            playerCombat = FindAnyObjectByType<PlayerCombat>();

        if (playerLanternLight != null)
            playerLanternLight.enabled = lanternActive;

        UpdateInventoryUI();
    }

    void Update()
    {
        if (GameManager3D.Instance != null && GameManager3D.Instance.IsGameplayBlocked()) return;

        // [1] Показати/прибрати кайло в руці
        if (Input.GetKeyDown(KeyCode.Alpha1) && hasPickaxe && playerCombat != null)
        {
            playerCombat.ToggleWeaponEquipped();
            UpdateInventoryUI();
        }

        // [2] або [H] — випити зілля лікування
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.H))
        {
            UseHealthPotion();
        }

        // [3] або [G] — випити еліксир Тіні (подвійна сила + швидкість)
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.G))
        {
            UseShadowElixir();
        }

        // [4] або [F] — увімкнути/вимкнути ліхтар
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.F))
        {
            ToggleLantern();
        }
    }

    public void AddItem(ItemKind kind, string displayName)
    {
        switch (kind)
        {
            case ItemKind.Pickaxe:
                hasPickaxe = true;
                if (playerCombat != null) playerCombat.EquipPickaxeVisual();
                GameManager3D.Instance?.ShowNotification($"Підібрано: {displayName}. [ЛКМ] - удар, [E] - виламати решітку!");
                break;

            case ItemKind.HealthPotion:
                healthPotions++;
                GameManager3D.Instance?.ShowNotification($"Підібрано: {displayName} (в інвентарі: {healthPotions}). Натисни [2] або [H]");
                break;

            case ItemKind.ShadowElixir:
                shadowElixirs++;
                GameManager3D.Instance?.ShowNotification($"Підібрано: {displayName} (в інвентарі: {shadowElixirs}). Натисни [3] або [G]");
                break;

            case ItemKind.Lantern:
                hasLantern = true;
                lanternActive = true;
                if (playerLanternLight != null) playerLanternLight.enabled = true;
                GameManager3D.Instance?.ShowNotification($"Підібрано: {displayName}. Натисни [F] або [4], щоб перемикати світло");
                break;
        }

        UpdateInventoryUI();
    }

    public void UseHealthPotion()
    {
        if (healthPotions <= 0)
        {
            GameManager3D.Instance?.ShowNotification("Немає зілля лікування!", 2f);
            return;
        }

        if (playerCombat != null && playerCombat.IsFullHealth())
        {
            GameManager3D.Instance?.ShowNotification("Здоров'я вже повне!", 2f);
            return;
        }

        healthPotions--;
        playerCombat?.Heal(potionHealAmount);
        PlayPotionSound();
        GameManager3D.Instance?.ShowNotification($"Випито зілля лікування (+{potionHealAmount} HP)!", 2.5f);
        UpdateInventoryUI();
    }

    public void UseShadowElixir()
    {
        if (shadowElixirs <= 0)
        {
            GameManager3D.Instance?.ShowNotification("Немає еліксиру Тіні!", 2f);
            return;
        }

        shadowElixirs--;
        playerCombat?.ActivatePowerBuff(elixirDuration);
        PlayPotionSound();
        GameManager3D.Instance?.ShowNotification($"Еліксир Тіні активовано: 2x шкода та швидкість на {elixirDuration:0} с!", 3f);
        UpdateInventoryUI();
    }

    public void ToggleLantern()
    {
        if (!hasLantern)
        {
            GameManager3D.Instance?.ShowNotification("Спочатку знайди ліхтар у підвалі!", 2f);
            return;
        }

        lanternActive = !lanternActive;
        if (playerLanternLight != null)
            playerLanternLight.enabled = lanternActive;

        UpdateInventoryUI();
    }

    public void ApplyLoadedState(bool pickaxe, int potions, int elixirs, bool lantern, bool lanternOn)
    {
        hasPickaxe = pickaxe;
        healthPotions = potions;
        shadowElixirs = elixirs;
        hasLantern = lantern;
        lanternActive = lantern && lanternOn;

        if (hasPickaxe && playerCombat != null)
            playerCombat.EquipPickaxeVisual();

        if (playerLanternLight != null)
            playerLanternLight.enabled = lanternActive;

        UpdateInventoryUI();
    }

    private void PlayPotionSound()
    {
        if (potionDrinkClip != null && GameManager3D.Instance != null)
            GameManager3D.Instance.PlaySFX(potionDrinkClip);
        else if (GameManager3D.Instance != null)
            GameManager3D.Instance.PlaySFX(GameManager3D.Instance.pickupClip);
    }

    public void UpdateInventoryUI()
    {
        if (inventoryHudText == null) return;

        string pickaxeStr = hasPickaxe ? "<color=#FFD54F>[1] Кайло</color>" : "<color=#777777>[1] ---</color>";
        string healStr = healthPotions > 0 ? $"<color=#FF6E6E>[2] Зілля HP x{healthPotions}</color>" : "<color=#777777>[2] Зілля x0</color>";
        string elixirStr = shadowElixirs > 0 ? $"<color=#C77DFF>[3] Еліксир x{shadowElixirs}</color>" : "<color=#777777>[3] Еліксир x0</color>";
        string lanternStr = hasLantern
            ? (lanternActive ? "<color=#FFE082>[4] Ліхтар: ВКЛ</color>" : "<color=#B0BEC5>[4] Ліхтар: ВИМК</color>")
            : "<color=#777777>[4] ---</color>";

        inventoryHudText.text = $"{pickaxeStr}   |   {healStr}   |   {elixirStr}   |   {lanternStr}";
    }
}
