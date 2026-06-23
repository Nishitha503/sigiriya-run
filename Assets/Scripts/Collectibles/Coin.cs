using UnityEngine;

namespace SigiriyaRun.Collectibles
{
    public class Coin : MonoBehaviour
    {
        [SerializeField] private int value = 1;
        [SerializeField] private float spinSpeed = 160f;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobFrequency = 3f;
        [SerializeField] private GameObject collectVfxPrefab;

        public int Value => value;

        private float _baseLocalY;
        private float _phaseOffset;

        private void Awake()
        {
            _baseLocalY = transform.localPosition.y;
            _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        private void OnEnable()
        {
            _baseLocalY = transform.localPosition.y;
        }

        private void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            Vector3 pos = transform.localPosition;
            pos.y = _baseLocalY + Mathf.Sin(Time.time * bobFrequency + _phaseOffset) * bobAmplitude;
            transform.localPosition = pos;
        }

        public void Collect()
        {
            if (collectVfxPrefab != null)
            {
                Instantiate(collectVfxPrefab, transform.position, Quaternion.identity);
            }
            gameObject.SetActive(false);
        }
    }
}
