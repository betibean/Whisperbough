using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public enum PlantStage { Seedling, Sapling, Mature, Ancient }

[RequireComponent(typeof(SpriteRenderer))]
public class Plant : MonoBehaviour, IPointerClickHandler
{
    [Header("Growth")]
    [Tooltip("How many times this plant must be watered before it grows into the next stage.")]
    [SerializeField, Min(1)] private int timesToWater = 1;
    [Tooltip("The next stage: drag the Plant_sapling object (or a prefab) here. Empty = this is the final stage.")]
    [SerializeField] private GameObject nextStage;
    [SerializeField] private float transitionTime = 0.9f;
    [Tooltip("Off = can be watered repeatedly (handy until you have a day system).")]
    [SerializeField] private bool limitToOncePerDay = false;

    [Header("Optional: sprite-swap fallback when no Next Stage is set")]
    [SerializeField] private Sprite[] stageSprites;
    [SerializeField] private PlantStage startStage = PlantStage.Seedling;

    [Header("Interaction")]
    [SerializeField] private float maxInteractDistance = 3f;

    public PlantStage Stage { get; private set; }
    public bool WateredToday { get; private set; }
    public int WaterCount { get; private set; }

    private SpriteRenderer spriteRenderer;
    private Collider2D plantCollider;
    private bool isBusy;
    private bool hasGrown;

    private bool CanGrow => nextStage != null ||
        (stageSprites != null && (int)Stage + 1 < stageSprites.Length);

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        plantCollider = GetComponent<Collider2D>();
        Stage = startStage;

        if (stageSprites != null && stageSprites.Length > 0)
        {
            ApplySprite();
        }

        // Later stages placed in the scene start hidden until it's their turn.
        GameObject laterStage = nextStage;
        for (int safetyCount = 0; laterStage != null && laterStage.scene.IsValid() && safetyCount < 10; safetyCount++)
        {
            laterStage.SetActive(false);
            Plant laterPlant = laterStage.GetComponent<Plant>();
            laterStage = laterPlant != null ? laterPlant.nextStage : null;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isBusy)
        {
            return;
        }

        PlayerTools playerTools = PlayerTools.Instance;
        if (playerTools == null)
        {
            Debug.LogWarning("Plant: no PlayerTools in the scene.");
            return;
        }
        if (!playerTools.HasWateringCan)
        {
            Debug.Log("You need a watering can.");
            return;
        }
        if (limitToOncePerDay && WateredToday)
        {
            Debug.Log("Already watered today.");
            return;
        }
        if (!CanGrow)
        {
            Debug.Log("Fully grown (no Next Stage assigned).");
            return;
        }
        if (Vector2.Distance(playerTools.transform.position, transform.position) > maxInteractDistance)
        {
            Debug.Log("Too far away.");
            return;
        }

        ConfirmDialog.Instance.Show("Water this plant?", () => StartCoroutine(WaterRoutine()));
    }

    private IEnumerator WaterRoutine()
    {
        isBusy = true;
        PlayerTools playerTools = PlayerTools.Instance;
        bool fromLeft = playerTools.transform.position.x < transform.position.x;

        yield return playerTools.ShowCan(transform.position, fromLeft); // can appears
        yield return playerTools.Pour();                                // tilt animation

        WateredToday = true;
        WaterCount++;
        if (WaterCount >= timesToWater)
        {
            yield return GrowRoutine(); // change to the next stage
        }

        yield return playerTools.HideCan(); // can goes back to the player

        if (hasGrown)
        {
            gameObject.SetActive(false); // the old stage has fully faded out
        }
        isBusy = false;
    }

    private IEnumerator GrowRoutine()
    {
        hasGrown = true;
        if (plantCollider != null)
        {
            plantCollider.enabled = false;
        }

        if (nextStage == null)
        {
            // Sprite-swap fallback
            Stage = Stage + 1;
            ApplySprite();
            hasGrown = false;
            if (plantCollider != null)
            {
                plantCollider.enabled = true;
            }
            WaterCount = 0;
            yield break;
        }

        GameObject newStage = nextStage.scene.IsValid()
            ? nextStage
            : Instantiate(nextStage, transform.position, transform.rotation, transform.parent);

        Vector3 newStageScale = newStage.transform.localScale;
        Vector3 oldStageScale = transform.localScale;
        SpriteRenderer newStageRenderer = newStage.GetComponent<SpriteRenderer>();

        newStage.transform.localScale = newStageScale * 0.6f;
        if (newStageRenderer != null)
        {
            SetAlpha(newStageRenderer, 0f);
        }
        newStage.SetActive(true);

        // Fade the old stage out while the new one fades in and pops up.
        for (float timePassed = 0f; timePassed < transitionTime; timePassed += Time.deltaTime)
        {
            float progress = Mathf.Clamp01(timePassed / transitionTime);
            SetAlpha(spriteRenderer, 1f - progress);
            transform.localScale = oldStageScale * (1f + 0.1f * progress);

            if (newStageRenderer != null)
            {
                SetAlpha(newStageRenderer, progress);
            }
            newStage.transform.localScale = newStageScale * Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(progress));
            yield return null;
        }

        SetAlpha(spriteRenderer, 0f);
        if (newStageRenderer != null)
        {
            SetAlpha(newStageRenderer, 1f);
        }
        newStage.transform.localScale = newStageScale;
        transform.localScale = oldStageScale;
    }

    // Call this from the day/sleep system
    public void OnNewDay()
    {
        WateredToday = false;
    }

    private void ApplySprite()
    {
        int spriteIndex = Mathf.Clamp((int)Stage, 0, stageSprites.Length - 1);
        spriteRenderer.sprite = stageSprites[spriteIndex];
    }

    private static void SetAlpha(SpriteRenderer renderer, float alpha)
    {
        Color color = renderer.color;
        color.a = alpha;
        renderer.color = color;
    }

    private static float EaseOutBack(float value)
    {
        const float overshoot = 1.70158f;
        const float overshootPlusOne = overshoot + 1f;
        return 1f + overshootPlusOne * Mathf.Pow(value - 1f, 3f) + overshoot * Mathf.Pow(value - 1f, 2f);
    }
}
