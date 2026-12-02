using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Whisperbough.Core;
using Whisperbough.Ground;
using Whisperbough.Hud;
using Whisperbough.Interaction;

namespace Whisperbough.Plants
{
    public enum CareAction { Water, Fertilize, Magic, Talk, Prune, Harvest }

    /// <summary>
    /// Puts a living, feeling plant (mood, traits, affection, soil) onto a spot in your scene.
    /// Put it on the parent of the stage sprites (e.g. "Camomile" with Plant_seedling / Plant_sapling / Plant_mature).
    /// It finds the stage sprites by name, shows the right one for the current growth stage, floats a mood icon above it,
    /// and lets the player tend it in the world: walk up, E waters, T talk, F fertilize, G magic dust, R prune, H harvest. Details (mood, affection, soil) are read in the Book.
    /// It switches off the old click-to-water 'Plant' script on those objects.
    /// </summary>
    public class PlantCare : MonoBehaviour, IInteractable
    {
        public static readonly List<PlantCare> All = new List<PlantCare>();

        [Header("Species")]
        [Tooltip("Optional. Drag a PlantData asset here, or leave empty and use the Species Id below.")]
        [SerializeField] private PlantData data;
        [Tooltip("Built-in species: camomile, apple_tree, raspberry_bush, blueberry_bush, plum_tree, dandelion, pine_tree")]
        [SerializeField] private string speciesId = "camomile";

        [Header("Starting state")]
        [SerializeField] private GrowthStage startStage = GrowthStage.Seedling;
        [SerializeField, Range(0, 100)] private float startAffection = 20f;
        [SerializeField, Range(0, 100)] private float startFertility = 55f;
        [SerializeField, Range(0, 100)] private float startMoisture = 35f;
        [SerializeField, Range(0, 100)] private float startMagic = 15f;

        [Header("Visuals")]
        [Tooltip("Sprite object to show for Seedling, Sapling, Mature, Ancient (in that order). Filled automatically from child names. If there is no Ancient art, the Mature one is shown bigger.")]
        [SerializeField] private GameObject[] stageVisuals;
        [SerializeField] private float moodBubbleSize = 0.2f;
        [SerializeField] private float interactRadius = 1.3f;

        public PlantInstance State { get; private set; }
        public SoilPlot Soil { get; private set; }
        public bool IsBusy { get; private set; }

        // These three arrays line up with stageVisuals.
        private Vector3[] stageBaseScales;
        private SpriteRenderer[] stageRenderers;
        private Collider2D[] stageColliders;

        private SpriteRenderer moodRenderer;
        private SpriteRenderer soilRenderer;
        private GrowthStage shownStage;
        private bool isTransitioning;
        private float bobOffset;

        // ------------------------------------------------------------ setup

        private void Awake()
        {
            // The old click-to-water script would fight with this one, so switch it off.
            foreach (MonoBehaviour script in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (script != null && script.GetType().Name == "Plant")
                {
                    script.enabled = false;
                }
            }

            PlantData species = data != null ? data : PlantDefaults.Get(speciesId);
            if (species == null)
            {
                Debug.LogWarning("[Whisperbough] Unknown species id '" + speciesId + "' on " + name + ". Using camomile.", this);
                species = PlantDefaults.Get("camomile");
            }

            State = new PlantInstance(species, startStage, startAffection);

            // Each plant gets its own soil, seeded from where it stands.
            int soilSeed = Mathf.RoundToInt(transform.position.x * 1000f) * 31 + Mathf.RoundToInt(transform.position.y * 1000f);
            Soil = SoilPlot.CreateRandom(new System.Random(soilSeed));
            Soil.Fertility = startFertility;
            Soil.Moisture = startMoisture;
            Soil.Magic = startMagic;

            if (stageVisuals == null || stageVisuals.Length == 0)
            {
                AutoDetectVisuals();
            }
            if (stageVisuals == null || stageVisuals.Length == 0)
            {
                BuildPlaceholderVisuals(species);
            }

            stageBaseScales = new Vector3[stageVisuals.Length];
            stageRenderers = new SpriteRenderer[stageVisuals.Length];
            stageColliders = new Collider2D[stageVisuals.Length];
            for (int i = 0; i < stageVisuals.Length; i++)
            {
                stageBaseScales[i] = stageVisuals[i].transform.localScale;
                stageRenderers[i] = stageVisuals[i].GetComponentInChildren<SpriteRenderer>(true);
                stageColliders[i] = stageVisuals[i].GetComponentInChildren<Collider2D>(true);
            }

            bobOffset = Random.value * 10f;
            moodRenderer = MakeEffectSprite("MoodIcon");
            soilRenderer = MakeEffectSprite("SoilPatch");
            soilRenderer.sprite = ProceduralSprites.SoftEllipse();

            shownStage = State.Stage;
            ShowStageImmediately(shownStage);
        }

