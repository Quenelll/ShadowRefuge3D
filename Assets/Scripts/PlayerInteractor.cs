using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Налаштування взаємодії")]
    public float interactDistance = 4.0f;
    public float sphereCastRadius = 0.16f;
    public Camera playerCamera;

    private InteractableHighlighter currentHighlighter;

    void Start()
    {
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();
    }

    void Update()
    {
        if (playerCamera == null || GameManager3D.Instance == null) return;

        if (GameManager3D.Instance.IsGameplayBlocked())
        {
            ClearFocus();
            GameManager3D.Instance.HideInteractPrompt();
            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Component foundTarget = FindInteractableAlongRay(ray, false);
        if (foundTarget == null)
            foundTarget = FindInteractableAlongRay(ray, true);

        if (foundTarget != null)
        {
            SetFocus(foundTarget.GetComponentInParent<InteractableHighlighter>());

            if (foundTarget is InteractableItem item)
            {
                GameManager3D.Instance.ShowInteractPrompt(item.promptMessage);
                if (Input.GetKeyDown(KeyCode.E))
                    item.Interact();
                return;
            }

            if (foundTarget is InventoryPickup pickup)
            {
                GameManager3D.Instance.ShowInteractPrompt(pickup.promptMessage);
                if (Input.GetKeyDown(KeyCode.E))
                    pickup.Collect();
                return;
            }

            if (foundTarget is BreakableGrate grate && !grate.IsBroken)
            {
                GameManager3D.Instance.ShowInteractPrompt(grate.GetPrompt());
                if (Input.GetKeyDown(KeyCode.E))
                    grate.TryBreak();
                return;
            }

            if (foundTarget is InteractiveDoor door)
            {
                GameManager3D.Instance.ShowInteractPrompt(door.GetPrompt());
                if (Input.GetKeyDown(KeyCode.E))
                    door.ToggleDoor();
                return;
            }
        }

        ClearFocus();
        GameManager3D.Instance.HideInteractPrompt();
    }

    private Component FindInteractableAlongRay(Ray ray, bool useSphere)
    {
        RaycastHit[] hits = useSphere
            ? Physics.SphereCastAll(ray, sphereCastRadius, interactDistance, ~0, QueryTriggerInteraction.Collide)
            : Physics.RaycastAll(ray, interactDistance, ~0, QueryTriggerInteraction.Collide);

        if (hits == null || hits.Length == 0) return null;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        float nearestSolidWallDist = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null) continue;
            if (hit.collider.transform.IsChildOf(transform) || hit.collider.gameObject == gameObject)
                continue;

            InteractableItem item = hit.collider.GetComponentInParent<InteractableItem>();
            if (item != null && item.gameObject.activeInHierarchy)
            {
                if (hit.distance <= nearestSolidWallDist + 0.35f)
                    return item;
            }

            InventoryPickup pickup = hit.collider.GetComponentInParent<InventoryPickup>();
            if (pickup != null && pickup.gameObject.activeInHierarchy)
            {
                if (hit.distance <= nearestSolidWallDist + 0.35f)
                    return pickup;
            }

            BreakableGrate grate = hit.collider.GetComponentInParent<BreakableGrate>();
            if (grate != null && !grate.IsBroken && grate.gameObject.activeInHierarchy)
            {
                if (hit.distance <= nearestSolidWallDist + 0.35f)
                    return grate;
            }

            InteractiveDoor door = hit.collider.GetComponentInParent<InteractiveDoor>();
            if (door != null && door.gameObject.activeInHierarchy)
            {
                if (hit.distance <= nearestSolidWallDist + 0.35f)
                    return door;
            }

            if (!hit.collider.isTrigger && hit.distance < nearestSolidWallDist)
            {
                nearestSolidWallDist = hit.distance;
            }
        }

        return null;
    }

    private void SetFocus(InteractableHighlighter next)
    {
        if (currentHighlighter == next) return;
        if (currentHighlighter != null) currentHighlighter.SetFocused(false);
        currentHighlighter = next;
        if (currentHighlighter != null) currentHighlighter.SetFocused(true);
    }

    private void ClearFocus()
    {
        if (currentHighlighter != null)
        {
            currentHighlighter.SetFocused(false);
            currentHighlighter = null;
        }
    }
}
