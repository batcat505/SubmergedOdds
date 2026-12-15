using System.Collections;
using UnityEngine;

public class TeaserEndScreen : MonoBehaviour
{
    [Header("Teaser UI")]
    [Tooltip("Drag your TeaserPanel under Canvas here.")]
    [SerializeField] private GameObject teaserPanel;
    [SerializeField] private float delayAfterStop = 0.25f;
    [SerializeField] private bool unlockCursor = true;

    [Header("Audio Detection")]
    [Tooltip("Leave empty to watch ALL AudioSources in the scene automatically.")]
    [SerializeField] private AudioSource specificAudioSource;
    [Tooltip("How long audio must stay stopped before counting as finished.")]
    [SerializeField] private float stopGraceSeconds = 0.2f;

    [Header("Testing Shortcut")]
    [SerializeField] private bool allowTestKey = true;
    [SerializeField] private KeyCode testShowKey = KeyCode.T;

    private AudioSource[] allSources;
    private bool hasHeardAudio;
    private bool hasShown;
    private float silenceTimer;
    private float scanRefreshTimer;

    private void Awake()
    {
        if (teaserPanel != null)
        {
            teaserPanel.SetActive(false);
        }

        RefreshSources();
    }

    private void RefreshSources()
    {
        if (specificAudioSource != null)
        {
            allSources = new AudioSource[] { specificAudioSource };
        }
        else
        {
            allSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        }
    }

    private bool IsAnyVoicePlaying()
    {
        if (allSources == null || allSources.Length == 0)
        {
            RefreshSources();
        }

        for (int i = 0; i < allSources.Length; i++)
        {
            AudioSource src = allSources[i];
            if (src != null && src.enabled && src.gameObject.activeInHierarchy && src.isPlaying)
            {
                return true;
            }
        }

        return false;
    }

    private void Update()
    {
        if (hasShown) return;

        if (allowTestKey && Input.GetKeyDown(testShowKey))
        {
            ShowNow();
            return;
        }

        scanRefreshTimer += Time.deltaTime;
        if (scanRefreshTimer >= 1f)
        {
            scanRefreshTimer = 0f;
            RefreshSources();
        }

        if (IsAnyVoicePlaying())
        {
            hasHeardAudio = true;
            silenceTimer = 0f;
            return;
        }

        if (hasHeardAudio)
        {
            silenceTimer += Time.deltaTime;
            if (silenceTimer >= stopGraceSeconds)
            {
                hasShown = true;
                StartCoroutine(RevealTeaserRoutine());
            }
        }
    }

    public void ShowNow()
    {
        if (hasShown) return;
        hasShown = true;
        StopAllCoroutines();
        StartCoroutine(RevealTeaserRoutine());
    }

    private IEnumerator RevealTeaserRoutine()
    {
        if (delayAfterStop > 0f)
        {
            yield return new WaitForSeconds(delayAfterStop);
        }

        if (unlockCursor)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (teaserPanel != null)
        {
            // Ensure parent hierarchy is active and panel turns on
            teaserPanel.SetActive(true);

            CanvasGroup cg = teaserPanel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 1f;
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }
        }
    }
}