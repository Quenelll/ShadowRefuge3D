using UnityEngine;

public class InteractableItem : MonoBehaviour
{
    public enum InteractionType
    {
        Relic,      // Артефакт / руна для збору
        Note,       // Записка спасителя або книга
        CatNPC,     // Кіт Вакіч з підказками
        ExitGate    // Фінальна брама прихистку
    }

    [Header("Тип та підказка об'єкта")]
    public InteractionType type = InteractionType.Note;
    public string objectTitle = "Стара записка";
    public string promptMessage = "[E] Оглянути";

    [Header("Текст записки або репліка кота")]
    [TextArea(4, 10)]
    public string contentText = "Тут записано таємницю цього прихистку...";

    public void Interact()
    {
        if (GameManager3D.Instance == null) return;

        switch (type)
        {
            case InteractionType.Relic:
                GameManager3D.Instance.CollectRelic(objectTitle);
                gameObject.SetActive(false);
                break;

            case InteractionType.Note:
                GameManager3D.Instance.OpenNotePanel(objectTitle, contentText, false);
                break;

            case InteractionType.CatNPC:
                GameManager3D.Instance.OpenNotePanel(objectTitle, contentText, true);
                break;

            case InteractionType.ExitGate:
                if (GameManager3D.Instance.HasAllRelics())
                {
                    GameManager3D.Instance.WinGame();
                }
                else
                {
                    int current = GameManager3D.Instance.GetCollectedCount();
                    int total = GameManager3D.Instance.requiredRelics;
                    GameManager3D.Instance.PlaySFX(GameManager3D.Instance.doorLockedClip);
                    GameManager3D.Instance.ShowNotification($"Брама запечатана тінню. Зібрано рун: {current} з {total}.");
                }
                break;
        }
    }
}