        private void OnEnable()
        {
            All.Add(this);
            InteractableRegistry.All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
            InteractableRegistry.All.Remove(this);
        }

        /// <summary>Finds child sprites named *seedling*, *sapling*, *mature*, *ancient*. Public so the editor setup can bake it into the scene.</summary>
        public void AutoDetectVisuals()
        {
            string[] stageNames = { "seedling", "sapling", "mature", "ancient" };
            GameObject[] foundVisuals = new GameObject[4];

            foreach (SpriteRenderer spriteRenderer in GetComponentsInChildren<SpriteRenderer>(true))
            {
                string childName = spriteRenderer.gameObject.name.ToLowerInvariant();
                for (int i = 0; i < 4; i++)
                {
                    if (foundVisuals[i] == null && childName.Contains(stageNames[i]))
                    {
                        foundVisuals[i] = spriteRenderer.gameObject;
                    }
                }
            }

            GameObject firstFound = null;
            foreach (GameObject visual in foundVisuals)
            {
                if (visual != null)
                {
                    firstFound = visual;
                    break;
                }
            }

            if (firstFound == null)
            {
                stageVisuals = new GameObject[0];
                return;
            }

            // Fill the gaps: a missing stage reuses the previous stage's sprite.
            GameObject[] filledVisuals = new GameObject[4];
            GameObject previousVisual = firstFound;
            for (int i = 0; i < 4; i++)
            {
                filledVisuals[i] = foundVisuals[i] != null ? foundVisuals[i] : previousVisual;
                previousVisual = filledVisuals[i];
            }
            stageVisuals = filledVisuals;
        }

        private void BuildPlaceholderVisuals(PlantData species)
        {
            stageVisuals = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject placeholder = new GameObject("Placeholder_" + (GrowthStage)i);
                placeholder.transform.SetParent(transform, false);
                placeholder.transform.localScale = Vector3.one * 0.35f;

                SpriteRenderer spriteRenderer = placeholder.AddComponent<SpriteRenderer>();
                spriteRenderer.sprite = SpriteLibrary.GetSprite(ArtPaths.Stage((GrowthStage)i));
                spriteRenderer.color = species.tint;
                stageVisuals[i] = placeholder;
            }
        }

        private SpriteRenderer MakeEffectSprite(string childName)
        {
            GameObject effectObject = new GameObject(childName);
            effectObject.transform.SetParent(transform, false);
            return effectObject.AddComponent<SpriteRenderer>();
        }

        // ------------------------------------------------------------ visuals

        private int VisualIndexFor(GrowthStage stage)
        {
            return Mathf.Min((int)stage, stageVisuals.Length - 1);
        }

        private float StageSizeMultiplier(GrowthStage stage)
        {
            // No dedicated Ancient art, so draw the Mature sprite bigger.
            if (stage == GrowthStage.Ancient && stageVisuals.Length >= 4 && stageVisuals[3] == stageVisuals[2])
            {
                return 1.25f;
            }
            return 1f;
        }

        private void ShowStageImmediately(GrowthStage stage)
        {
            int shownIndex = VisualIndexFor(stage);
            for (int i = 0; i < stageVisuals.Length; i++)
            {
                bool shouldShow = i == shownIndex || stageVisuals[i] == stageVisuals[shownIndex];
                stageVisuals[i].SetActive(shouldShow);

                if (shouldShow)
                {
                    stageVisuals[i].transform.localScale = stageBaseScales[i] * StageSizeMultiplier(stage);
                    SetAlpha(stageRenderers[i], 1f);
                }
            }
        }

        private static void SetAlpha(SpriteRenderer renderer, float alpha)
        {
            if (renderer == null)
            {
                return;
            }

            Color color = renderer.color;
            color.a = alpha;
            renderer.color = color;
        }

