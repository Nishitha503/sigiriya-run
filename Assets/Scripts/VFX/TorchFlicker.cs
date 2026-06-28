using UnityEngine;

namespace SigiriyaRun.VFX
{
    public class TorchFlicker : MonoBehaviour
    {
        [Header("Light Settings")]
        [SerializeField] private Light targetLight;
        [SerializeField] private float baseIntensity = 4.2f;
        [SerializeField] private float intensityVariation = 1.6f;
        [SerializeField] private float flickerSpeed = 9.5f;
        [SerializeField] private Color warmColor = new Color(1.0f, 0.56f, 0.16f);
        [SerializeField] private Color hotColor = new Color(1.0f, 0.78f, 0.34f);

        [Header("Flame Visual")]
        [SerializeField] private Transform flameVisual;
        [SerializeField] private float scaleVariation = 0.18f;

        private float _noiseSeed;
        private Vector3 _baseFlameScale = Vector3.one;

        private void Awake()
        {
            _noiseSeed = Random.Range(0f, 1000f);
            if (targetLight == null)
            {
                targetLight = GetComponent<Light>();
            }
            if (flameVisual != null)
            {
                _baseFlameScale = flameVisual.localScale;
            }
        }

        private void Update()
        {
            float t = Time.time * flickerSpeed + _noiseSeed;
            float n1 = Mathf.PerlinNoise(t, _noiseSeed * 0.1f);
            float n2 = Mathf.PerlinNoise(t * 1.9f, _noiseSeed * 0.37f);
            float blend = Mathf.Clamp01(n1 * 0.65f + n2 * 0.35f);

            if (targetLight != null)
            {
                targetLight.intensity = baseIntensity + (blend - 0.5f) * 2f * intensityVariation;
                targetLight.color = Color.Lerp(warmColor, hotColor, blend);
            }

            if (flameVisual != null)
            {
                float sx = 1f + (blend - 0.5f) * scaleVariation;
                float sy = 1f + (n2 - 0.5f) * scaleVariation * 2.2f;
                flameVisual.localScale = new Vector3(_baseFlameScale.x * sx, _baseFlameScale.y * sy, _baseFlameScale.z * sx);
            }
        }
    }
}
