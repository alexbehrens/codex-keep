using UnityEngine;

namespace LowPolyRTS
{
    public sealed class ResourceNode : MonoBehaviour
    {
        public ResourceKind kind;
        public int remaining = 600;

        public bool IsDepleted => remaining <= 0;

        public void Configure(ResourceKind resourceKind, int amount)
        {
            kind = resourceKind;
            remaining = amount;
        }

        public int Harvest(int amount)
        {
            if (remaining <= 0)
            {
                return 0;
            }

            int taken = Mathf.Min(amount, remaining);
            remaining -= taken;
            if (remaining <= 0)
            {
                gameObject.SetActive(false);
            }

            return taken;
        }
    }
}
