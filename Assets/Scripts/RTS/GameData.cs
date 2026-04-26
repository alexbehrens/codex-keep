using System;
using UnityEngine;

namespace LowPolyRTS
{
    public enum Team
    {
        Player,
        Enemy
    }

    public enum ResourceKind
    {
        Wood,
        Gold
    }

    public enum UnitKind
    {
        Worker,
        Swordsman,
        Archer
    }

    public enum BuildingKind
    {
        TownHall,
        House,
        Barracks,
        Tower
    }

    [Serializable]
    public class ResourceWallet
    {
        public int wood;
        public int gold;

        public ResourceWallet()
        {
        }

        public ResourceWallet(int wood, int gold)
        {
            this.wood = wood;
            this.gold = gold;
        }

        public bool CanAfford(ResourceWallet cost)
        {
            return wood >= cost.wood && gold >= cost.gold;
        }

        public void Add(ResourceKind kind, int amount)
        {
            if (kind == ResourceKind.Wood)
            {
                wood += amount;
            }
            else
            {
                gold += amount;
            }
        }

        public void Spend(ResourceWallet cost)
        {
            wood -= cost.wood;
            gold -= cost.gold;
        }
    }

    public sealed class UnitDefinition : ScriptableObject
    {
        public UnitKind kind;
        public string displayName;
        public ResourceWallet cost = new ResourceWallet();
        public int population = 1;
        public float maxHealth = 50f;
        public float moveSpeed = 6f;
        public float attackRange = 1.4f;
        public float attackDamage = 5f;
        public float attackCooldown = 1.2f;
        public float trainTime = 6f;
        public bool canGather;
        public bool canBuild;
    }

    public sealed class BuildingDefinition : ScriptableObject
    {
        public BuildingKind kind;
        public string displayName;
        public ResourceWallet cost = new ResourceWallet();
        public int populationProvided;
        public float maxHealth = 250f;
        public float buildTime = 8f;
        public bool isDropoff;
        public bool canProduce;
        public bool isDefensive;
        public float attackRange = 0f;
        public float attackDamage = 0f;
        public float attackCooldown = 1f;
        public Vector2 footprint = new Vector2(3f, 3f);
    }

    public sealed class FactionState
    {
        public Team team;
        public ResourceWallet resources = new ResourceWallet();
        public int population;
        public int populationCap;

        public FactionState(Team team, int wood, int gold, int populationCap)
        {
            this.team = team;
            resources = new ResourceWallet(wood, gold);
            this.populationCap = populationCap;
        }

        public bool CanAfford(ResourceWallet cost)
        {
            return resources.CanAfford(cost);
        }

        public bool HasPopulationRoom(int amount)
        {
            return population + amount <= populationCap;
        }
    }
}
