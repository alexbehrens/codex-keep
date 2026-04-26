using System.Collections.Generic;
using UnityEngine;

namespace LowPolyRTS
{
    public sealed class BuildingAgent : MonoBehaviour
    {
        private sealed class ProductionOrder
        {
            public UnitDefinition unit;
            public float remaining;
        }

        public Team team;
        public BuildingDefinition definition;
        public Health health;
        public bool IsComplete { get; private set; }

        private readonly Queue<ProductionOrder> queue = new Queue<ProductionOrder>();
        private float buildProgress;
        private float attackTimer;
        private Vector3 fullScale;

        public int QueueCount => queue.Count;
        public bool IsDropoff => IsComplete && definition != null && definition.isDropoff;

        public void Configure(BuildingDefinition buildingDefinition, Team owner, bool complete)
        {
            definition = buildingDefinition;
            team = owner;
            fullScale = transform.localScale;
            health = GetComponent<Health>();
            health.Configure(definition.maxHealth);
            IsComplete = complete;
            buildProgress = complete ? definition.buildTime : 0f;
            UpdateConstructionVisual();
        }

        private void Update()
        {
            if (health == null || health.IsDead || RTSGameManager.Instance.IsGameOver)
            {
                return;
            }

            if (!IsComplete)
            {
                buildProgress += Time.deltaTime;
                if (buildProgress >= definition.buildTime)
                {
                    IsComplete = true;
                    buildProgress = definition.buildTime;
                    RTSGameManager.Instance.OnBuildingCompleted(this);
                }

                UpdateConstructionVisual();
                return;
            }

            UpdateProduction();
            UpdateTowerAttack();
        }

        public bool Enqueue(UnitDefinition unit)
        {
            if (!IsComplete || !definition.canProduce || unit == null)
            {
                return false;
            }

            FactionState faction = RTSGameManager.Instance.GetFaction(team);
            if (!faction.CanAfford(unit.cost) || !faction.HasPopulationRoom(unit.population))
            {
                return false;
            }

            faction.resources.Spend(unit.cost);
            faction.population += unit.population;
            queue.Enqueue(new ProductionOrder { unit = unit, remaining = unit.trainTime });
            return true;
        }

        private void UpdateProduction()
        {
            if (queue.Count == 0)
            {
                return;
            }

            ProductionOrder order = queue.Peek();
            order.remaining -= Time.deltaTime;
            if (order.remaining <= 0f)
            {
                queue.Dequeue();
                Vector3 spawn = transform.position + transform.forward * 3.5f + Random.insideUnitSphere.Flatten() * 1.25f;
                RTSGameManager.Instance.SpawnUnit(order.unit.kind, team, spawn);
            }
        }

        private void UpdateTowerAttack()
        {
            if (!definition.isDefensive)
            {
                return;
            }

            attackTimer -= Time.deltaTime;
            Health enemy = RTSGameManager.Instance.FindNearestEnemyHealth(team, transform.position, definition.attackRange);
            if (enemy != null)
            {
                Vector3 look = enemy.transform.position - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 6f);
                }

                if (attackTimer <= 0f)
                {
                    attackTimer = definition.attackCooldown;
                    enemy.TakeDamage(definition.attackDamage);
                    RTSGameManager.Instance.SpawnProjectile(transform.position + Vector3.up * 2.5f, enemy.transform.position + Vector3.up, team);
                }
            }
        }

        private void UpdateConstructionVisual()
        {
            float percent = definition.buildTime <= 0f ? 1f : Mathf.Clamp01(buildProgress / definition.buildTime);
            Vector3 scale = fullScale;
            scale.y = Mathf.Lerp(0.2f, fullScale.y, percent);
            transform.localScale = scale;
        }
    }

    internal static class VectorExtensions
    {
        public static Vector3 Flatten(this Vector3 value)
        {
            value.y = 0f;
            return value;
        }
    }
}
