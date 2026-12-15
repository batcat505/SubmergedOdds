using UnityEngine;
using UnityEngine.UI;

public class SeatedLookAndClick : MonoBehaviour
{
    [Header("Look Settings")]
    public float mouseSensitivity = 2f;
    public float minPitch = -65f;
    public float maxPitch = 75f;
    public bool limitYaw = true;
    public float maxYawAngle = 80f;

    [Header("Raycast & Crosshair")]
    public float maxInteractDistance = 10f;
    public LayerMask interactableMask = ~0;
    public Image crosshairDot;
    public float normalDotScale = 1f;
    public float hoverDotScale = 1.6f;

    private float pitch = 0f;
    private float yaw = 0f;
    private float baseYaw = 0f;
    private bool wasCutscenePlaying = false;
    private Camera cam;
    private HoverOutline currentOutline;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            cam = GetComponentInChildren<Camera>();
        }

        SyncAnglesFromTransform();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (WakeUpCutscene.IsCutscenePlaying)
        {
            wasCutscenePlaying = true;
            return;
        }

        if (wasCutscenePlaying)
        {
            SyncAnglesFromTransform();
            wasCutscenePlaying = false;
        }

        HandleLook();
        HandleRaycastClick();
    }

    void SyncAnglesFromTransform()
    {
        Vector3 currentEuler = transform.localEulerAngles;
        pitch = Mathf.Clamp(NormalizeAngle(currentEuler.x), minPitch, maxPitch);

        float currentYawOffset = Mathf.DeltaAngle(baseYaw, currentEuler.y);
        yaw = limitYaw ? Mathf.Clamp(currentYawOffset, -maxYawAngle, maxYawAngle) : currentYawOffset;
    }

    void HandleLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        yaw += mouseX;
        if (limitYaw)
        {
            yaw = Mathf.Clamp(yaw, -maxYawAngle, maxYawAngle);
        }

        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.localRotation = Quaternion.Euler(pitch, baseYaw + yaw, 0f);
    }

    void HandleRaycastClick()
    {
        if (cam == null) return;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        RaycastHit hit;
        HoverOutline hitOutline = null;
        SeatedInteractable interactable = null;

        if (Physics.Raycast(ray, out hit, maxInteractDistance, interactableMask))
        {
            interactable = hit.collider.GetComponentInParent<SeatedInteractable>();
            if (interactable == null)
            {
                interactable = hit.collider.GetComponentInChildren<SeatedInteractable>();
            }

            if (interactable != null)
            {
                hitOutline = interactable.GetComponent<HoverOutline>();
                if (hitOutline == null)
                {
                    hitOutline = interactable.GetComponentInChildren<HoverOutline>();
                }
                if (hitOutline == null)
                {
                    hitOutline = interactable.GetComponentInParent<HoverOutline>();
                }

                if (Input.GetMouseButtonDown(0))
                {
                    interactable.Interact();
                }
            }
            else
            {
                hitOutline = hit.collider.GetComponentInParent<HoverOutline>();
                if (hitOutline == null)
                {
                    hitOutline = hit.collider.GetComponentInChildren<HoverOutline>();
                }
            }
        }

        if (currentOutline != hitOutline)
        {
            if (currentOutline != null)
            {
                currentOutline.SetHighlighted(false);
            }
            currentOutline = hitOutline;
            if (currentOutline != null)
            {
                currentOutline.SetHighlighted(true);
            }
        }

        if (crosshairDot != null)
        {
            float targetScale = (interactable != null) ? hoverDotScale : normalDotScale;
            crosshairDot.rectTransform.localScale = Vector3.Lerp(
                crosshairDot.rectTransform.localScale,
                Vector3.one * targetScale,
                Time.deltaTime * 15f
            );
        }
    }

    float NormalizeAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }
}