using UnityEngine;

public class InventoryPickup : MonoBehaviour
{
    public string pickupId = "";
    public InventorySystem.ItemKind itemKind = InventorySystem.ItemKind.HealthPotion;
    public string itemName = "Зілля лікування";
    public string promptMessage = "[E] Підібрати зілля лікування";
    public AudioClip pickupSound;

    void Awake()
    {
        if (string.IsNullOrEmpty(pickupId))
            pickupId = gameObject.name;
    }

    public void Collect()
    {
        if (InventorySystem.Instance != null)
            InventorySystem.Instance.AddItem(itemKind, itemName);

        if (pickupSound != null && GameManager3D.Instance != null)
            GameManager3D.Instance.PlaySFX(pickupSound);
        else if (GameManager3D.Instance != null)
            GameManager3D.Instance.PlaySFX(GameManager3D.Instance.pickupClip);

        gameObject.SetActive(false);
    }
}