        private IEnumerator GrowTransition(GrowthStage fromStage, GrowthStage toStage)
        {
            isTransitioning = true;
            int oldIndex = VisualIndexFor(fromStage);
            int newIndex = VisualIndexFor(toStage);
            const float duration = 0.9f;

            if (stageVisuals[oldIndex] == stageVisuals[newIndex])
            {
                // Same artwork (e.g. Mature to Ancient), so just give it a little growth pop.
                Transform visualTransform = stageVisuals[oldIndex].transform;
                Vector3 startScale = stageBaseScales[oldIndex] * StageSizeMultiplier(fromStage);
                Vector3 endScale = stageBaseScales[oldIndex] * StageSizeMultiplier(toStage);

                for (float timePassed = 0; timePassed < duration; timePassed += Time.deltaTime)
                {
                    visualTransform.localScale = Vector3.LerpUnclamped(startScale, endScale, EaseOutBack(timePassed / duration));
                    yield return null;
                }
                visualTransform.localScale = endScale;
            }
            else
            {
                GameObject oldVisual = stageVisuals[oldIndex];
                GameObject newVisual = stageVisuals[newIndex];
                SpriteRenderer oldRenderer = stageRenderers[oldIndex];
                SpriteRenderer newRenderer = stageRenderers[newIndex];
                Vector3 oldScale = stageBaseScales[oldIndex];
                Vector3 newScale = stageBaseScales[newIndex] * StageSizeMultiplier(toStage);

                newVisual.transform.localScale = newScale * 0.6f;
                SetAlpha(newRenderer, 0f);
                newVisual.SetActive(true);

                // Fade the old stage out while the new one fades in and pops up.
                for (float timePassed = 0; timePassed < duration; timePassed += Time.deltaTime)
                {
                    float progress = Mathf.Clamp01(timePassed / duration);
                    SetAlpha(oldRenderer, 1f - progress);
                    oldVisual.transform.localScale = oldScale * (1f + 0.1f * progress);
                    SetAlpha(newRenderer, progress);
                    newVisual.transform.localScale = Vector3.LerpUnclamped(newScale * 0.6f, newScale, EaseOutBack(progress));
                    yield return null;
                }

                oldVisual.SetActive(false);
                SetAlpha(oldRenderer, 1f);
                oldVisual.transform.localScale = oldScale;
                SetAlpha(newRenderer, 1f);
                newVisual.transform.localScale = newScale;
            }

            isTransitioning = false;
        }

        private static float EaseOutBack(float value)
        {
            value = Mathf.Clamp01(value);
            const float overshoot = 1.70158f;
            const float overshootPlusOne = overshoot + 1f;
            return 1f + overshootPlusOne * Mathf.Pow(value - 1f, 3f) + overshoot * Mathf.Pow(value - 1f, 2f);
        }

        private SpriteRenderer ActiveRenderer => stageRenderers[VisualIndexFor(State.Stage)];

        /// <summary>
        /// Where the plant really is in the world. Uses the plant's collider (your click area, which hugs the visible plant)
        /// because sprite bounds include big transparent margins. Falls back to the sprite bounds.
        /// </summary>
        public Bounds ActiveBounds
        {
            get
            {
                int index = VisualIndexFor(State.Stage);
                Collider2D activeCollider = stageColliders[index];

                if (activeCollider != null && activeCollider.enabled && activeCollider.gameObject.activeInHierarchy)
                {
                    return activeCollider.bounds;
                }
                return stageRenderers[index].bounds;
            }
        }

        private void Update()
        {
            // Start the grow animation when the plant reaches a new stage.
            if (State.Stage != shownStage && !isTransitioning)
            {
                StartCoroutine(GrowTransition(shownStage, State.Stage));
                shownStage = State.Stage;
            }
        }

        private void LateUpdate()
        {
            SpriteRenderer plantRenderer = ActiveRenderer;
            if (plantRenderer == null)
            {
                return;
            }

            // Gentle tint: frozen = icy, thirsty = dull and dry.
            if (!isTransitioning)
            {
                Color tint = Color.white;
                if (State.StunnedToday) tint = new Color(0.72f, 0.9f, 1f);
                else if (State.Mood == PlantMood.Thirsty) tint = new Color(0.9f, 0.84f, 0.7f);
                else if (State.Mood == PlantMood.Soggy) tint = new Color(0.8f, 0.9f, 0.85f);

                Color color = plantRenderer.color;
                color.r = tint.r;
                color.g = tint.g;
                color.b = tint.b;
                plantRenderer.color = color;
            }

            Bounds bounds = ActiveBounds;

            // Mood icon floats above the plant
            Sprite moodSprite = SpriteLibrary.GetSprite(ArtPaths.Mood(State.Mood));
            moodRenderer.sprite = moodSprite;
            moodRenderer.sortingLayerID = plantRenderer.sortingLayerID;
            moodRenderer.sortingOrder = plantRenderer.sortingOrder + 20;

            float moodSpriteWidth = Mathf.Max(0.01f, moodSprite.bounds.size.x);
            moodRenderer.transform.localScale = Vector3.one * (moodBubbleSize / moodSpriteWidth);

            float bob = Mathf.Sin(Time.time * 2f + bobOffset) * 0.04f;
            moodRenderer.transform.position = new Vector3(bounds.center.x, bounds.max.y + moodBubbleSize * 0.7f + bob, plantRenderer.transform.position.z);

            // Damp-soil shadow at the base: darker = wetter
            soilRenderer.sortingLayerID = plantRenderer.sortingLayerID;
            soilRenderer.sortingOrder = plantRenderer.sortingOrder - 1;

            float shadowWidth = Mathf.Max(0.8f, bounds.size.x * 1.3f);
            soilRenderer.transform.localScale = new Vector3(shadowWidth, shadowWidth * 0.35f, 1f);
            soilRenderer.transform.position = new Vector3(bounds.center.x, bounds.min.y + 0.03f, plantRenderer.transform.position.z);
            soilRenderer.color = new Color(0.22f, 0.14f, 0.08f, 0.1f + 0.5f * Soil.Moisture / 100f);
        }

