using System;
using UnityEngine;

namespace Whisperbough.Plants
{
    /// <summary>Personality flags. A plant can have several. Badges: Resources/Art/Traits/trait_&lt;name&gt;.png</summary>
    [Flags]
    public enum PlantTrait
    {
        None = 0,
        Shy = 1,
        Playful = 2,
        Melancholic = 4,
        Sensitive = 8,
        Hardy = 16
    }

    /// <summary>The combined effect of a plant's traits. Edit PlantTraits.Resolve to tune personalities.</summary>
    public struct TraitEffects
    {
        public float talkMult;          // affection from talking
        public float careMult;          // affection from water / fertilizer / pruning
        public int neglectTolerance;    // days without care before it gets lonely, then loses affection
        public float frostStunMult;     // multiplies the weather's stun chance
        public float rainAffection;     // extra affection multiplier in soft rain / fog
        public float soggyThreshold;    // soil moisture at which this plant turns Soggy
        public float magicResponse;     // how strongly magic saturation matters (dreamy threshold / infusing)
    }

    public static class PlantTraits
    {
        private const float DefaultSoggyThreshold = 85f;

        public static readonly PlantTrait[] All =
            { PlantTrait.Shy, PlantTrait.Playful, PlantTrait.Melancholic, PlantTrait.Sensitive, PlantTrait.Hardy };

        public static TraitEffects Resolve(PlantTrait traits)
        {
            // Start with an average plant, then apply each trait on top.
            TraitEffects effects = new TraitEffects
            {
                talkMult = 1f,
                careMult = 1f,
                neglectTolerance = 3,
                frostStunMult = 1f,
                rainAffection = 1f,
                soggyThreshold = DefaultSoggyThreshold,
                magicResponse = 1f
            };

            if ((traits & PlantTrait.Shy) != 0)
            {
                effects.talkMult *= 0.5f;
                effects.careMult *= 1.15f;
                effects.neglectTolerance = Mathf.Min(effects.neglectTolerance, 2);
            }
            if ((traits & PlantTrait.Playful) != 0)
            {
                effects.talkMult *= 1.5f;
                effects.neglectTolerance = Mathf.Min(effects.neglectTolerance, 2);
            }
            if ((traits & PlantTrait.Melancholic) != 0)
            {
                effects.rainAffection *= 1.5f;
                effects.neglectTolerance += 1;
            }
            if ((traits & PlantTrait.Sensitive) != 0)
            {
                effects.frostStunMult *= 1.6f;
                effects.soggyThreshold = 75f;
                effects.magicResponse *= 1.5f;
            }
            if ((traits & PlantTrait.Hardy) != 0)
            {
                effects.frostStunMult *= 0.25f;
                effects.soggyThreshold = 90f;
                effects.neglectTolerance += 1;
            }

            return effects;
        }
    }
}
