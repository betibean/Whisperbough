using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Whisperbough.Core;

namespace Whisperbough.Climate
{
    /// <summary>
    /// Makes today's weather visible in your scene: tints your Global Light 2D (and shifts it a little per season),
    /// and drops rain / snow / wind streaks and drifting fog in front of the camera.
    /// All effects are generated in code, so there is nothing to assign.
    /// </summary>
    public class WeatherVisuals : MonoBehaviour
    {
        private const int MaxParticles = 220;

        // Light
        private Light2D globalLight;
        private Color originalLightColor;
        private float originalLightIntensity;
        private Color currentColorMultiplier = Color.white;
        private float currentIntensityMultiplier = 1f;

        // Particles and fog
        private Camera mainCamera;
        private Transform weatherRig;
        private SpriteRenderer[] particleRenderers;
        private Vector2[] particlePositions;   // 0 to 1 across the screen
        private float[] particleSeeds;         // random number per particle, so they don't all move the same
        private SpriteRenderer[] fogRenderers;
        private float fogAlpha;
        private int sortingLayerId;

        private void Start()
        {
            // Find the global light and remember how it looked before we touched it.
            foreach (Light2D light in FindObjectsByType<Light2D>())
            {
                if (light.lightType != Light2D.LightType.Global)
                {
                    continue;
                }

                globalLight = light;
                originalLightColor = light.color;
                originalLightIntensity = light.intensity;
                break;
            }

            // Draw the weather on the top sorting layer.
            SortingLayer[] sortingLayers = SortingLayer.layers;
            sortingLayerId = sortingLayers.Length > 0 ? sortingLayers[sortingLayers.Length - 1].id : 0;

            particlePositions = new Vector2[MaxParticles];
            particleSeeds = new float[MaxParticles];
            for (int i = 0; i < MaxParticles; i++)
            {
                particlePositions[i] = new Vector2(Random.value, Random.value);
                particleSeeds[i] = Random.value;
            }
        }

        private void OnDestroy()
        {
            if (globalLight != null)
            {
                globalLight.color = originalLightColor;
                globalLight.intensity = originalLightIntensity;
            }

            if (weatherRig != null)
            {
                Destroy(weatherRig.gameObject);
            }
        }

        private void EnsureRig()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            if (mainCamera == null)
            {
                return;
            }
            if (weatherRig != null && weatherRig.parent == mainCamera.transform)
            {
                return;
            }

            if (weatherRig != null)
            {
                Destroy(weatherRig.gameObject);
            }

            weatherRig = new GameObject("WeatherRig").transform;
            weatherRig.SetParent(mainCamera.transform, false);
            weatherRig.localPosition = new Vector3(0f, 0f, 5f);

            particleRenderers = new SpriteRenderer[MaxParticles];
            for (int i = 0; i < MaxParticles; i++)
            {
                particleRenderers[i] = MakeSprite("p" + i, ProceduralSprites.Streak());
            }

            fogRenderers = new[]
            {
                MakeSprite("fogA", ProceduralSprites.SoftEllipse()),
                MakeSprite("fogB", ProceduralSprites.SoftEllipse())
            };
            foreach (SpriteRenderer fogRenderer in fogRenderers)
            {
                fogRenderer.color = new Color(0.93f, 0.95f, 0.98f, 0f);
            }
        }

        private SpriteRenderer MakeSprite(string objectName, Sprite sprite)
        {
            GameObject spriteObject = new GameObject(objectName);
            spriteObject.transform.SetParent(weatherRig, false);

            SpriteRenderer spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingLayerID = sortingLayerId;
            spriteRenderer.sortingOrder = 500;

            spriteObject.SetActive(false);
            return spriteRenderer;
        }

        private void Update()
        {
            DayManager dayManager = DayManager.Instance;
            if (dayManager == null)
            {
                return;
            }

            WeatherType weather = dayManager.Weather.Today;

            UpdateLight(weather, dayManager.Clock.Season);
            EnsureRig();

            if (weatherRig == null)
            {
                return;
            }
            UpdateParticles(weather);
        }

        // ------------------------------------------------------------ light

        private void UpdateLight(WeatherType weather, Season season)
        {
            if (globalLight == null)
            {
                return;
            }

            // Colour and brightness for today's weather
            Color targetColor;
            float targetIntensity;
            switch (weather)
            {
                case WeatherType.Fog:       targetColor = new Color(0.92f, 0.95f, 1.0f);  targetIntensity = 1.0f;  break;
                case WeatherType.SoftRain:  targetColor = new Color(0.80f, 0.87f, 0.97f); targetIntensity = 0.92f; break;
                case WeatherType.HeavyRain: targetColor = new Color(0.58f, 0.66f, 0.80f); targetIntensity = 0.78f; break;
                case WeatherType.WarmWind:  targetColor = new Color(1.0f, 0.95f, 0.83f);  targetIntensity = 1.0f;  break;
                case WeatherType.Frost:     targetColor = new Color(0.82f, 0.92f, 1.0f);  targetIntensity = 1.0f;  break;
                default:                    targetColor = Color.white;                    targetIntensity = 1f;    break;
            }

            // A small tint for the season
            switch (season)
            {
                case Season.Summer: targetColor *= new Color(1.0f, 0.99f, 0.93f); break;
                case Season.Autumn: targetColor *= new Color(1.0f, 0.93f, 0.85f); break;
                case Season.Winter: targetColor *= new Color(0.92f, 0.96f, 1.0f); break;
            }
            targetColor.a = 1f;

            // Fade smoothly toward the target instead of snapping.
            float fadeSpeed = 1f - Mathf.Exp(-2f * Time.deltaTime);
            currentColorMultiplier = Color.Lerp(currentColorMultiplier, targetColor, fadeSpeed);
            currentIntensityMultiplier = Mathf.Lerp(currentIntensityMultiplier, targetIntensity, fadeSpeed);

            globalLight.color = new Color(
                originalLightColor.r * currentColorMultiplier.r,
                originalLightColor.g * currentColorMultiplier.g,
                originalLightColor.b * currentColorMultiplier.b,
                originalLightColor.a);
            globalLight.intensity = originalLightIntensity * currentIntensityMultiplier;
        }

