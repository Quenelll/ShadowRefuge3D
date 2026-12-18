using UnityEngine;

public class BreakableGrate : MonoBehaviour
{
    [Header("Налаштування решітки")]
    public string grateId = "";
    public string toolName = "шахтарське кайло";
    public AudioClip breakSound;
    public BreakableGrate[] linkedGrates;

    [Header("Фізика падіння (ЛР №12)")]
    public Vector3 pushImpulse = new Vector3(0f, 1.5f, 4.5f);
    public Vector3 torqueImpulse = new Vector3(3.5f, 0.5f, 0f);
    public float fallSpeed = 5f;

    public bool IsBroken { get; private set; } = false;

    void Awake()
    {
        if (string.IsNullOrEmpty(grateId))
            grateId = gameObject.name;
    }

    public string GetPrompt()
    {
        if (IsBroken) return "";

        bool hasTool = InventorySystem.Instance != null && InventorySystem.Instance.hasPickaxe;
        return hasTool
            ? $"[E] Виламати іржаву решітку ({toolName})"
            : $"Решітка заклинила. Знайди {toolName} у підвалі!";
    }

    public bool TryBreak()
    {
        if (IsBroken) return false;

        bool hasTool = InventorySystem.Instance != null && InventorySystem.Instance.hasPickaxe;
        if (!hasTool)
        {
            if (GameManager3D.Instance != null)
            {
                GameManager3D.Instance.PlaySFX(GameManager3D.Instance.doorLockedClip);
                GameManager3D.Instance.ShowNotification($"Потрібно знайти {toolName} у підвалі, щоб виламати прути!");
            }
            return false;
        }

        BreakSingle(true);

        if (linkedGrates != null)
        {
            foreach (var other in linkedGrates)
            {
                if (other != null && other != this && !other.IsBroken)
                    other.BreakSingle(false);
            }
        }

        GameManager3D.Instance?.ShowNotification("Решітку виламано! Шлях нагору в таверну відкрито!", 4f);
        return true;
    }

    public void BreakSingle(bool playAudio)
    {
        if (IsBroken) return;
        IsBroken = true;

        var hl = GetComponent<InteractableHighlighter>();
        if (hl != null) hl.enabled = false;

        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = 15f;
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.AddForce(pushImpulse, ForceMode.Impulse);
        rb.AddTorque(torqueImpulse, ForceMode.Impulse);

        Invoke(nameof(HideBrokenGrate), 2.2f);

        if (playAudio)
        {
            AudioClip clip = breakSound != null ? breakSound : (GameManager3D.Instance != null ? GameManager3D.Instance.doorLockedClip : null);
            if (clip != null && GameManager3D.Instance != null)
                GameManager3D.Instance.PlaySFX(clip);
        }
    }

    public void SetBrokenInstant()
    {
        IsBroken = true;
        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;
        gameObject.SetActive(false);
    }

    private void HideBrokenGrate()
    {
        gameObject.SetActive(false);
    }
}
