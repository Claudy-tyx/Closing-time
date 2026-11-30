
using UnityEngine;

public class InteractableGuideBook : InteractableObject
{
    [Header("Guide Book")]
    [SerializeField] private GuideBookUI guideBookUI;

    protected override void Interact()
    {
        if (guideBookUI == null)
        {
            Debug.LogWarning(
                "GuideBookUI is not assigned!"
            );

            return;
        }

        if (BartenderDialogueUI.IsDialogueActive)
            return;

        if (guideBookUI.IsOpen)
            return;

        guideBookUI.OpenBook();
    }
}
