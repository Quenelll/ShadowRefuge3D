using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerCombat : MonoBehaviour
{
    [Header("Зброя та руки від першої особи")]
    public GameObject firstPersonRig;
    public GameObject handWeaponVisual;
    public Vector3 rigRestPos = new Vector3(0f, -0.05f, 0f);
    public Vector3 weaponRestPos = new Vector3(0.42f, -0.34f, 0.72f);
    public Vector3 weaponRestRot = new Vector3(12f, -18f, 4f);

    [Header("Параметри бою")]
    public int maxHealth = 100;
    public int attackDamage = 25;
    public float attackRange = 3.0f;
    public float attackCooldown = 0.45f;

    [Header("Інтерфейс та звуки")]
    public TMP_Text healthText;
    public Image damageOverlay;
    public AudioClip swingSound;
    public AudioClip hitSound;

    public int CurrentHealth => currentHealth;

    private int currentHealth;
    private bool weaponEquipped = false;
    private float nextAttackTime = 0f;
    private float swingAnimTimer = 0f;
    private float damageFlashAlpha = 0f;
    private float powerBuffTimer = 0f;
    private FirstPersonController fpc;
    private float baseWalkSpeed = 4.5f;
    private float baseSprintSpeed = 7.5f;

    void Start()
    {
        currentHealth = maxHealth;
        fpc = GetComponent<FirstPersonController>();
        if (fpc != null)
        {
            baseWalkSpeed = fpc.walkSpeed;
            baseSprintSpeed = fpc.sprintSpeed;
        }

        if (handWeaponVisual != null)
            handWeaponVisual.SetActive(false);

        if (damageOverlay != null)
            damageOverlay.color = new Color(0.85f, 0.05f, 0.05f, 0f);

        UpdateHealthUI();
    }

    void Update()
    {
        if (damageOverlay != null && damageFlashAlpha > 0f)
        {
            damageFlashAlpha = Mathf.MoveTowards(damageFlashAlpha, 0f, Time.deltaTime * 1.8f);
            damageOverlay.color = new Color(0.85f, 0.05f, 0.05f, damageFlashAlpha);
        }

        if (powerBuffTimer > 0f)
        {
            powerBuffTimer -= Time.deltaTime;
            if (powerBuffTimer <= 0f)
            {
                if (fpc != null)
                {
                    fpc.walkSpeed = baseWalkSpeed;
                    fpc.sprintSpeed = baseSprintSpeed;
                }
                GameManager3D.Instance?.ShowNotification("Дія Еліксиру Тіні закінчилася.", 2f);
                UpdateHealthUI();
            }
        }

        if (GameManager3D.Instance != null && GameManager3D.Instance.IsGameplayBlocked()) return;

        float moveMag = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical")).magnitude;
        float bobFreq = moveMag > 0.1f ? 9f : 1.8f;
        float bobAmp = moveMag > 0.1f ? 0.018f : 0.005f;
        Vector3 bobOffset = new Vector3(
            Mathf.Cos(Time.time * bobFreq * 0.5f) * bobAmp,
            Mathf.Sin(Time.time * bobFreq) * bobAmp,
            0f
        );

        if (firstPersonRig != null)
        {
            firstPersonRig.transform.localPosition = Vector3.Lerp(
                firstPersonRig.transform.localPosition,
                rigRestPos + bobOffset,
                Time.deltaTime * 12f
            );
        }

        if (weaponEquipped && handWeaponVisual != null)
        {
            Quaternion targetRot = Quaternion.Euler(weaponRestRot);
            Vector3 targetPos = weaponRestPos + bobOffset;

            if (swingAnimTimer > 0f)
            {
                swingAnimTimer -= Time.deltaTime;
                targetRot = Quaternion.Euler(weaponRestRot + new Vector3(68f, -26f, -15f));
                targetPos = weaponRestPos + new Vector3(-0.08f, -0.06f, 0.12f);
            }

            handWeaponVisual.transform.localRotation = Quaternion.Slerp(
                handWeaponVisual.transform.localRotation, targetRot, Time.deltaTime * 20f);
            handWeaponVisual.transform.localPosition = Vector3.Lerp(
                handWeaponVisual.transform.localPosition, targetPos, Time.deltaTime * 20f);
        }

        if (weaponEquipped && Input.GetMouseButtonDown(0) && Time.time >= nextAttackTime)
        {
            Attack();
        }
    }

    public void EquipPickaxeVisual()
    {
        weaponEquipped = true;
        if (handWeaponVisual != null)
        {
            handWeaponVisual.SetActive(true);
            handWeaponVisual.transform.localPosition = weaponRestPos;
            handWeaponVisual.transform.localRotation = Quaternion.Euler(weaponRestRot);
        }
    }

    public void ToggleWeaponEquipped()
    {
        weaponEquipped = !weaponEquipped;
        if (handWeaponVisual != null)
            handWeaponVisual.SetActive(weaponEquipped);
    }

    public bool IsFullHealth() => currentHealth >= maxHealth;

    public void Heal(int amount)
    {
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        UpdateHealthUI();
    }

    public void SetHealth(int hp)
    {
        currentHealth = Mathf.Clamp(hp, 1, maxHealth);
        UpdateHealthUI();
    }

    public void ActivatePowerBuff(float duration)
    {
        powerBuffTimer = duration;
        if (fpc != null)
        {
            fpc.walkSpeed = baseWalkSpeed * 1.3f;
            fpc.sprintSpeed = baseSprintSpeed * 1.3f;
        }
        UpdateHealthUI();
    }

    private void Attack()
    {
        nextAttackTime = Time.time + attackCooldown;
        swingAnimTimer = 0.22f;

        if (swingSound != null && GameManager3D.Instance != null)
            GameManager3D.Instance.PlaySFX(swingSound);

        if (Camera.main == null) return;
        Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        int finalDamage = powerBuffTimer > 0f ? attackDamage * 2 : attackDamage;

        RaycastHit[] hits = Physics.SphereCastAll(ray, 0.45f, attackRange);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;

            ShadowEnemy enemy = hit.collider.GetComponentInParent<ShadowEnemy>();
            if (enemy != null && !enemy.IsDead)
            {
                Vector3 knockDir = (enemy.transform.position - transform.position).normalized;
                enemy.TakeDamage(finalDamage, knockDir);

                if (hitSound != null && GameManager3D.Instance != null)
                    GameManager3D.Instance.PlaySFX(hitSound);
                else if (GameManager3D.Instance != null)
                    GameManager3D.Instance.PlaySFX(GameManager3D.Instance.doorLockedClip);
                return;
            }

            BreakableGrate grate = hit.collider.GetComponentInParent<BreakableGrate>();
            if (grate != null && !grate.IsBroken)
            {
                grate.TryBreak();
                return;
            }

            InteractiveDoor door = hit.collider.GetComponentInParent<InteractiveDoor>();
            if (door != null && !door.IsOpen)
            {
                door.OpenByHit();
                return;
            }
        }
    }

    public void TakePlayerDamage(int amount)
    {
        if (GameManager3D.Instance != null && GameManager3D.Instance.IsGameWon) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        damageFlashAlpha = 0.48f;
        UpdateHealthUI();

        if (hitSound != null && GameManager3D.Instance != null)
            GameManager3D.Instance.PlaySFX(hitSound);
        else if (GameManager3D.Instance != null)
            GameManager3D.Instance.PlaySFX(GameManager3D.Instance.doorLockedClip);

        if (currentHealth <= 0)
        {
            GameManager3D.Instance?.ShowNotification("Тебе здолали Тіні! Перезапуск...", 1.5f);
            Invoke(nameof(ReloadAfterDeath), 1.1f);
        }
    }

    private void ReloadAfterDeath()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void UpdateHealthUI()
    {
        if (healthText != null)
        {
            string buff = powerBuffTimer > 0f ? "  <color=#C77DFF>[2x СИЛА]</color>" : "";
            string col = currentHealth <= 30 ? "#FF5252" : "#80FF9B";
            healthText.text = $"<color={col}>Здоров'я: {currentHealth} / {maxHealth}</color>{buff}";
        }
    }
}
