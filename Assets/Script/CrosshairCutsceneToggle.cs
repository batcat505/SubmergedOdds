using UnityEngine;

public class CrosshairCutsceneToggle : MonoBehaviour
{
    [SerializeField] private GameObject crosshairObject;

    private void Awake()
    {
        if (crosshairObject == null)
        {
            crosshairObject = gameObject;
        }
    }

    private void Update()
    {
        if (crosshairObject == null) return;

        bool shouldShow = !WakeUpCutscene.IsCutscenePlaying;
        if (crosshairObject.activeSelf != shouldShow)
        {
            crosshairObject.SetActive(shouldShow);
        }
    }
}