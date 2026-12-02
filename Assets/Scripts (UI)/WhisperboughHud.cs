using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Whisperbough.Climate;
using Whisperbough.Core;
using Whisperbough.Interaction;
using Whisperbough.Plants;

namespace Whisperbough.Hud
{
    /// <summary>
    /// Drives the on-screen UI you built by hand in the editor: date/weather card (top right), the interaction prompt,
    /// message toasts, the sleep fade, the orchard book (B) and an F1 debug panel.
    /// Put this on the "Whisperbough UI" object under your Canvas and drag the UI objects into the slots below.
    /// Any slot you leave empty is simply skipped.
    /// </summary>
    public class WhisperboughHud : MonoBehaviour
    {
        public static WhisperboughHud Instance { get; private set; }

        [Header("Date / weather card")]
        [SerializeField] private Image seasonIcon;
        [SerializeField] private TMP_Text dateText;
        [SerializeField] private Image weatherIcon;
        [SerializeField] private TMP_Text weatherText;
        [SerializeField] private TMP_Text weatherDesc;
        [SerializeField] private Image forecastIcon;
        [SerializeField] private TMP_Text forecastText;
        [SerializeField] private TMP_Text basketText;

        [Header("Interaction prompt (centre-anchored pill)")]
        [SerializeField] private RectTransform prompt;
        [SerializeField] private TMP_Text promptText;

        [Header("Toast")]
        [SerializeField] private Image toastBg;
        [SerializeField] private TMP_Text toastText;

        [Header("Sleep fade (full-screen image, last in the hierarchy)")]
        [SerializeField] private Image fade;

        [Header("Orchard book")]
        [SerializeField] private BookPanel book;

        [Header("Debug panel (optional, F1)")]
        [SerializeField] private GameObject debugPanel;
        [SerializeField] private TMP_Text statusText;

        private float toastTimeLeft;
        private static readonly Color ToastBgColor = new Color(0.24f, 0.19f, 0.22f, 0.88f);

        private void Awake()
        {
            // Only one HUD is allowed.
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            // Start everything in its resting state so it doesn't matter how the scene was left in the editor.
            if (book != null)
            {
                book.Register();
                book.gameObject.SetActive(false);
            }
            if (prompt != null)
            {
                prompt.gameObject.SetActive(false);
            }
            if (toastBg != null)
            {
                toastBg.gameObject.SetActive(false);
            }
            if (debugPanel != null)
            {
                debugPanel.SetActive(false);
            }
            if (fade != null)
            {
                SetFadeAlpha(0f);
                fade.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            if (book != null)
            {
                book.Unregister();
            }
        }

        // ------------------------------------------------------------ public API

        public void Toast(string message)
        {
            if (toastText == null || toastBg == null)
            {
                return;
            }

            toastText.text = message;
            toastBg.gameObject.SetActive(true);
            toastTimeLeft = 4f;
        }

        public IEnumerator FadeRoutine(float targetAlpha, float duration)
        {
            if (fade == null)
            {
                yield break;
            }

            fade.enabled = true;
            float startAlpha = fade.color.a;

            for (float timePassed = 0; timePassed < duration; timePassed += Time.deltaTime)
            {
                SetFadeAlpha(Mathf.Lerp(startAlpha, targetAlpha, timePassed / duration));
                yield return null;
            }

            SetFadeAlpha(targetAlpha);
            if (targetAlpha <= 0f)
            {
                fade.enabled = false;
            }
        }

        private void SetFadeAlpha(float alpha)
        {
            if (fade == null)
            {
                return;
            }

            Color color = fade.color;
            color.a = alpha;
            fade.color = color;
        }

        // Debug buttons: hook these to the buttons' OnClick in the Inspector and type the number in the int box.

        // Weather: 0 Clear, 1 Fog, 2 SoftRain, 3 HeavyRain, 4 WarmWind, 5 Frost
        public void DebugForceWeather(int weather)
        {
            if (DayManager.Instance != null)
            {
                DayManager.Instance.DebugForceTomorrow((WeatherType)weather);
            }
        }

        // Season: 0 Spring, 1 Summer, 2 Autumn, 3 Winter
        public void DebugSetSeason(int season)
        {
            if (DayManager.Instance != null)
            {
                DayManager.Instance.DebugSetSeason((Season)season);
            }
        }

        public void DebugSkipDays(int days)
        {
            if (DayManager.Instance != null)
            {
                DayManager.Instance.DebugSkipDays(days);
            }
        }

        // ------------------------------------------------------------ per frame

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && debugPanel != null && keyboard.f1Key.wasPressedThisFrame)
            {
                debugPanel.SetActive(!debugPanel.activeSelf);
            }

            RefreshCard();
            UpdatePrompt();

            if (debugPanel != null && debugPanel.activeSelf)
            {
                UpdateStatus();
            }

            // B opens and closes the book.
            if (keyboard != null && keyboard.bKey.wasPressedThisFrame && book != null)
            {
                if (book.IsOpen)
                {
                    book.Close();
                }
                else
                {
                    book.Open();
                }
            }