        // ------------------------------------------------------------ particles

        private static int GetParticleCount(WeatherType weather)
        {
            switch (weather)
            {
                case WeatherType.SoftRain: return 70;
                case WeatherType.HeavyRain: return 200;
                case WeatherType.Frost: return 80;
                case WeatherType.WarmWind: return 25;
                default: return 0;
            }
        }

        private void UpdateParticles(WeatherType weather)
        {
            float halfHeight = mainCamera.orthographicSize;
            float halfWidth = halfHeight * mainCamera.aspect;
            float deltaTime = Time.deltaTime;
            int activeCount = GetParticleCount(weather);

            for (int i = 0; i < MaxParticles; i++)
            {
                SpriteRenderer particleRenderer = particleRenderers[i];

                // Only show as many particles as this weather needs.
                bool isActive = i < activeCount;
                if (particleRenderer.gameObject.activeSelf != isActive)
                {
                    particleRenderer.gameObject.SetActive(isActive);
                }
                if (!isActive)
                {
                    continue;
                }

                Vector2 position = particlePositions[i];
                float rotation = 0f;
                Vector3 scale = Vector3.one;
                Color color = Color.white;

                switch (weather)
                {
                    case WeatherType.SoftRain:
                        position.y -= 0.9f * deltaTime;
                        position.x -= 0.07f * deltaTime;
                        rotation = 5f;
                        scale = new Vector3(0.7f, 0.7f, 1f);
                        color = new Color(0.8f, 0.9f, 1f, 0.55f);
                        break;

                    case WeatherType.HeavyRain:
                        position.y -= 1.8f * deltaTime;
                        position.x -= 0.22f * deltaTime;
                        rotation = 12f;
                        scale = new Vector3(1f, 1.2f, 1f);
                        color = new Color(0.62f, 0.78f, 1f, 0.7f);
                        break;

                    case WeatherType.Frost:
                        position.y -= (0.1f + particleSeeds[i] * 0.1f) * deltaTime;
                        position.x += Mathf.Sin(Time.time + particleSeeds[i] * 20f) * 0.04f * deltaTime;
                        scale = Vector3.one * (0.5f + particleSeeds[i] * 0.5f);
                        color = new Color(1f, 1f, 1f, 0.85f);
                        break;

                    case WeatherType.WarmWind:
                        position.x += (0.9f + particleSeeds[i]) * deltaTime;
                        position.y += Mathf.Sin(Time.time * 2f + particleSeeds[i] * 10f) * 0.03f * deltaTime;
                        rotation = 90f;
                        scale = new Vector3(0.6f, 1.6f, 1f);
                        color = new Color(1f, 0.95f, 0.8f, 0.4f);
                        break;
                }

                // Wrap around the edges of the screen.
                if (position.y < 0f)
                {
                    position.y += 1f;
                    position.x = Random.value;
                }
                if (position.x < 0f)
                {
                    position.x += 1f;
                }
                if (position.x > 1f)
                {
                    position.x -= 1f;
                    position.y = Random.value;
                }
                particlePositions[i] = position;

                Transform particleTransform = particleRenderer.transform;
                particleTransform.localPosition = new Vector3((position.x - 0.5f) * 2f * halfWidth, (position.y - 0.5f) * 2f * halfHeight, 0f);
                particleTransform.localRotation = Quaternion.Euler(0, 0, rotation);
                particleTransform.localScale = weather == WeatherType.Frost ? Vector3.one * (0.12f * scale.x) : scale;

                // Snow is a round dot, everything else is a streak.
                if (weather == WeatherType.Frost)
                {
                    particleRenderer.sprite = ProceduralSprites.SoftDot();
                }
                else
                {
                    particleRenderer.sprite = ProceduralSprites.Streak();
                }
                particleRenderer.color = color;
            }

            // Fog banks fade in and out slowly.
            float targetFogAlpha = weather == WeatherType.Fog ? 0.28f : 0f;
            fogAlpha = Mathf.MoveTowards(fogAlpha, targetFogAlpha, deltaTime * 0.3f);

            for (int i = 0; i < fogRenderers.Length; i++)
            {
                bool isVisible = fogAlpha > 0.005f;
                if (fogRenderers[i].gameObject.activeSelf != isVisible)
                {
                    fogRenderers[i].gameObject.SetActive(isVisible);
                }
                if (!isVisible)
                {
                    continue;
                }

                float drift = Mathf.Sin(Time.time * 0.08f + i * 2.1f) * halfWidth * 0.35f;
                float sideOffset = (i == 0 ? -halfWidth * 0.25f : halfWidth * 0.3f);
                float heightOffset = (i == 0 ? -0.15f : 0.2f) * halfHeight;

                fogRenderers[i].transform.localPosition = new Vector3(drift + sideOffset, heightOffset, 0f);
                fogRenderers[i].transform.localScale = new Vector3(halfWidth * 2.6f, halfHeight * 4.2f, 1f);
                fogRenderers[i].color = new Color(0.93f, 0.95f, 0.98f, fogAlpha);
            }
        }
    }
}
