using UnityEngine;

public class InteractiveDoor : MonoBehaviour
{
    [Header("Налаштування дверей")]
    public string doorId = "";
    public Transform hingePivot;
    public float openAngle = 95f;
    public float openSpeed = 5.5f;
    public AudioClip openSound;
    public bool disableColliderWhenOpen = true;

    public bool IsOpen { get; private set; } = false;

    private Quaternion closedRot;
    private Quaternion openRot;

    void Awake()
    {
        if (string.IsNullOrEmpty(doorId))
            doorId = gameObject.name;

        if (hingePivot == null)
            hingePivot = transform;

        closedRot = hingePivot.localRotation;
        openRot = closedRot * Quaternion.Euler(0f, openAngle, 0f);
    }

    void Update()
    {
        if (hingePivot == null) return;
        Quaternion target = IsOpen ? openRot : closedRot;
        hingePivot.localRotation = Quaternion.Slerp(hingePivot.localRotation, target, Time.deltaTime * openSpeed);
    }

    public string GetPrompt()
    {
        return IsOpen ? "[E] Зачинити двері" : "[E] Відчинити двері (або удар кайлом)";
    }

    public void ToggleDoor()
    {
        SetOpen(!IsOpen, true);
    }

    public void OpenByHit()
    {
        if (!IsOpen)
        {
            SetOpen(true, true);
            GameManager3D.Instance?.ShowNotification("Двері вибито ударом кайла!", 2.2f);
        }
    }

    public void SetOpen(bool open, bool playAudio)
    {
        IsOpen = open;

        if (disableColliderWhenOpen)
        {
            foreach (var col in GetComponentsInChildren<Collider>())
                col.isTrigger = open;
        }

        if (playAudio && GameManager3D.Instance != null)
        {
            AudioClip clip = openSound != null ? openSound : GameManager3D.Instance.doorLockedClip;
            if (clip != null)
                GameManager3D.Instance.PlaySFX(clip);
        }
    }
}
