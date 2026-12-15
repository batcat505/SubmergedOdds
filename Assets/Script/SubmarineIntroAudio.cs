using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class SubmarineSwitchDialogue : MonoBehaviour
{
    [Serializable]
    public struct SubtitleCue
    {
        [Tooltip("Seconds after this clip starts when this subtitle appears.")]
        public float startTime;
        [Tooltip("Seconds after this clip starts when this subtitle disappears.")]
        public float endTime;
        [TextArea(1, 3)]
        public string text;
    }

    [Header("References")]
    [SerializeField] private AudioSource robotAudioSource;
    [SerializeField] private RobotSeatedMotion robotMotion;

    [Header("Subtitles (Optional)")]
    [SerializeField] private GameObject subtitlePanel;
    [SerializeField] private TMP_Text subtitleText;

    [Header("Clips Split Around the Switch")]
    [Tooltip("Plays after the cutscene up to 'Flip the main power switch in front of you.'")]
    [SerializeField] private AudioClip part1BeforeSwitch;
    [SerializeField] private List<SubtitleCue> part1Subtitles = new List<SubtitleCue>();

    [Tooltip("Plays one by one with a pause in between if the player hasn't flipped the switch.")]
    [SerializeField] private AudioClip[] takingTooLongClips;
    [SerializeField] private List<string> takingTooLongSubtitleLines = new List<string>();

    [Tooltip("Plays right after the switch is flipped ('Hey, nothing exploded...').")]
    [SerializeField] private AudioClip part2AfterSwitch;
    [SerializeField] private List<SubtitleCue> part2Subtitles = new List<SubtitleCue>();

    [Header("Timing (Starts When Cutscene Ends)")]
    [Tooltip("Optional extra seconds after cutscene ends before Part 1 starts (0 = immediate).")]
    [SerializeField] private float postCutsceneDelay = 0f;
    [Tooltip("Seconds to wait after Part 1 finishes before the first nag clip.")]
    [SerializeField] private float firstNagAfterSeconds = 10f;
    [Tooltip("Seconds to wait AFTER a nag clip finishes before playing the next nag clip.")]
    [SerializeField] private float nextNagIntervalSeconds = 12f;
    [SerializeField] private bool loopNagClips = false;

    [Header("Events")]
    [SerializeField] private UnityEvent onPromptReadyForSwitch;
    [SerializeField] private UnityEvent onSwitchFlipped;
    [SerializeField] private UnityEvent onAllDialogueFinished;

    private bool switchFlipped = false;

    private void Awake()
    {
        SetSubtitle(string.Empty);
    }

    private void Start()
    {
        StartCoroutine(RunSwitchDialogueRoutine());
    }

    private IEnumerator RunSwitchDialogueRoutine()
    {
        // 1. Wait until the cutscene stops
        while (WakeUpCutscene.IsCutscenePlaying)
        {
            yield return null;
        }

        if (postCutsceneDelay > 0f)
        {
            yield return WaitWhileNotFlipped(postCutsceneDelay);
        }

        // 2. Play Part 1
        if (part1BeforeSwitch != null && robotAudioSource != null)
        {
            yield return PlayClipWithCues(part1BeforeSwitch, part1Subtitles);
        }

        onPromptReadyForSwitch?.Invoke();

        // 3. Countdown starts here: play each nag clip once, waiting full clip length + interval between them
        if (!switchFlipped && takingTooLongClips != null && takingTooLongClips.Length > 0)
        {
            yield return WaitWhileNotFlipped(firstNagAfterSeconds);

            int index = 0;
            while (!switchFlipped)
            {
                AudioClip currentNag = null;
                string currentSub = string.Empty;

                while (index < takingTooLongClips.Length)
                {
                    if (takingTooLongClips[index] != null)
                    {
                        currentNag = takingTooLongClips[index];
                        if (takingTooLongSubtitleLines != null && index < takingTooLongSubtitleLines.Count)
                        {
                            currentSub = takingTooLongSubtitleLines[index];
                        }
                        index++;
                        break;
                    }
                    index++;
                }

                if (currentNag == null)
                {
                    if (loopNagClips)
                    {
                        index = 0;
                        yield return null;
                        continue;
                    }
                    break;
                }

                PlaySingleClip(currentNag, currentSub);
                float clipDuration = GetClipDuration(currentNag);
                yield return WaitWhileNotFlipped(clipDuration);

                if (switchFlipped) break;

                SetSubtitle(string.Empty);

                if (index >= takingTooLongClips.Length && !loopNagClips)
                {
                    break;
                }

                if (index >= takingTooLongClips.Length && loopNagClips)
                {
                    index = 0;
                }

                yield return WaitWhileNotFlipped(nextNagIntervalSeconds);
            }
        }

        // Keep waiting if switch still hasn't been flipped after nag clips finish
        while (!switchFlipped)
        {
            yield return null;
        }

        if (robotAudioSource != null && robotAudioSource.isPlaying)
        {
            robotAudioSource.Stop();
        }
        SetSubtitle(string.Empty);

        onSwitchFlipped?.Invoke();

        // 4. Play Part 2 after switch is flipped
        if (part2AfterSwitch != null && robotAudioSource != null)
        {
            yield return PlayClipWithCues(part2AfterSwitch, part2Subtitles);
        }

        SetSubtitle(string.Empty);
        onAllDialogueFinished?.Invoke();
    }

    private IEnumerator WaitWhileNotFlipped(float seconds)
    {
        float timer = 0f;
        while (!switchFlipped && timer < seconds)
        {
            timer += Time.deltaTime;
            yield return null;
        }
    }

    private float GetClipDuration(AudioClip clip)
    {
        if (clip == null) return 0f;
        float pitchScale = robotAudioSource != null ? Mathf.Max(0.01f, Mathf.Abs(robotAudioSource.pitch)) : 1f;
        return clip.length / pitchScale;
    }

    private IEnumerator PlayClipWithCues(AudioClip clip, List<SubtitleCue> cues)
    {
        if (clip == null || robotAudioSource == null) yield break;

        PlaySingleClip(clip, string.Empty);

        float pitchScale = Mathf.Max(0.01f, Mathf.Abs(robotAudioSource.pitch));
        float duration = clip.length / pitchScale;
        float elapsed = 0f;

        while (!switchFlipped && elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float clipTime = elapsed * pitchScale;

            string activeText = string.Empty;
            if (cues != null)
            {
                for (int i = 0; i < cues.Count; i++)
                {
                    if (clipTime >= cues[i].startTime && clipTime <= cues[i].endTime)
                    {
                        activeText = cues[i].text;
                        break;
                    }
                }
            }

            SetSubtitle(activeText);
            yield return null;
        }

        SetSubtitle(string.Empty);
    }

    private void PlaySingleClip(AudioClip clip, string subtitle)
    {
        if (clip == null || robotAudioSource == null) return;

        robotAudioSource.Stop();
        robotAudioSource.clip = clip;
        robotAudioSource.Play();

        if (!string.IsNullOrEmpty(subtitle))
        {
            SetSubtitle(subtitle);
        }

        if (robotMotion != null)
        {
            robotMotion.TriggerReaction();
        }
    }

    private void SetSubtitle(string text)
    {
        bool hasText = !string.IsNullOrWhiteSpace(text);

        if (subtitleText != null)
        {
            subtitleText.text = text;
        }

        if (subtitlePanel != null && subtitlePanel.activeSelf != hasText)
        {
            subtitlePanel.SetActive(hasText);
        }
    }

    public void NotifySwitchFlipped()
    {
        switchFlipped = true;
    }
}