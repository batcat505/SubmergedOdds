using UnityEngine;
using UnityEngine.Events;

public class SeatedInteractable : MonoBehaviour
{
    public enum InteractableType
    {
        Button,
        Lever
    }

    [Header("Type & Events")]
    public InteractableType type = InteractableType.Button;
    public UnityEvent onInteract;
    public UnityEvent<bool> onLeverToggled;

    [Header("Button Push Settings")]
    public Vector3 pushLocalAxis = Vector3.forward;
    public float pushDistance = 0.03f;
    public float pushSpeed = 14f;
    public float returnSpeed = 10f;

    [Header("Lever Flip Settings")]
    public Transform leverPivot;
    public Vector3 upEulerAngles = new Vector3(-35f, 0f, 0f);
    public Vector3 downEulerAngles = new Vector3(35f, 0f, 0f);
    public float flipSpeed = 10f;
    public bool startFlippedDown = false;

    private Vector3 restLocalPos;
    private float pushAmount = 0f;
    private bool pushingIn = false;

    private bool isFlippedDown = false;
    public bool IsFlippedDown => isFlippedDown;

    void Awake()
    {
        restLocalPos = transform.localPosition;

        if (leverPivot == null)
        {
            leverPivot = transform;
        }

        isFlippedDown = startFlippedDown;
        Quaternion targetRot = Quaternion.Euler(isFlippedDown ? downEulerAngles : upEulerAngles);
        leverPivot.localRotation = targetRot;
    }

    void Update()
    {
        if (type == InteractableType.Button)
        {
            UpdateButtonAnimation();
        }
        else if (type == InteractableType.Lever)
        {
            UpdateLeverAnimation();
        }
    }

    void UpdateButtonAnimation()
    {
        float targetPush = pushingIn ? 1f : 0f;
        float speed = pushingIn ? pushSpeed : returnSpeed;

        pushAmount = Mathf.MoveTowards(pushAmount, targetPush, speed * Time.deltaTime);

        if (pushingIn && Mathf.Approximately(pushAmount, 1f))
        {
            pushingIn = false;
        }

        Vector3 axis = pushLocalAxis.sqrMagnitude > 0.0001f ? pushLocalAxis.normalized : Vector3.forward;
        transform.localPosition = restLocalPos + axis * (pushDistance * pushAmount);
    }

    void UpdateLeverAnimation()
    {
        if (leverPivot == null) return;

        Vector3 targetEuler = isFlippedDown ? downEulerAngles : upEulerAngles;
        Quaternion targetRot = Quaternion.Euler(targetEuler);
        leverPivot.localRotation = Quaternion.Lerp(
            leverPivot.localRotation,
            targetRot,
            flipSpeed * Time.deltaTime
        );
    }

    public void Interact()
    {
        if (type == InteractableType.Button)
        {
            pushingIn = true;
            onInteract?.Invoke();
        }
        else if (type == InteractableType.Lever)
        {
            isFlippedDown = !isFlippedDown;
            onLeverToggled?.Invoke(isFlippedDown);
            onInteract?.Invoke();
        }
    }
}