using UnityEngine;

namespace LowPolyRTS
{
    public sealed class UnitAgent : MonoBehaviour
    {
        private enum OrderMode
        {
            Idle,
            Move,
            Gather,
            ReturnResources,
            Attack,
            Repair
        }

        public Team team;
        public UnitDefinition definition;
        public Health health;

        private OrderMode mode;
        private Vector3 destination;
        private ResourceNode gatherTarget;
        private Health attackTarget;
        private Health repairTarget;
        private float attackTimer;
        private float gatherTimer;
        private float repairTimer;
        private int carriedAmount;
        private ResourceKind carriedKind;

        private const int CarryCapacity = 20;
        private const float GatherInterval = 1.1f;
        private const float RepairInterval = 0.9f;

        public bool IsWorker => definition != null && definition.kind == UnitKind.Worker;
        public bool IsCombatUnit => definition != null && definition.kind != UnitKind.Worker;
        public bool HasCargo => carriedAmount > 0;

        public void Configure(UnitDefinition unitDefinition, Team owner)
        {
            definition = unitDefinition;
            team = owner;
            health = GetComponent<Health>();
            health.Configure(definition.maxHealth);
        }

        private void Update()
        {
            if (health == null || health.IsDead || RTSGameManager.Instance.IsGameOver)
            {
                return;
            }

            attackTimer -= Time.deltaTime;
            gatherTimer -= Time.deltaTime;
            repairTimer -= Time.deltaTime;

            if (mode == OrderMode.Move)
            {
                MoveTowards(destination, 0.15f);
            }
            else if (mode == OrderMode.Gather)
            {
                UpdateGathering();
            }
            else if (mode == OrderMode.ReturnResources)
            {
                UpdateReturnResources();
            }
            else if (mode == OrderMode.Attack)
            {
                UpdateAttack();
            }
            else if (mode == OrderMode.Repair)
            {
                UpdateRepair();
            }
            else
            {
                AutoAcquireNearbyEnemy();
            }
        }

        public void MoveTo(Vector3 point)
        {
            mode = OrderMode.Move;
            destination = RTSGameManager.Instance.ClampToMap(point);
            gatherTarget = null;
            attackTarget = null;
            repairTarget = null;
        }

        public void Gather(ResourceNode node)
        {
            if (!definition.canGather || node == null || node.IsDepleted)
            {
                return;
            }

            mode = OrderMode.Gather;
            gatherTarget = node;
            attackTarget = null;
            repairTarget = null;
        }

        public void Attack(Health target)
        {
            if (target == null || target.IsDead || target.GetComponent<Selectable>()?.team == team)
            {
                return;
            }

            mode = OrderMode.Attack;
            attackTarget = target;
            gatherTarget = null;
            repairTarget = null;
        }

        public void Repair(Health target)
        {
            Selectable selectable = target != null ? target.GetComponent<Selectable>() : null;
            if (!definition.canBuild || target == null || target.IsDead || selectable == null || selectable.team != team || selectable.building == null)
            {
                return;
            }

            mode = OrderMode.Repair;
            repairTarget = target;
            attackTarget = null;
            gatherTarget = null;
        }

        private void UpdateGathering()
        {
            if (gatherTarget == null || gatherTarget.IsDepleted)
            {
                mode = OrderMode.Idle;
                return;
            }

            float stopDistance = 1.5f;
            if (!MoveTowards(gatherTarget.transform.position, stopDistance))
            {
                return;
            }

            if (gatherTimer <= 0f)
            {
                gatherTimer = GatherInterval;
                int amount = gatherTarget.Harvest(CarryCapacity - carriedAmount);
                carriedAmount += amount;
                carriedKind = gatherTarget.kind;

                if (carriedAmount >= CarryCapacity || gatherTarget.IsDepleted)
                {
                    mode = OrderMode.ReturnResources;
                }
            }
        }

        private void UpdateReturnResources()
        {
            BuildingAgent dropoff = RTSGameManager.Instance.FindNearestDropoff(team, transform.position);
            if (dropoff == null)
            {
                mode = OrderMode.Idle;
                return;
            }

            if (!MoveTowards(dropoff.transform.position, 2.2f))
            {
                return;
            }

            RTSGameManager.Instance.Deposit(team, carriedKind, carriedAmount);
            carriedAmount = 0;

            if (gatherTarget != null && !gatherTarget.IsDepleted)
            {
                mode = OrderMode.Gather;
            }
            else
            {
                mode = OrderMode.Idle;
            }
        }

        private void UpdateAttack()
        {
            if (attackTarget == null || attackTarget.IsDead)
            {
                mode = OrderMode.Idle;
                return;
            }

            float distance = Vector3.Distance(transform.position, attackTarget.transform.position);
            if (distance > definition.attackRange)
            {
                MoveTowards(attackTarget.transform.position, definition.attackRange * 0.85f);
                return;
            }

            Face(attackTarget.transform.position);
            if (attackTimer <= 0f)
            {
                attackTimer = definition.attackCooldown;
                attackTarget.TakeDamage(definition.attackDamage);
            }
        }

        private void UpdateRepair()
        {
            if (repairTarget == null || repairTarget.IsDead || repairTarget.currentHealth >= repairTarget.maxHealth)
            {
                mode = OrderMode.Idle;
                return;
            }

            if (!MoveTowards(repairTarget.transform.position, 2.1f))
            {
                return;
            }

            Face(repairTarget.transform.position);
            if (repairTimer <= 0f)
            {
                repairTimer = RepairInterval;
                repairTarget.Heal(7f);
            }
        }

        private void AutoAcquireNearbyEnemy()
        {
            Health enemy = RTSGameManager.Instance.FindNearestEnemyHealth(team, transform.position, definition.attackRange + 2.5f);
            if (enemy != null)
            {
                Attack(enemy);
            }
        }

        private bool MoveTowards(Vector3 point, float stopDistance)
        {
            point.y = transform.position.y;
            Vector3 delta = point - transform.position;
            if (delta.magnitude <= stopDistance)
            {
                return true;
            }

            Vector3 direction = delta.normalized;
            Vector3 separation = RTSGameManager.Instance.GetSeparation(this);
            Vector3 next = transform.position + (direction + separation).normalized * definition.moveSpeed * Time.deltaTime;
            transform.position = RTSGameManager.Instance.ClampToMap(next);
            Face(point);
            return false;
        }

        private void Face(Vector3 point)
        {
            Vector3 look = point - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 12f);
            }
        }
    }
}