            if (book != null)
            {
                book.Tick();
            }

            // Fade the toast out near the end of its time.
            if (toastBg != null && toastBg.gameObject.activeSelf)
            {
                toastTimeLeft -= Time.deltaTime;
                float alpha = Mathf.Clamp01(toastTimeLeft / 0.6f);

                toastBg.color = new Color(ToastBgColor.r, ToastBgColor.g, ToastBgColor.b, ToastBgColor.a * alpha);
                if (toastText != null)
                {
                    toastText.color = new Color(1f, 1f, 1f, alpha);
                }
                if (toastTimeLeft <= 0f)
                {
                    toastBg.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateStatus()
        {
            if (statusText == null)
            {
                return;
            }

            PlayerInteractor player = PlayerInteractor.Instance;
            string status = "Player interaction: " + (player != null ? "OK" : "MISSING (no PlayerInteractor on the Player)");
            status += "\nPlants registered: " + PlantCare.All.Count + "   |   interactables: " + InteractableRegistry.All.Count;

            if (player != null)
            {
                // Find the plant closest to the player.
                float nearestDistance = float.MaxValue;
                string nearestName = "-";
                float nearestRadius = 0f;
                foreach (PlantCare plant in PlantCare.All)
                {
                    float distance = plant.DistanceFrom(player.Anchor);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestName = plant.name;
                        nearestRadius = plant.Radius;
                    }
                }

                status += "\nNearest plant: " + nearestName + (nearestDistance < float.MaxValue ? "  distance " + nearestDistance.ToString("0.00") + " (needs <= " + nearestRadius.ToString("0.00") + ")" : "");
                status += "\nCurrent target: " + (player.Current != null ? player.Current.Prompt : "none");
                status += "\nPlayer anchor " + player.Anchor.ToString("0.00");

                // Only the first plant's bounds are shown.
                foreach (PlantCare plant in PlantCare.All)
                {
                    Bounds bounds = plant.ActiveBounds;
                    status += "\nPlant bounds center " + bounds.center.ToString("0.00") + " size " + bounds.size.ToString("0.00");
                    break;
                }
            }

            statusText.text = status;
        }

        private void RefreshCard()
        {
            DayManager dayManager = DayManager.Instance;
            if (dayManager == null)
            {
                return;
            }

            if (seasonIcon != null)
            {
                seasonIcon.sprite = SpriteLibrary.GetSprite(ArtPaths.SeasonIcon(dayManager.Clock.Season));
            }
            if (dateText != null)
            {
                dateText.text = dayManager.Clock.Season + ", day " + dayManager.Clock.DayOfSeason;
            }

            if (weatherIcon != null)
            {
                weatherIcon.sprite = SpriteLibrary.GetSprite(ArtPaths.WeatherIcon(dayManager.Weather.Today));
            }
            if (weatherText != null)
            {
                weatherText.text = WeatherTable.DisplayName(dayManager.Weather.Today);
            }
            if (weatherDesc != null)
            {
                weatherDesc.text = WeatherTable.Description(dayManager.Weather.Today);
            }

            // Forecast, with a warning for bad weather
            WeatherType tomorrow = dayManager.Weather.Tomorrow;
            if (forecastIcon != null)
            {
                forecastIcon.sprite = SpriteLibrary.GetSprite(ArtPaths.WeatherIcon(tomorrow));
            }

            bool isBadWeather = tomorrow == WeatherType.Frost || tomorrow == WeatherType.HeavyRain;
            if (forecastText != null)
            {
                forecastText.text = "Tomorrow: " + WeatherTable.DisplayName(tomorrow) + (isBadWeather ? "  (!)" : "");
                forecastText.color = isBadWeather ? UiKit.Warn : UiKit.Ink;
            }

            if (basketText != null)
            {
                basketText.text = "Basket: " + Basket.Total + " item(s)";
            }
        }

        private void UpdatePrompt()
        {
            if (prompt == null)
            {
                return;
            }

            PlayerInteractor player = PlayerInteractor.Instance;
            IInteractable currentTarget = player != null ? player.Current : null;

            bool shouldShow = currentTarget != null && currentTarget.CanInteract && (book == null || !book.IsOpen);
            prompt.gameObject.SetActive(shouldShow);
            if (!shouldShow)
            {
                return;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return;
            }

            if (promptText != null)
            {
                promptText.text = currentTarget.Prompt;
                prompt.sizeDelta = new Vector2(Mathf.Max(240f, promptText.preferredWidth + 60f), 52f);
            }

            // The prompt must sit directly under a full-screen, centre-pivot parent (your "Whisperbough UI" object).
            RectTransform parentRect = prompt.parent as RectTransform;
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(mainCamera, currentTarget.PromptPoint);

            if (parentRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPoint, null, out Vector2 localPoint))
            {
                prompt.anchoredPosition = localPoint + new Vector2(0f, 40f);
            }
        }
    }
}
