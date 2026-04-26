using System.Collections.Generic;
using UnityEngine;

namespace LowPolyRTS
{
    public sealed class SkirmishAi : MonoBehaviour
    {
        private float thinkTimer = 2f;
        private float attackTimer = 65f;
        private readonly List<UnitAgent> attackGroup = new List<UnitAgent>();

        private void Update()
        {
            if (RTSGameManager.Instance.IsGameOver)
            {
                return;
            }

            thinkTimer -= Time.deltaTime;
            attackTimer -= Time.deltaTime;

            if (thinkTimer <= 0f)
            {
                thinkTimer = 2.5f;
                GatherWithIdleWorkers();
                BuildEconomy();
                TrainArmy();
            }

            if (attackTimer <= 0f)
            {
                attackTimer = 55f;
                SendAttackWave();
            }
        }

        private void GatherWithIdleWorkers()
        {
            for (int i = 0; i < RTSGameManager.Instance.Units.Count; i++)
            {
                UnitAgent unit = RTSGameManager.Instance.Units[i];
                if (unit == null || unit.team != Team.Enemy || !unit.IsWorker || unit.HasCargo)
                {
                    continue;
                }

                ResourceNode nearest = FindNearestResource(unit.transform.position);
                if (nearest != null)
                {
                    unit.Gather(nearest);
                }
            }
        }

        private void BuildEconomy()
        {
            FactionState faction = RTSGameManager.Instance.GetFaction(Team.Enemy);
            BuildingAgent townHall = RTSGameManager.Instance.FindTownHall(Team.Enemy);
            if (townHall == null)
            {
                return;
            }

            int houses = CountBuildings(BuildingKind.House);
            int barracks = CountBuildings(BuildingKind.Barracks);
            int towers = CountBuildings(BuildingKind.Tower);

            TryBuildIfNeeded(BuildingKind.House, houses < 3 && faction.populationCap - faction.population < 4, townHall.transform.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(5f, 12f)));
            TryBuildIfNeeded(BuildingKind.Barracks, barracks < 2, townHall.transform.position + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-12f, -7f)));
            TryBuildIfNeeded(BuildingKind.Tower, towers < 2, townHall.transform.position + new Vector3(Random.Range(-11f, 11f), 0f, Random.Range(-3f, 6f)));
        }

        private void TryBuildIfNeeded(BuildingKind kind, bool needed, Vector3 point)
        {
            if (!needed)
            {
                return;
            }

            BuildingDefinition definition = RTSGameManager.Instance.GetBuildingDefinition(kind);
            FactionState faction = RTSGameManager.Instance.GetFaction(Team.Enemy);
            point = RTSGameManager.Instance.ClampToMap(point);
            if (faction.CanAfford(definition.cost) && RTSGameManager.Instance.CanPlaceBuilding(definition, point))
            {
                faction.resources.Spend(definition.cost);
                RTSGameManager.Instance.SpawnBuilding(kind, Team.Enemy, point, false);
            }
        }

        private void TrainArmy()
        {
            FactionState faction = RTSGameManager.Instance.GetFaction(Team.Enemy);
            for (int i = 0; i < RTSGameManager.Instance.Buildings.Count; i++)
            {
                BuildingAgent building = RTSGameManager.Instance.Buildings[i];
                if (building == null || building.team != Team.Enemy || !building.IsComplete || building.QueueCount > 0)
                {
                    continue;
                }

                if (building.definition.kind == BuildingKind.TownHall && CountUnits(UnitKind.Worker) < 8)
                {
                    building.Enqueue(RTSGameManager.Instance.GetUnitDefinition(UnitKind.Worker));
                }
                else if (building.definition.kind == BuildingKind.Barracks && faction.population < faction.populationCap)
                {
                    UnitKind choice = Random.value > 0.45f ? UnitKind.Swordsman : UnitKind.Archer;
                    building.Enqueue(RTSGameManager.Instance.GetUnitDefinition(choice));
                }
            }
        }

        private void SendAttackWave()
        {
            BuildingAgent target = RTSGameManager.Instance.FindTownHall(Team.Player);
            if (target == null)
            {
                return;
            }

            attackGroup.Clear();
            for (int i = 0; i < RTSGameManager.Instance.Units.Count; i++)
            {
                UnitAgent unit = RTSGameManager.Instance.Units[i];
                if (unit != null && unit.team == Team.Enemy && unit.IsCombatUnit)
                {
                    attackGroup.Add(unit);
                }
            }

            if (attackGroup.Count < 3)
            {
                return;
            }

            for (int i = 0; i < attackGroup.Count; i++)
            {
                attackGroup[i].Attack(target.health);
            }
        }

        private int CountUnits(UnitKind kind)
        {
            int count = 0;
            for (int i = 0; i < RTSGameManager.Instance.Units.Count; i++)
            {
                UnitAgent unit = RTSGameManager.Instance.Units[i];
                if (unit != null && unit.team == Team.Enemy && unit.definition.kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        private int CountBuildings(BuildingKind kind)
        {
            int count = 0;
            for (int i = 0; i < RTSGameManager.Instance.Buildings.Count; i++)
            {
                BuildingAgent building = RTSGameManager.Instance.Buildings[i];
                if (building != null && building.team == Team.Enemy && building.definition.kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        private ResourceNode FindNearestResource(Vector3 point)
        {
            ResourceNode best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < RTSGameManager.Instance.Resources.Count; i++)
            {
                ResourceNode resource = RTSGameManager.Instance.Resources[i];
                if (resource == null || resource.IsDepleted)
                {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(point - resource.transform.position);
                if (distance < bestDistance)
                {
                    best = resource;
                    bestDistance = distance;
                }
            }

            return best;
        }
    }
}
