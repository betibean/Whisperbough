using UnityEngine;
using TMPro;

/// <summary>
/// Stop-motion style text: every letter gets a new tiny random rotation
/// a few times per second, so the text "boils" like hand-animated frames.
/// Put this on the same GameObject as your TextMeshPro (TMP) text.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class StopMotionText : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("How many times per second the letters 'jump' to a new pose. 6-12 feels stop-motion.")]
    [Range(1f, 30f)] public float framesPerSecond = 8f;
    public bool useUnscaledTime = true;

    [Header("Rotation")]
    [Tooltip("Each letter rotates randomly between -maxAngle and +maxAngle (degrees).")]
    [Range(0f, 20f)] public float maxAngle = 3f;

    [Header("Optional wobble")]
    [Tooltip("Tiny random position shift per letter, in text units. 0 = off.")]
    [Range(0f, 3f)] public float maxOffset = 0f;
    [Tooltip("Tiny random scale change per letter (0.05 = +-5%). 0 = off.")]
    [Range(0f, 0.2f)] public float maxScaleJitter = 0f;

    private TMP_Text textComponent;
    private float timer;
    private bool isApplying;
    private bool textChangedPending;

    // One random value per letter
    private float[] letterAngles = new float[0];
    private Vector2[] letterOffsets = new Vector2[0];
    private float[] letterScales = new float[0];

    private void Awake()
    {
        textComponent = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        timer = 0f;
        Step(true);
    }

    private void OnDisable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);

        if (textComponent != null)
        {
            textComponent.ForceMeshUpdate(); // restore clean text
        }
    }

    private void Update()
    {
        timer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float timeBetweenFrames = 1f / framesPerSecond;

        if (timer >= timeBetweenFrames)
        {
            timer %= timeBetweenFrames;
            textChangedPending = false;
            Step(true);
        }
        else if (textChangedPending)
        {
            // The text changed between steps, so keep the current pose instead of snapping straight.
            textChangedPending = false;
            Step(false);
        }
    }

    // If the text changes (typewriter, localization, etc.), re-apply the current pose
    // so letters don't snap back to straight between steps.
    // NOTE: never call ForceMeshUpdate() inside this handler, it fires this event
    // again and recurses until Unity crashes. Just set a flag and handle it later.
    private void OnTextChanged(Object changedObject)
    {
        if (isApplying)
        {
            return;
        }

        if (changedObject == textComponent)
        {
            textChangedPending = true;
        }
    }

    private void Step(bool rollNewPose)
    {
        if (textComponent == null || isApplying)
        {
            return;
        }

        isApplying = true;
        try
        {
            ApplyWobble(rollNewPose);
        }
        finally
        {
            isApplying = false;
        }
    }

    private void ApplyWobble(bool rollNewPose)
    {
        textComponent.ForceMeshUpdate();
        TMP_TextInfo textInfo = textComponent.textInfo;
        int letterCount = textInfo.characterCount;
        if (letterCount == 0)
        {
            return;
        }

        // Make room for more letters if the text got longer.
        if (letterAngles.Length < letterCount)
        {
            letterAngles = new float[letterCount];
            letterOffsets = new Vector2[letterCount];
            letterScales = new float[letterCount];
            rollNewPose = true;
        }

        if (rollNewPose)
        {
            for (int i = 0; i < letterCount; i++)
            {
                letterAngles[i] = Random.Range(-maxAngle, maxAngle);
                letterOffsets[i] = new Vector2(
                    Random.Range(-maxOffset, maxOffset),
                    Random.Range(-maxOffset, maxOffset));
                letterScales[i] = 1f + Random.Range(-maxScaleJitter, maxScaleJitter);
            }
        }

        for (int i = 0; i < letterCount; i++)
        {
            TMP_CharacterInfo letter = textInfo.characterInfo[i];
            if (!letter.isVisible)
            {
                continue;
            }

            Vector3[] vertices = textInfo.meshInfo[letter.materialReferenceIndex].vertices;
            int firstVertex = letter.vertexIndex;

            // Centre of the letter's quad (bottom-left + top-right) / 2
            Vector3 letterCenter = (vertices[firstVertex] + vertices[firstVertex + 2]) * 0.5f;
            Quaternion rotation = Quaternion.Euler(0f, 0f, letterAngles[i]);
            Vector3 shift = letterOffsets[i];

            // Scale and rotate each of the 4 corners around the centre, then move the letter.
            for (int corner = 0; corner < 4; corner++)
            {
                Vector3 point = vertices[firstVertex + corner] - letterCenter;
                point *= letterScales[i];
                point = rotation * point;
                vertices[firstVertex + corner] = point + letterCenter + shift;
            }
        }

        textComponent.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }
}
