using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Subtle 1950s aging tungsten filament flicker for select eerie corridor sconces and warning lights.
    /// Completely isolated to MansionMap.unity.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class MansionFlickerLight : MonoBehaviour
    {
        [Range(0.05f, 0.7f)] public float FlickerAmplitude = 0.22f;
        [Range(1f, 20f)] public float FlickerSpeed = 7.5f;
        [Tooltip("Occasional brief voltage dip like an old 1950s fuse box.")]
        [Range(0f, 1f)] public float OccasionalDipChance = 0.08f;

        private Light _light;
        private float _baseIntensity;
        private float _seed;
        private float _dipTimer;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light != null ? _light.intensity : 2f;
            _seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (_light == null) return;

            float n = Mathf.PerlinNoise(_seed, Time.time * FlickerSpeed);
            float factor = 1f + (n - 0.5f) * 2f * FlickerAmplitude;

            if (_dipTimer > 0f)
            {
                _dipTimer -= Time.deltaTime;
                factor *= 0.35f;
            }
            else if (OccasionalDipChance > 0f && Random.value < OccasionalDipChance * Time.deltaTime)
            {
                _dipTimer = Random.Range(0.05f, 0.16f);
            }

            _light.intensity = Mathf.Max(0.15f, _baseIntensity * factor);
        }
    }
}
