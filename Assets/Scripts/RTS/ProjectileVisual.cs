using UnityEngine;

namespace LowPolyRTS
{
    public sealed class ProjectileVisual : MonoBehaviour
    {
        private Vector3 target;
        private float life = 1f;

        public void Launch(Vector3 point)
        {
            target = point;
        }

        private void Update()
        {
            life -= Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, target, 24f * Time.deltaTime);

            if (life <= 0f || Vector3.Distance(transform.position, target) < 0.15f)
            {
                Destroy(gameObject);
            }
        }
    }
}
