using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Stop-motion "boiling" wobble for a UI button (or any UI element).
/// The button hops to a new tiny random rotation/offset/scale a few times per second.
/// It gets livelier on hover and when pressed.
/// Put it on the same GameObject as your Button (it works alongside Animator transitions).
/// </summary>
[DisallowMultipleComponent]
public class StopMotionButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [System.Serializable]
    public struct Pose
    {
        [Tooltip("Frames per second of the stop-motion hop.")]
        [Range(1f, 30f)] public float fps;
        [Tooltip("Random rotation range in degrees (+/-).")]
        [Range(0f, 15f)] public float angle;
        [Tooltip("Random position shift in UI units (+/-).")]
        [Range(0f, 10f)] public float offset;
        [Tooltip("Random scale change (0.03 = +/-3%).")]
        [Range(0f, 0.15f)] public float scaleJitter;

        public Pose(float fps, float angle, float offset, float scaleJitter)
        {
            this.fps = fps;
            this.angle = angle;
            this.offset = offset;
            this.scaleJitter = scaleJitter;
        }
    }

    [Header("States")]
    public Pose idle = new Pose(6f, 1.0f, 0f, 0f);
    public Pose hover = new Pose(10f, 2.5f, 1f, 0.02f);
    public Pose pressed = new Pose(12f, 4f, 2f, 0.04f);

    [Header("Options")]
    [Tooltip("Button stays perfectly still until you hover it (or press it).")]
    public bool onlyWhileHovered = true;
    [Tooltip("Also animate when selected by keyboard/controller. Leave off if you want hover only: " +
             "a clicked button stays 'selected' and would keep wobbling after the mouse leaves.")]
    public bool includeSelection = false;
    [Tooltip("Optional: the button's TMP label with StopMotionText on it. It will only animate while hovered too.")]
    public StopMotionText label;
    public bool useUnscaledTime = true;

    private RectTransform buttonRect;

    // How the button looked before wobbling, so it can be put back.
    private Vector2 originalPosition;
    private float originalRotationZ;
    private Vector3 originalScale;

    private bool isHovered;
    private bool isPressed;
    private bool isSelected;
    private float timer;

    // The current random wobble
    private float currentAngle;
    private Vector2 currentOffset;
    private float currentScale = 1f;

    private void Awake()
    {
        buttonRect = (RectTransform)transform;
    }

    private void OnEnable()
    {
        originalPosition = buttonRect.anchoredPosition;
        originalRotationZ = buttonRect.localEulerAngles.z;
        originalScale = buttonRect.localScale;
        timer = 0f;
        RollNewWobble();
        UpdateLabel();
    }

    private void OnDisable()
    {
        // Put the button back exactly how it was.
        buttonRect.anchoredPosition = originalPosition;
        buttonRect.localRotation = Quaternion.Euler(0f, 0f, originalRotationZ);
        buttonRect.localScale = originalScale;

        isHovered = false;
        isPressed = false;
        isSelected = false;
    }

    private bool IsActive => isHovered || isPressed || (includeSelection && isSelected);

    private Pose CurrentPose => isPressed ? pressed : IsActive ? hover : idle;

    private void UpdateLabel()
    {
        if (label != null)
        {
            label.enabled = !onlyWhileHovered || IsActive;
        }
    }

    private void Update()
    {
        if (onlyWhileHovered && !IsActive)
        {
            return;
        }

        timer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float timeBetweenFrames = 1f / Mathf.Max(0.01f, CurrentPose.fps);

        if (timer >= timeBetweenFrames)
        {
            timer %= timeBetweenFrames;
            RollNewWobble();
        }
    }

    // LateUpdate runs after the Animator, so the wobble sits on top of your transition animations.
    // (If your Animator animates Rotation Z / Position / Scale, see the notes I gave you.)
    private void LateUpdate()
    {
        buttonRect.localRotation = Quaternion.Euler(0f, 0f, originalRotationZ + currentAngle);
        buttonRect.anchoredPosition = originalPosition + currentOffset;
        buttonRect.localScale = new Vector3(
            originalScale.x * currentScale,
            originalScale.y * currentScale,
            originalScale.z);
    }

    private void RollNewWobble()
    {
        // Stay still when the button is not being hovered.
        if (onlyWhileHovered && !IsActive)
        {
            currentAngle = 0f;
            currentOffset = Vector2.zero;
            currentScale = 1f;
            return;
        }

        Pose pose = CurrentPose;
        currentAngle = Random.Range(-pose.angle, pose.angle);
        currentOffset = new Vector2(Random.Range(-pose.offset, pose.offset), Random.Range(-pose.offset, pose.offset));
        currentScale = 1f + Random.Range(-pose.scaleJitter, pose.scaleJitter);
    }

    // Snap to a new pose immediately when the state changes, so it feels responsive.
    private void OnStateChanged()
    {
        timer = 0f;
        RollNewWobble();
        UpdateLabel();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        OnStateChanged();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        OnStateChanged();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        OnStateChanged();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        OnStateChanged();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        OnStateChanged();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        OnStateChanged();
    }
}