        // ------------------------------------------------------------ IInteractable

        public Vector3 PromptPoint
        {
            get
            {
                if (stageRenderers == null)
                {
                    return transform.position;
                }

                Bounds bounds = ActiveBounds;
                return new Vector3(bounds.center.x, bounds.max.y + moodBubbleSize * 1.6f, 0f);
            }
        }

        public float Radius => Mathf.Max(interactRadius, 2f); // generous, because it is measured to the plant's sprite edge
        public string Prompt => "E Water    T Talk    F Fertilize    G Magic    R Prune    H Harvest";
        public bool CanInteract => !IsBusy && (DayManager.Instance == null || !DayManager.Instance.IsSleeping);

        public float DistanceFrom(Vector3 playerPosition)
        {
            Bounds bounds = ActiveBounds;
            Vector2 closestPoint = new Vector2(
                Mathf.Clamp(playerPosition.x, bounds.min.x, bounds.max.x),
                Mathf.Clamp(playerPosition.y, bounds.min.y, bounds.max.y));

            float distanceToBounds = Vector2.Distance(closestPoint, playerPosition);
            float distanceToPivot = Vector2.Distance(ActiveRenderer.transform.position, playerPosition);
            return Mathf.Min(distanceToBounds, distanceToPivot);
        }

        /// <summary>E = water. The other care actions are separate keys (see PlayerInteractor).</summary>
        public void Interact(PlayerInteractor who)
        {
            Perform(CareAction.Water);
        }

        // ------------------------------------------------------------ time

        /// <summary>Called by DayManager when a day starts. Returns true if frost stunned the plant.</summary>
        public bool OnDayStart(DayContext dayContext)
        {
            Soil.ApplyWeather(dayContext.Mods);
            State.OnDayStart(Soil, dayContext);
            return State.StunnedToday;
        }

        public void OnNight(DayContext dayContext)
        {
            State.NightlyUpdate(Soil, dayContext);
            Soil.NightlyUpdate(dayContext.Mods, dayContext.Season, true);
        }

        // ------------------------------------------------------------ actions

        public bool IsAvailable(CareAction action, out string reason)
        {
            reason = null;

            if (IsBusy)
            {
                reason = "Busy";
                return false;
            }

            if (action == CareAction.Water && (PlayerTools.Instance == null || !PlayerTools.Instance.HasWateringCan))
            {
                reason = "Needs a watering can";
                return false;
            }

            if (action == CareAction.Harvest && (State.Stage < GrowthStage.Mature || State.FruitsReady <= 0))
            {
                reason = State.Stage < GrowthStage.Mature ? "Not grown yet" : "Nothing ripe";
                return false;
            }

            return true;
        }

        public void Perform(CareAction action)
        {
            DayManager dayManager = DayManager.Instance;
            if (dayManager == null || IsBusy)
            {
                return;
            }

            if (!IsAvailable(action, out string reason))
            {
                Say(reason + ".");
                return;
            }

            DayContext dayContext = dayManager.Ctx();
            switch (action)
            {
                case CareAction.Water:
                    StartCoroutine(WaterRoutine(dayContext));
                    break;
                case CareAction.Fertilize:
                    Say(State.Fertilize(Soil, dayContext));
                    break;
                case CareAction.Magic:
                    Say(State.InfuseMagic(Soil, dayContext));
                    break;
                case CareAction.Talk:
                    Say(State.Talk(Soil, dayContext));
                    break;
                case CareAction.Prune:
                    Say(State.Prune(Soil, dayContext));
                    break;
                case CareAction.Harvest:
                    Say(State.Harvest(Soil, dayContext, out HarvestResult harvest));
                    if (harvest.Count > 0)
                    {
                        Basket.Add(harvest);
                    }
                    break;
            }
        }

        private IEnumerator WaterRoutine(DayContext dayContext)
        {
            IsBusy = true;

            PlayerTools playerTools = PlayerTools.Instance;
            Vector3 plantPosition = ActiveRenderer.transform.position;
            bool fromLeft = playerTools.transform.position.x < plantPosition.x;

            yield return playerTools.ShowCan(plantPosition, fromLeft); // existing watering-can animation
            yield return playerTools.Pour();
            Say(State.Water(Soil, dayContext));
            yield return playerTools.HideCan();

            IsBusy = false;
        }

        private static void Say(string message)
        {
            if (WhisperboughHud.Instance != null)
            {
                WhisperboughHud.Instance.Toast(message);
            }
            else
            {
                Debug.Log(message);
            }
        }
    }
}
