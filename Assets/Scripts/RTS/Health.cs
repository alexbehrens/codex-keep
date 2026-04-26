using System;
using UnityEngine;

namespace LowPolyRTS
{
    public sealed class Health : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float currentHealth = 100f;
        public bool IsDead { get; private set; }

        public event Action<Health> Died;

        public void Configure(float value)
        {
            maxHealth = value;
            currentHealth = value;
            IsDead = false;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead)
            {
                return;
            }

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            if (currentHealth <= 0f)
            {
                IsDead = true;
                Died?.Invoke(this);
            }
        }

        public void Heal(float amount)
        {
            if (IsDead)
            {
                return;
            }

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        }
    }
}
