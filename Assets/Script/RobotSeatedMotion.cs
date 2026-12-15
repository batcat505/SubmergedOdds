using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RobotSeatedMotion : MonoBehaviour
{
    [Header("Idle Motion (Merged Mesh Friendly)")]
    [SerializeField] private float swaySpeed = 1.4f;
    [SerializeField] private float pitchTiltAmount = 1.8f;
    [SerializeField] private float rollTiltAmount = 1.2f;
    [SerializeField] private float yawLookAmount = 4.5f;
    [SerializeField] private float verticalBobAmount = 0.008f;

    [Header("Body Cutscene Left Turn (Keep As-Is)")]
    [SerializeField] private bool turnLeftDuringCutscene = true;
    [Tooltip("Negative Y turns left in Unity; positive Y turns right.")]
    [SerializeField] private float cutsceneLeftTurnYaw = -35f;
    [SerializeField] private float turnLeftSpeed = 2.2f;
    [SerializeField] private float startTurnDelay = 0.25f;

    [Header("Head Aiming Toward Camera")]
    [Tooltip("Assign the player's Camera (or HeadPivot) so the head faces toward it.")]
    [SerializeField] private Transform lookTarget;
    [Tooltip("Optional separate head object if you have one. Leave empty to twist upper vertices of a merged mesh.")]
    [SerializeField] private Transform headTransform;
    [SerializeField] private bool aimHeadAtTargetDuringCutscene = true;
    [SerializeField] private bool keepAimingAfterCutscene = true;
    [SerializeField] private float headAimSpeed = 4.5f;
    [Tooltip("Max left/right yaw offset (degrees) relative to the robot's body.")]
    [SerializeField] private float maxHeadYawAngle = 75f;
    [Tooltip("Extra fallback left yaw when no Look Target is assigned.")]
    [SerializeField] private float extraHeadLeftYaw = -35f;
    [Tooltip("Normalized height (0 = bottom, 1 = top) where neck/head twist starts on a single mesh.")]
    [Range(0.5f, 0.95f)]
    [SerializeField] private float headStartNormalizedHeight = 0.76f;
    [Range(0.01f, 0.25f)]
    [SerializeField] private float neckBlendHeight = 0.08f;

    [Header("Optional Reaction Pulse")]
    [SerializeField] private float reactionStrength = 1f;
    [SerializeField] private float reactionDecay = 3.5f;

    [Header("Post-Switch Teaser Screen")]
    [Tooltip("Drag your TeaserPanel under Canvas here.")]
    [SerializeField] private GameObject teaserPanel;
    [SerializeField] private float teaserFontSize = 72f;
    [Tooltip("Robot's AudioSource. Leave empty to auto-grab from this GameObject.")]
    [SerializeField] private AudioSource robotAudioSource;
    [Tooltip("Optional: assign the exact 'Part 2 After Switch' AudioClip so it only triggers after that clip ends.")]
    [SerializeField] private AudioClip part2AfterSwitchClip;
    [SerializeField] private float delayAfterPart2Ends = 0.25f;
    [SerializeField] private float stopGraceSeconds = 0.2f;
    [SerializeField] private bool unlockCursorOnTeaser = true;

    private Vector3 startLocalPos;
    private Quaternion startLocalRot;
    private Quaternion headStartLocalRot;
    private float reactionTimer;
    private float cutsceneElapsed;
    private float currentBodyLeftYaw;
    private float currentHeadYaw;

    private bool teaserShown;
    private bool sawPart2Playing;
    private float silenceTimer;

    private MeshFilter targetMeshFilter;
    private Mesh runtimeMesh;
    private Vector3[] baseVertices;
    private Vector3[] deformedVertices;
    private float minLocalY;
    private float maxLocalY;
    private float lastAppliedHeadYaw = float.NaN;

    private void Awake()
    {
        startLocalPos = transform.localPosition;
        startLocalRot = transform.localRotation;

        if (teaserPanel != null)
        {
            teaserPanel.SetActive(false);
        }

        if (robotAudioSource == null)
        {
            robotAudioSource = GetComponent<AudioSource>();
        }

        if (lookTarget == null && Camera.main != null)
        {
            lookTarget = Camera.main.transform;
        }

        if (headTransform != null)
        {
            headStartLocalRot = headTransform.localRotation;
        }
        else
        {
            SetupMergedMeshHeadDeform();
        }
    }

    private void SetupMergedMeshHeadDeform()
    {
        targetMeshFilter = GetComponent<MeshFilter>();
        if (targetMeshFilter == null)
        {
            targetMeshFilter = GetComponentInChildren<MeshFilter>();
        }

        if (targetMeshFilter == null || targetMeshFilter.sharedMesh == null) return;

        runtimeMesh = Instantiate(targetMeshFilter.sharedMesh);
        runtimeMesh.name = targetMeshFilter.sharedMesh.name + "_HeadTurnInstance";
        targetMeshFilter.mesh = runtimeMesh;

        baseVertices = runtimeMesh.vertices;
        deformedVertices = new Vector3[baseVertices.Length];

        minLocalY = float.MaxValue;
        maxLocalY = float.MinValue;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            float y = baseVertices[i].y;
            if (y < minLocalY) minLocalY = y;
            if (y > maxLocalY) maxLocalY = y;
        }
    }

    private void Update()
    {
        bool isPlayingCutscene = WakeUpCutscene.IsCutscenePlaying;
        bool shouldTurnBody = turnLeftDuringCutscene && isPlayingCutscene;

        if (shouldTurnBody)
        {
            cutsceneElapsed += Time.deltaTime;
            bool pastDelay = cutsceneElapsed >= startTurnDelay;
            float targetBodyYaw = pastDelay ? cutsceneLeftTurnYaw : 0f;

            currentBodyLeftYaw = Mathf.MoveTowards(
                currentBodyLeftYaw,
                targetBodyYaw,
                turnLeftSpeed * 45f * Time.deltaTime
            );
        }
        else
        {
            cutsceneElapsed = 0f;
            currentBodyLeftYaw = Mathf.MoveTowards(
                currentBodyLeftYaw,
                0f,
                turnLeftSpeed * 30f * Time.deltaTime
            );
        }

        float t = Time.time * swaySpeed;
        float yOffset = Mathf.Sin(t * 2f) * verticalBobAmount;
        float pitch = Mathf.Sin(t * 2f) * pitchTiltAmount;
        float roll = Mathf.Cos(t * 1.3f) * rollTiltAmount;
        float yaw = Mathf.Sin(t * 0.85f) * yawLookAmount + currentBodyLeftYaw;

        float pulse = 0f;
        if (reactionTimer > 0f)
        {
            reactionTimer = Mathf.Max(0f, reactionTimer - Time.deltaTime * reactionDecay);
            pulse = Mathf.Sin(reactionTimer * Mathf.PI * 3f) * reactionTimer * reactionStrength;
        }

        transform.localPosition = startLocalPos + new Vector3(0f, yOffset + pulse * 0.01f, 0f);
        transform.localRotation = startLocalRot * Quaternion.Euler(
            pitch - pulse * 3.5f,
            yaw + pulse * 5f,
            roll + pulse * 2.5f
        );

        float targetHeadYaw = ComputeTargetHeadYaw(isPlayingCutscene);
        currentHeadYaw = Mathf.MoveTowards(
            currentHeadYaw,
            targetHeadYaw,
            headAimSpeed * 45f * Time.deltaTime
        );

        ApplyHeadOnlyTurn(currentHeadYaw);
        UpdatePostSwitchTeaser();
    }

    private void UpdatePostSwitchTeaser()
    {
        if (teaserShown || robotAudioSource == null) return;

        bool clipMatches = part2AfterSwitchClip == null || robotAudioSource.clip == part2AfterSwitchClip;

        if (clipMatches && robotAudioSource.isPlaying)
        {
            sawPart2Playing = true;
            silenceTimer = 0f;
            return;
        }

        if (sawPart2Playing)
        {
            silenceTimer += Time.deltaTime;
            if (silenceTimer >= stopGraceSeconds)
            {
                teaserShown = true;
                StartCoroutine(ShowTeaserRoutine());
            }
        }
    }

    private IEnumerator ShowTeaserRoutine()
    {
        if (delayAfterPart2Ends > 0f)
        {
            yield return new WaitForSeconds(delayAfterPart2Ends);
        }

        if (unlockCursorOnTeaser)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        Camera keepCam = FindCameraToKeepActive();
        DisableEverythingExceptTeaserChain(keepCam);
        ConfigureTeaserPanelVisuals(keepCam);
    }

    private Camera FindCameraToKeepActive()
    {
        if (lookTarget != null)
        {
            Camera targetCam = lookTarget.GetComponentInChildren<Camera>(true);
            if (targetCam != null) return targetCam;
        }

        if (Camera.main != null)
        {
            return Camera.main;
        }

        Camera[] cams = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < cams.Length; i++)
        {
            if (cams[i] != null) return cams[i];
        }

        return null;
    }

    private void DisableEverythingExceptTeaserChain(Camera keepCam)
    {
        HashSet<Transform> protectedTransforms = new HashSet<Transform>();

        if (teaserPanel != null)
        {
            Transform current = teaserPanel.transform;
            while (current != null)
            {
                protectedTransforms.Add(current);
                current = current.parent;
            }

            foreach (Transform child in teaserPanel.GetComponentsInChildren<Transform>(true))
            {
                protectedTransforms.Add(child);
            }
        }

        Transform robotRoot = transform.root;
        if (robotRoot != null)
        {
            foreach (Transform t in robotRoot.GetComponentsInChildren<Transform>(true))
            {
                protectedTransforms.Add(t);
            }
        }

        if (keepCam != null)
        {
            Transform camCurrent = keepCam.transform;
            while (camCurrent != null)
            {
                protectedTransforms.Add(camCurrent);
                camCurrent = camCurrent.parent;
            }
        }

        Scene activeScene = SceneManager.GetActiveScene();
        GameObject[] roots = activeScene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root = roots[i];
            if (root == null) continue;

            if (protectedTransforms.Contains(root.transform))
            {
                DisableNonProtectedChildren(root.transform, protectedTransforms);
            }
            else
            {
                root.SetActive(false);
            }
        }

        if (keepCam != null)
        {
            keepCam.gameObject.SetActive(true);
            keepCam.enabled = true;
        }
    }

    private void DisableNonProtectedChildren(Transform parent, HashSet<Transform> protectedTransforms)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == null) continue;

            if (protectedTransforms.Contains(child))
            {
                DisableNonProtectedChildren(child, protectedTransforms);
            }
            else
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    private void ConfigureTeaserPanelVisuals(Camera keepCam)
    {
        if (teaserPanel == null) return;

        teaserPanel.SetActive(true);

        Canvas parentCanvas = teaserPanel.GetComponentInParent<Canvas>(true);
        if (parentCanvas != null)
        {
            parentCanvas.gameObject.SetActive(true);
            parentCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            parentCanvas.worldCamera = keepCam;
            parentCanvas.sortingOrder = short.MaxValue;
        }

        Transform parent = teaserPanel.transform.parent;
        if (parent != null)
        {
            Transform existingBg = parent.Find("TeaserBlackBackdrop");
            GameObject bgObj = existingBg != null ? existingBg.gameObject : new GameObject("TeaserBlackBackdrop");
            bgObj.transform.SetParent(parent, false);
            bgObj.SetActive(true);

            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            if (bgRt == null) bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bgRt.localScale = Vector3.one;

            Image bgImg = bgObj.GetComponent<Image>();
            if (bgImg == null) bgImg = bgObj.AddComponent<Image>();
            bgImg.color = Color.black;
            bgImg.raycastTarget = true;

            bgObj.transform.SetAsLastSibling();
        }

        RectTransform rt = teaserPanel.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.SetAsLastSibling();
        }

        Image panelImg = teaserPanel.GetComponent<Image>();
        if (panelImg != null)
        {
            panelImg.color = Color.black;
        }

        CanvasGroup cg = teaserPanel.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }

        TMP_Text panelText = teaserPanel.GetComponent<TMP_Text>();
        if (panelText != null)
        {
            panelText.gameObject.SetActive(true);
            panelText.fontSize = teaserFontSize;
            panelText.color = Color.white;
            panelText.alignment = TextAlignmentOptions.Center;
        }

        TMP_Text[] texts = teaserPanel.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            texts[i].gameObject.SetActive(true);
            texts[i].fontSize = teaserFontSize;
            texts[i].color = Color.white;
            texts[i].alignment = TextAlignmentOptions.Center;
            texts[i].transform.SetAsLastSibling();
        }
    }

    private float ComputeTargetHeadYaw(bool isPlayingCutscene)
    {
        bool shouldAim = (isPlayingCutscene && aimHeadAtTargetDuringCutscene) ||
                         (!isPlayingCutscene && keepAimingAfterCutscene);

        if (!shouldAim)
        {
            return 0f;
        }

        Transform activeTarget = lookTarget != null ? lookTarget : (Camera.main != null ? Camera.main.transform : null);
        if (activeTarget != null)
        {
            Vector3 toTarget = activeTarget.position - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude > 0.0001f)
            {
                float signedAngle = Vector3.SignedAngle(transform.forward, toTarget.normalized, Vector3.up);
                return Mathf.Clamp(signedAngle, -maxHeadYawAngle, maxHeadYawAngle);
            }
        }

        return isPlayingCutscene ? extraHeadLeftYaw : 0f;
    }

    private void ApplyHeadOnlyTurn(float yawAngle)
    {
        if (headTransform != null)
        {
            headTransform.localRotation = headStartLocalRot * Quaternion.Euler(0f, yawAngle, 0f);
            return;
        }

        if (runtimeMesh == null || baseVertices == null) return;
        if (Mathf.Approximately(yawAngle, lastAppliedHeadYaw)) return;

        lastAppliedHeadYaw = yawAngle;

        float heightSpan = Mathf.Max(0.0001f, maxLocalY - minLocalY);
        float neckStart = headStartNormalizedHeight - neckBlendHeight * 0.5f;
        float neckEnd = headStartNormalizedHeight + neckBlendHeight * 0.5f;

        Vector3 neckCenter = Vector3.zero;
        int neckSampleCount = 0;
        for (int i = 0; i < baseVertices.Length; i++)
        {
            float normY = (baseVertices[i].y - minLocalY) / heightSpan;
            if (Mathf.Abs(normY - headStartNormalizedHeight) <= neckBlendHeight)
            {
                neckCenter += baseVertices[i];
                neckSampleCount++;
            }
        }

        if (neckSampleCount > 0)
        {
            neckCenter /= neckSampleCount;
        }

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 v = baseVertices[i];
            float normY = (v.y - minLocalY) / heightSpan;

            if (normY <= neckStart)
            {
                deformedVertices[i] = v;
                continue;
            }

            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(neckStart, neckEnd, normY));
            Quaternion headRot = Quaternion.Euler(0f, yawAngle * weight, 0f);

            Vector3 pivot = new Vector3(neckCenter.x, v.y, neckCenter.z);
            deformedVertices[i] = pivot + headRot * (v - pivot);
        }

        runtimeMesh.vertices = deformedVertices;
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateBounds();
    }

    public void TriggerReaction()
    {
        reactionTimer = 1f;
    }

    private void OnDestroy()
    {
        if (runtimeMesh != null)
        {
            Destroy(runtimeMesh);
        }
    }
}