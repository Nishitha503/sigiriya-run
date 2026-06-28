using UnityEngine;

namespace SigiriyaRun.VFX
{
    public class AutoDestroyVFX : MonoBehaviour
    {
        [SerializeField] private float lifetime = 1.2f;

        private void Start()
        {
            Destroy(gameObject, lifetime);
        }
    }
}
