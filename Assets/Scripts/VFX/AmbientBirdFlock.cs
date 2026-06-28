using UnityEngine;

namespace SigiriyaRun.VFX
{
    public class AmbientBirdFlock : MonoBehaviour
    {
        [SerializeField] private float orbitSpeed = 7.5f;
        [SerializeField] private float flapSpeed = 6.5f;

        private Transform[] _birds;

        private void Awake()
        {
            int count = transform.childCount;
            _birds = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                _birds[i] = transform.GetChild(i);
            }
        }

        private void Update()
        {
            transform.Rotate(0f, orbitSpeed * Time.deltaTime, 0f, Space.Self);
            for (int i = 0; i < _birds.Length; i++)
            {
                Transform b = _birds[i];
                if (b == null) continue;
                float flap = Mathf.Sin(Time.time * flapSpeed + i * 1.3f);
                b.localScale = new Vector3(1f, 0.35f + Mathf.Abs(flap) * 0.45f, 1f);
            }
        }
    }
}
