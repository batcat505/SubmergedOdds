using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class SubmarineGameplayController : MonoBehaviour
{
    [Header("Dialogue & Audio (Optional)")]
    [SerializeField] private SubmarineSwitchDialogue switchDialogue;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip switchClickClip;
    [SerializeField] private AudioClip scrapeWarningClip;
    [SerializeField] private AudioClip hullImpactClip;
    [SerializeField] private AudioClip quotaCompleteClip;

    [Header("Cockpit Objects & UI")]
    [SerializeField] private Transform playerCamera;
    [SerializeField] private Transform portholeTarget;
    [SerializeField] private Light[] floodlights;
    [SerializeField] private TMP_Text hudStatusText;
    [SerializeField] private bool allowKeyboardTestKeys = true;

    [Header("Gameplay Tuning")]
    [SerializeField] private float quotaGoal = 100f;
    [SerializeField] private float quotaGainPerSecond = 3.5f;
    [SerializeField] private float ballastDriftPerSecond = 7.5f;
    [SerializeField] private float maxSafeBallast = 35f;
    [SerializeField] private float hullDamagePerSecond = 12f;
    [SerializeField] private float scrapeIntervalSeconds = 18f;
    [SerializeField] private float scrapeWindowSeconds = 5f;
    [Range(0.2f, 0.99f)]
    [SerializeField] private float portholeLookDotThreshold = 0.78f;

    [Header("Events")]
    [SerializeField] private UnityEvent onMainPowerTurnedOn;
    [SerializeField] private UnityEvent onHullScrapeWarning;
    [SerializeField] private UnityEvent onQuotaCompleted;
    [SerializeField] private UnityEvent onSubDestroyed;

    public bool MainPowerOn { get; private set; }
    public bool FloodlightsOn { get; private set; } = true;
    public float HullIntegrity { get; private set; } = 100f;
    public float Ballast { get; private set; } = 0f;
    public float QuotaProgress { get; private set; } = 0f;

    private float scrapeTimer;
    private float scrapeWindowRemaining;
    private bool scrapeActive;
    private bool shiftEnded;

    private void Start()
    {
        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main.transform;
        }

        scrapeTimer = scrapeIntervalSeconds;
        ApplyFloodlightsState();
        UpdateHud();
    }

    private void Update()
    {
        if (shiftEnded) return;

        if (allowKeyboardTestKeys)
        {
            if (Input.GetKeyDown(KeyCode.E) && !MainPowerOn)
            {
                FlipMainPowerSwitch();
            }
            if (Input.GetKeyDown(KeyCode.F))
            {
                ToggleFloodlights();
            }
            if (Input.GetKey(KeyCode.Q))
            {
                AdjustBallast(-25f * Time.deltaTime);
            }
            if (Input.GetKey(KeyCode.R))
            {
                AdjustBallast(25f * Time.deltaTime);
            }
        }

        if (!MainPowerOn)
        {
            UpdateHud();
            return;
        }

        QuotaProgress = Mathf.Min(quotaGoal, QuotaProgress + quotaGainPerSecond * Time.deltaTime);

        float driftSign = Mathf.Approximately(Ballast, 0f) ? 1f : Mathf.Sign(Ballast);
        Ballast = Mathf.Clamp(Ballast + driftSign * ballastDriftPerSecond * Time.deltaTime, -100f, 100f);

        float dangerRate = 0f;

        if (Mathf.Abs(Ballast) > maxSafeBallast)
        {
            dangerRate += hullDamagePerSecond * 0.65f;
        }

        if (!scrapeActive)
        {
            scrapeTimer -= Time.deltaTime;
            if (scrapeTimer <= 0f)
            {
                TriggerHullScrape();
            }
        }
        else
        {
            scrapeWindowRemaining -= Time.deltaTime;

            if (FloodlightsOn)
            {
                dangerRate += hullDamagePerSecond;
            }

            if (IsLookingAtPorthole())
            {
                dangerRate += hullDamagePerSecond * 1.15f;
            }

            if (scrapeWindowRemaining <= 0f)
            {
                scrapeActive = false;
                scrapeTimer = scrapeIntervalSeconds;
            }
        }

        if (dangerRate > 0f)
        {
            HullIntegrity = Mathf.Max(0f, HullIntegrity - dangerRate * Time.deltaTime);
            if (HullIntegrity <= 0f)
            {
                shiftEnded = true;
                PlaySfx(hullImpactClip);
                onSubDestroyed?.Invoke();
            }
        }
        else if (QuotaProgress >= quotaGoal)
        {
            shiftEnded = true;
            PlaySfx(quotaCompleteClip);
            onQuotaCompleted?.Invoke();
        }

        UpdateHud();
    }

    public void FlipMainPowerSwitch()
    {
        if (shiftEnded || MainPowerOn) return;

        MainPowerOn = true;
        PlaySfx(switchClickClip);

        if (switchDialogue != null)
        {
            switchDialogue.NotifySwitchFlipped();
        }

        onMainPowerTurnedOn?.Invoke();
        UpdateHud();
    }

    public void ToggleFloodlights()
    {
        if (shiftEnded) return;

        FloodlightsOn = !FloodlightsOn;
        PlaySfx(switchClickClip);
        ApplyFloodlightsState();
        UpdateHud();
    }

    public void AdjustBallast(float delta)
    {
        if (shiftEnded) return;

        Ballast = Mathf.Clamp(Ballast + delta, -100f, 100f);
        UpdateHud();
    }

    public void TriggerHullScrape()
    {
        scrapeActive = true;
        scrapeWindowRemaining = scrapeWindowSeconds;
        PlaySfx(scrapeWarningClip);
        onHullScrapeWarning?.Invoke();
    }

    private bool IsLookingAtPorthole()
    {
        if (playerCamera == null || portholeTarget == null) return false;

        Vector3 toPorthole = (portholeTarget.position - playerCamera.position).normalized;
        float dot = Vector3.Dot(playerCamera.forward.normalized, toPorthole);
        return dot >= portholeLookDotThreshold;
    }

    private void ApplyFloodlightsState()
    {
        if (floodlights == null) return;
        for (int i = 0; i < floodlights.Length; i++)
        {
            if (floodlights[i] != null)
            {
                floodlights[i].enabled = FloodlightsOn && MainPowerOn;
            }
        }
    }

    private void PlaySfx(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    private void UpdateHud()
    {
        if (hudStatusText == null) return;

        string alert = shiftEnded
            ? (HullIntegrity <= 0f ? "HULL BREACHED" : "QUOTA MET")
            : (!MainPowerOn ? "FLIP POWER SWITCH [E]"
            : (scrapeActive ? "SCRAPE ON HULL! LIGHTS OFF [F] / LOOK AWAY" : "SYSTEMS NOMINAL"));

        hudStatusText.text =
            $"POWER: {(MainPowerOn ? "ON" : "OFF")}   |   LIGHTS: {(FloodlightsOn ? "ON" : "OFF")}\n" +
            $"HULL: {HullIntegrity:0}%   |   BALLAST: {Ballast:0}   |   QUOTA: {QuotaProgress:0}/{quotaGoal:0}\n" +
            $"STATUS: {alert}  (Ballast: Q/R)";
    }
}