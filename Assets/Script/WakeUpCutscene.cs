using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class WakeUpCutscene : MonoBehaviour
{
    public static bool IsCutscenePlaying { get; private set; }

    [Header("Target To Rotate (Defaults to This Object)")]
    [SerializeField] private Transform headPivot;

    [Header("Local Euler Angles (Pitch X, Yaw Y, Roll Z)")]
    [SerializeField] private Vector3 wakeStartEuler = new Vector3(32f, 0f, -8f);
    [SerializeField] private Vector3 lookForwardEuler = new Vector3(0f, 0f, 0f);
    [SerializeField] private Vector3 lookRightEuler = new Vector3(4f, 78f, 0f);

    [Header("Timing")]
    [SerializeField] private float wakeUpDuration = 2.01f;
    [SerializeField] private float holdForwardTime = 0.59f;
    [SerializeField] private float panRightDuration = 0.67f;
    [SerializeField] private float holdRightTime = 8.2f;

    [Header("Cinematic Bars (0 to 0.5 of Screen Height)")]
    [SerializeField][Range(0f, 0.45f)] private float barHeightPercent = 0.12f;
    [SerializeField] private Color barColor = Color.black;

    [Header("Cursor & Gameplay Lock")]
    [SerializeField] private bool lockAndHideCursorDuringCutscene = true;
    [SerializeField] private CursorLockMode cursorLockAfterCutscene = CursorLockMode.Locked;
    [SerializeField] private bool cursorVisibleAfterCutscene = false;
    [SerializeField] private MonoBehaviour[] disableDuringCutscene;
    [SerializeField] private UnityEvent onCutsceneStart;
    [SerializeField] private UnityEvent onCutsceneComplete;

    public bool IsPlaying => IsCutscenePlaying;

    private Quaternion currentCutsceneRotation;
    private Texture2D barTexture;

    private void Reset()
    {
        headPivot = transform;
    }

    private void Awake()
    {
        if (headPivot == null)
        {
            headPivot = transform;
        }

        currentCutsceneRotation = Quaternion.Euler(wakeStartEuler);
        headPivot.localRotation = currentCutsceneRotation;

        barTexture = new Texture2D(1, 1);
        barTexture.SetPixel(0, 0, Color.white);
        barTexture.Apply();
    }

    private void OnDestroy()
    {
        if (barTexture != null)
        {
            Destroy(barTexture);
        }
    }

    private void Start()
    {
        if (headPivot == null)
        {
            headPivot = transform;
        }

        currentCutsceneRotation = Quaternion.Euler(wakeStartEuler);
        headPivot.localRotation = currentCutsceneRotation;

        StartCoroutine(PlayWakeUpSequence());
    }

    private void LateUpdate()
    {
        if (!IsCutscenePlaying || headPivot == null) return;

        headPivot.localRotation = currentCutsceneRotation;

        if (lockAndHideCursorDuringCutscene)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private IEnumerator PlayWakeUpSequence()
    {
        IsCutscenePlaying = true;
        SetGameplayComponentsEnabled(false);
        ApplyCutsceneCursorState(true);
        onCutsceneStart?.Invoke();

        currentCutsceneRotation = Quaternion.Euler(wakeStartEuler);
        headPivot.localRotation = currentCutsceneRotation;

        yield return RotateOverTime(wakeStartEuler, lookForwardEuler, wakeUpDuration);

        if (holdForwardTime > 0f)
        {
            yield return new WaitForSeconds(holdForwardTime);
        }

        yield return RotateOverTime(lookForwardEuler, lookRightEuler, panRightDuration);

        if (holdRightTime > 0f)
        {
            yield return new WaitForSeconds(holdRightTime);
        }

        IsCutscenePlaying = false;
        headPivot.localRotation = currentCutsceneRotation;
        SetGameplayComponentsEnabled(true);
        ApplyCutsceneCursorState(false);
        onCutsceneComplete?.Invoke();
    }

    private IEnumerator RotateOverTime(Vector3 fromEuler, Vector3 toEuler, float duration)
    {
        Quaternion startRot = Quaternion.Euler(fromEuler);
        Quaternion endRot = Quaternion.Euler(toEuler);

        if (duration <= 0f)
        {
            currentCutsceneRotation = endRot;
            headPivot.localRotation = currentCutsceneRotation;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = t * t * (3f - 2f * t);
            currentCutsceneRotation = Quaternion.Slerp(startRot, endRot, smoothT);
            headPivot.localRotation = currentCutsceneRotation;
            yield return null;
        }

        currentCutsceneRotation = endRot;
        headPivot.localRotation = currentCutsceneRotation;
    }

    private void ApplyCutsceneCursorState(bool enteringCutscene)
    {
        if (!lockAndHideCursorDuringCutscene) return;

        if (enteringCutscene)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = cursorLockAfterCutscene;
            Cursor.visible = cursorVisibleAfterCutscene;
        }
    }

    private void SetGameplayComponentsEnabled(bool enabledState)
    {
        if (disableDuringCutscene == null) return;

        foreach (MonoBehaviour script in disableDuringCutscene)
        {
            if (script != null)
            {
                script.enabled = enabledState;
            }
        }
    }

    private void OnGUI()
    {
        if (!IsCutscenePlaying || barHeightPercent <= 0f || barTexture == null) return;

        float barHeight = Screen.height * barHeightPercent;
        Color previousColor = GUI.color;
        GUI.color = barColor;

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, barHeight), barTexture);
        GUI.DrawTexture(new Rect(0f, Screen.height - barHeight, Screen.width, barHeight), barTexture);

        GUI.color = previousColor;
    }
}