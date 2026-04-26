using System.Collections.Generic;
using UnityEngine;

namespace LowPolyRTS
{
    public sealed class RTSGameManager : MonoBehaviour
    {
        public sealed class MaterialSet
        {
            public Material grass;
            public Material player;
            public Material enemy;
            public Material wood;
            public Material gold;
            public Material stone;
            public Material roof;
            public Material selection;
            public Material ghostValid;
            public Material ghostInvalid;
            public Material projectile;
        }

        public static RTSGameManager Instance { get; private set; }

        public readonly List<UnitAgent> Units = new List<UnitAgent>();
        public readonly List<BuildingAgent> Buildings = new List<BuildingAgent>();
        public readonly List<ResourceNode> Resources = new List<ResourceNode>();
        public readonly List<Selectable> Selected = new List<Selectable>();

        public MaterialSet Materials { get; private set; }
        public bool IsGameOver { get; private set; }
        public string GameOverText { get; private set; }

        private readonly Dictionary<UnitKind, UnitDefinition> unitDefinitions = new Dictionary<UnitKind, UnitDefinition>();
        private readonly Dictionary<BuildingKind, BuildingDefinition> buildingDefinitions = new Dictionary<BuildingKind, BuildingDefinition>();
        private FactionState playerFaction;
        private FactionState enemyFaction;
        private RTSHud hud;
        private BuildingKind? pendingBuilding;
        private GameObject placementGhost;

        private const float MapHalfSize = 42f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null)
            {
                return;
            }

            var root = new GameObject("Low-Poly Medieval RTS");
            root.AddComponent<RTSGameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            CreateGame();
        }

        private void Update()
        {
            if (pendingBuilding.HasValue)
            {
                UpdatePlacementGhost();
            }
        }

        public FactionState GetFaction(Team team)
        {
            return team == Team.Player ? playerFaction : enemyFaction;
        }

        public UnitDefinition GetUnitDefinition(UnitKind kind)
        {
            return unitDefinitions[kind];
        }

        public BuildingDefinition GetBuildingDefinition(BuildingKind kind)
        {
            return buildingDefinitions[kind];
        }

        public void BeginBuildingPlacement(BuildingKind kind)
        {
            pendingBuilding = kind;
            EnsurePlacementGhost(kind);
        }

        public void CancelPlacement()
        {
            pendingBuilding = null;
            if (placementGhost != null)
            {
                Destroy(placementGhost);
            }
        }

        public bool TryPlacePendingBuilding(Vector3 point)
        {
            if (!pendingBuilding.HasValue || !CanPlayerBuildSelected())
            {
                return false;
            }

            BuildingDefinition definition = buildingDefinitions[pendingBuilding.Value];
            if (!CanPlaceBuilding(definition, point))
            {
                return false;
            }

            if (!playerFaction.CanAfford(definition.cost))
            {
                return false;
            }

            playerFaction.resources.Spend(definition.cost);
            SpawnBuilding(definition.kind, Team.Player, point, false);
            CancelPlacement();
            return true;
        }

        public bool HasPendingBuilding()
        {
            return pendingBuilding.HasValue;
        }

        public void SetSelection(IEnumerable<Selectable> selection)
        {
            foreach (Selectable selectable in Selected)
            {
                if (selectable != null)
                {
                    selectable.SetSelected(false);
                }
            }

            Selected.Clear();
            foreach (Selectable selectable in selection)
            {
                if (selectable != null)
                {
                    Selected.Add(selectable);
                    selectable.SetSelected(true);
                }
            }

            hud?.RefreshCommands();
        }

        public void ClearSelection()
        {
            SetSelection(System.Array.Empty<Selectable>());
        }

        public void Deposit(Team team, ResourceKind kind, int amount)
        {
            GetFaction(team).resources.Add(kind, amount);
        }

        public Vector3 ClampToMap(Vector3 point)
        {
            point.x = Mathf.Clamp(point.x, -MapHalfSize + 1f, MapHalfSize - 1f);
            point.z = Mathf.Clamp(point.z, -MapHalfSize + 1f, MapHalfSize - 1f);
            point.y = 0f;
            return point;
        }

        public Vector3 GetSeparation(UnitAgent unit)
        {
            Vector3 push = Vector3.zero;
            for (int i = 0; i < Units.Count; i++)
            {
                UnitAgent other = Units[i];
                if (other == null || other == unit)
                {
                    continue;
                }

                Vector3 delta = unit.transform.position - other.transform.position;
                delta.y = 0f;
                float distance = delta.magnitude;
                if (distance > 0.01f && distance < 1.15f)
                {
                    push += delta.normalized * (1.15f - distance);
                }
            }

            return push * 0.9f;
        }

        public BuildingAgent FindNearestDropoff(Team team, Vector3 point)
        {
            BuildingAgent best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < Buildings.Count; i++)
            {
                BuildingAgent building = Buildings[i];
                if (building == null || building.team != team || !building.IsDropoff)
                {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(point - building.transform.position);
                if (distance < bestDistance)
                {
                    best = building;
                    bestDistance = distance;
                }
            }

            return best;
        }

        public Health FindNearestEnemyHealth(Team team, Vector3 point, float range)
        {
            Health best = null;
            float maxDistance = range * range;

            for (int i = 0; i < Units.Count; i++)
            {
                UnitAgent unit = Units[i];
                if (unit == null || unit.team == team || unit.health == null || unit.health.IsDead)
                {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(point - unit.transform.position);
                if (distance < maxDistance)
                {
                    best = unit.health;
                    maxDistance = distance;
                }
            }

            for (int i = 0; i < Buildings.Count; i++)
            {
                BuildingAgent building = Buildings[i];
                if (building == null || building.team == team || building.health == null || building.health.IsDead)
                {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(point - building.transform.position);
                if (distance < maxDistance)
                {
                    best = building.health;
                    maxDistance = distance;
                }
            }

            return best;
        }

        public BuildingAgent FindTownHall(Team team)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                BuildingAgent building = Buildings[i];
                if (building != null && building.team == team && building.definition.kind == BuildingKind.TownHall && !building.health.IsDead)
                {
                    return building;
                }
            }

            return null;
        }

        public UnitAgent SpawnUnit(UnitKind kind, Team team, Vector3 point)
        {
            UnitDefinition definition = unitDefinitions[kind];
            GameObject body = GameObject.CreatePrimitive(kind == UnitKind.Archer ? PrimitiveType.Capsule : PrimitiveType.Cylinder);
            body.name = team + " " + definition.displayName;
            body.transform.position = ClampToMap(point);
            body.transform.localScale = UnitScale(kind);
            body.GetComponent<Renderer>().sharedMaterial = team == Team.Player ? Materials.player : Materials.enemy;

            var health = body.AddComponent<Health>();
            var unit = body.AddComponent<UnitAgent>();
            unit.Configure(definition, team);

            var selectable = body.AddComponent<Selectable>();
            selectable.Configure(team, definition.displayName, 0.9f);

            health.Died += OnHealthDied;
            Units.Add(unit);
            AddUnitDecoration(body, kind, team);
            return unit;
        }

        public BuildingAgent SpawnBuilding(BuildingKind kind, Team team, Vector3 point, bool complete)
        {
            BuildingDefinition definition = buildingDefinitions[kind];
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = team + " " + definition.displayName;
            body.transform.position = ClampToMap(point);
            body.transform.localScale = new Vector3(definition.footprint.x, BuildingHeight(kind), definition.footprint.y);
            body.GetComponent<Renderer>().sharedMaterial = BuildingMaterial(kind, team);

            var health = body.AddComponent<Health>();
            var building = body.AddComponent<BuildingAgent>();
            building.Configure(definition, team, complete);

            var selectable = body.AddComponent<Selectable>();
            selectable.Configure(team, definition.displayName, Mathf.Max(definition.footprint.x, definition.footprint.y) * 0.7f);

            health.Died += OnHealthDied;
            Buildings.Add(building);
            AddBuildingDecoration(body, kind, team);

            if (complete)
            {
                OnBuildingCompleted(building);
            }

            return building;
        }

        public void OnBuildingCompleted(BuildingAgent building)
        {
            if (building.definition.populationProvided > 0)
            {
                GetFaction(building.team).populationCap += building.definition.populationProvided;
            }
        }

        public bool TrainSelected(UnitKind kind)
        {
            UnitDefinition unit = unitDefinitions[kind];
            foreach (Selectable selectable in Selected)
            {
                BuildingAgent building = selectable != null ? selectable.building : null;
                if (building == null)
                {
                    continue;
                }

                if (building.definition.kind == BuildingKind.TownHall && kind == UnitKind.Worker)
                {
                    return building.Enqueue(unit);
                }

                if (building.definition.kind == BuildingKind.Barracks && (kind == UnitKind.Swordsman || kind == UnitKind.Archer))
                {
                    return building.Enqueue(unit);
                }
            }

            return false;
        }

        public bool CanPlayerBuildSelected()
        {
            foreach (Selectable selectable in Selected)
            {
                if (selectable != null && selectable.unit != null && selectable.unit.IsWorker && selectable.IsPlayerOwned)
                {
                    return true;
                }
            }

            return false;
        }

        public bool CanPlaceBuilding(BuildingDefinition definition, Vector3 point)
        {
            point = ClampToMap(point);
            if (Mathf.Abs(point.x) > MapHalfSize - 5f || Mathf.Abs(point.z) > MapHalfSize - 5f)
            {
                return false;
            }

            float radius = Mathf.Max(definition.footprint.x, definition.footprint.y) * 0.75f;
            Collider[] hits = Physics.OverlapSphere(point, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].GetComponent<ResourceNode>() != null || hits[i].GetComponent<BuildingAgent>() != null)
                {
                    return false;
                }
            }

            return true;
        }

        public void SpawnProjectile(Vector3 from, Vector3 to, Team team)
        {
            var projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectile.name = "Projectile";
            projectile.transform.position = from;
            projectile.transform.localScale = Vector3.one * 0.25f;
            projectile.GetComponent<Renderer>().sharedMaterial = Materials.projectile;
            Destroy(projectile.GetComponent<Collider>());
            projectile.AddComponent<ProjectileVisual>().Launch(to);
        }

        private void CreateGame()
        {
            Materials = CreateMaterials();
            CreateDefinitions();
            playerFaction = new FactionState(Team.Player, 280, 160, 8);
            enemyFaction = new FactionState(Team.Enemy, 360, 220, 12);

            CreateWorld();
            SpawnStartingBase(Team.Player, new Vector3(-24f, 0f, -18f));
            SpawnStartingBase(Team.Enemy, new Vector3(24f, 0f, 18f));

            gameObject.AddComponent<PlayerInputController>();
            gameObject.AddComponent<RTSCameraController>();
            gameObject.AddComponent<SkirmishAi>();
            hud = gameObject.AddComponent<RTSHud>();
        }

        private void CreateDefinitions()
        {
            unitDefinitions[UnitKind.Worker] = ScriptableObject.CreateInstance<UnitDefinition>();
            unitDefinitions[UnitKind.Worker].kind = UnitKind.Worker;
            unitDefinitions[UnitKind.Worker].displayName = "Worker";
            unitDefinitions[UnitKind.Worker].cost = new ResourceWallet(50, 0);
            unitDefinitions[UnitKind.Worker].maxHealth = 45f;
            unitDefinitions[UnitKind.Worker].moveSpeed = 6.2f;
            unitDefinitions[UnitKind.Worker].attackDamage = 4f;
            unitDefinitions[UnitKind.Worker].attackRange = 1.25f;
            unitDefinitions[UnitKind.Worker].trainTime = 5f;
            unitDefinitions[UnitKind.Worker].canGather = true;
            unitDefinitions[UnitKind.Worker].canBuild = true;

            unitDefinitions[UnitKind.Swordsman] = ScriptableObject.CreateInstance<UnitDefinition>();
            unitDefinitions[UnitKind.Swordsman].kind = UnitKind.Swordsman;
            unitDefinitions[UnitKind.Swordsman].displayName = "Swordsman";
            unitDefinitions[UnitKind.Swordsman].cost = new ResourceWallet(30, 45);
            unitDefinitions[UnitKind.Swordsman].maxHealth = 80f;
            unitDefinitions[UnitKind.Swordsman].moveSpeed = 5.2f;
            unitDefinitions[UnitKind.Swordsman].attackDamage = 11f;
            unitDefinitions[UnitKind.Swordsman].attackRange = 1.45f;
            unitDefinitions[UnitKind.Swordsman].trainTime = 7f;

            unitDefinitions[UnitKind.Archer] = ScriptableObject.CreateInstance<UnitDefinition>();
            unitDefinitions[UnitKind.Archer].kind = UnitKind.Archer;
            unitDefinitions[UnitKind.Archer].displayName = "Archer";
            unitDefinitions[UnitKind.Archer].cost = new ResourceWallet(35, 60);
            unitDefinitions[UnitKind.Archer].maxHealth = 55f;
            unitDefinitions[UnitKind.Archer].moveSpeed = 5.5f;
            unitDefinitions[UnitKind.Archer].attackDamage = 8f;
            unitDefinitions[UnitKind.Archer].attackRange = 7f;
            unitDefinitions[UnitKind.Archer].attackCooldown = 1.6f;
            unitDefinitions[UnitKind.Archer].trainTime = 8f;

            AddBuildingDefinition(BuildingKind.TownHall, "Town Hall", 0, 0, 0, 700f, 1f, true, true, false, 0f, 0f, new Vector2(5f, 5f));
            AddBuildingDefinition(BuildingKind.House, "House", 70, 0, 5, 180f, 6f, false, false, false, 0f, 0f, new Vector2(2.5f, 2.5f));
            AddBuildingDefinition(BuildingKind.Barracks, "Barracks", 150, 90, 0, 360f, 10f, false, true, false, 0f, 0f, new Vector2(4f, 4f));
            AddBuildingDefinition(BuildingKind.Tower, "Tower", 120, 80, 0, 280f, 8f, false, false, true, 9f, 13f, new Vector2(2.4f, 2.4f));
        }

        private void AddBuildingDefinition(BuildingKind kind, string name, int wood, int gold, int pop, float health, float buildTime, bool dropoff, bool produce, bool defensive, float range, float damage, Vector2 footprint)
        {
            BuildingDefinition definition = ScriptableObject.CreateInstance<BuildingDefinition>();
            definition.kind = kind;
            definition.displayName = name;
            definition.cost = new ResourceWallet(wood, gold);
            definition.populationProvided = pop;
            definition.maxHealth = health;
            definition.buildTime = buildTime;
            definition.isDropoff = dropoff;
            definition.canProduce = produce;
            definition.isDefensive = defensive;
            definition.attackRange = range;
            definition.attackDamage = damage;
            definition.attackCooldown = 1.1f;
            definition.footprint = footprint;
            buildingDefinitions[kind] = definition;
        }

        private void CreateWorld()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                camera = cameraObject.AddComponent<Camera>();
                camera.tag = "MainCamera";
                cameraObject.AddComponent<AudioListener>();
            }

            camera.transform.position = new Vector3(0f, 34f, -32f);
            camera.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
            camera.fieldOfView = 48f;

            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Low-Poly Grassland";
            ground.transform.position = new Vector3(0f, -0.08f, 0f);
            ground.transform.localScale = new Vector3(MapHalfSize * 2f, 0.12f, MapHalfSize * 2f);
            ground.GetComponent<Renderer>().sharedMaterial = Materials.grass;

            for (int i = 0; i < 18; i++)
            {
                float angle = i * Mathf.PI * 2f / 18f;
                SpawnResource(ResourceKind.Wood, new Vector3(Mathf.Cos(angle) * 28f + Random.Range(-5f, 5f), 0f, Mathf.Sin(angle) * 28f + Random.Range(-5f, 5f)), 500);
            }

            for (int i = 0; i < 9; i++)
            {
                SpawnResource(ResourceKind.Gold, new Vector3(Random.Range(-28f, 28f), 0f, Random.Range(-28f, 28f)), 450);
            }
        }

        private void SpawnStartingBase(Team team, Vector3 origin)
        {
            SpawnBuilding(BuildingKind.TownHall, team, origin, true);
            SpawnBuilding(BuildingKind.House, team, origin + new Vector3(6f, 0f, -2f), true);

            for (int i = 0; i < 4; i++)
            {
                SpawnUnit(UnitKind.Worker, team, origin + new Vector3(-3f + i * 1.5f, 0f, -5f));
                GetFaction(team).population += 1;
            }
        }

        private ResourceNode SpawnResource(ResourceKind kind, Vector3 point, int amount)
        {
            GameObject node = GameObject.CreatePrimitive(kind == ResourceKind.Wood ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
            node.name = kind == ResourceKind.Wood ? "Tree" : "Gold Rock";
            node.transform.position = ClampToMap(point);
            node.transform.localScale = kind == ResourceKind.Wood ? new Vector3(1.2f, 2.8f, 1.2f) : new Vector3(1.7f, 1f, 1.7f);
            node.GetComponent<Renderer>().sharedMaterial = kind == ResourceKind.Wood ? Materials.wood : Materials.gold;

            if (kind == ResourceKind.Wood)
            {
                GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                canopy.name = "Canopy";
                canopy.transform.SetParent(node.transform, false);
                canopy.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                canopy.transform.localScale = new Vector3(1.9f, 0.9f, 1.9f);
                canopy.GetComponent<Renderer>().sharedMaterial = Materials.grass;
                Destroy(canopy.GetComponent<Collider>());
            }

            ResourceNode resource = node.AddComponent<ResourceNode>();
            resource.Configure(kind, amount);
            Resources.Add(resource);
            return resource;
        }

        private void AddUnitDecoration(GameObject body, UnitKind kind, Team team)
        {
            if (kind == UnitKind.Worker)
            {
                AddChildPrimitive(body, PrimitiveType.Cube, "Tool", new Vector3(0.45f, 0.15f, 0.35f), new Vector3(0.25f, 0.55f, 0.1f), Materials.wood);
            }
            else if (kind == UnitKind.Swordsman)
            {
                AddChildPrimitive(body, PrimitiveType.Cube, "Sword", new Vector3(0.55f, 0.35f, 0.25f), new Vector3(0.12f, 0.7f, 0.12f), Materials.stone);
            }
            else
            {
                AddChildPrimitive(body, PrimitiveType.Cube, "Bow", new Vector3(0.5f, 0.45f, 0.1f), new Vector3(0.1f, 0.75f, 0.1f), Materials.wood);
            }
        }

        private void AddBuildingDecoration(GameObject body, BuildingKind kind, Team team)
        {
            if (kind == BuildingKind.TownHall || kind == BuildingKind.Barracks || kind == BuildingKind.House)
            {
                AddChildPrimitive(body, PrimitiveType.Cube, "Roof", new Vector3(0f, 0.72f, 0f), new Vector3(1.12f, 0.28f, 1.12f), Materials.roof);
            }
            else if (kind == BuildingKind.Tower)
            {
                AddChildPrimitive(body, PrimitiveType.Cylinder, "Tower Top", new Vector3(0f, 0.72f, 0f), new Vector3(1.15f, 0.25f, 1.15f), team == Team.Player ? Materials.player : Materials.enemy);
            }
        }

        private void AddChildPrimitive(GameObject parent, PrimitiveType primitive, string name, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject child = GameObject.CreatePrimitive(primitive);
            child.name = name;
            child.transform.SetParent(parent.transform, false);
            child.transform.localPosition = localPosition;
            child.transform.localScale = localScale;
            child.GetComponent<Renderer>().sharedMaterial = material;
            Destroy(child.GetComponent<Collider>());
        }

        private MaterialSet CreateMaterials()
        {
            return new MaterialSet
            {
                grass = Material("Grass", new Color(0.32f, 0.56f, 0.30f)),
                player = Material("Player Blue", new Color(0.18f, 0.42f, 0.86f)),
                enemy = Material("Enemy Red", new Color(0.78f, 0.18f, 0.16f)),
                wood = Material("Wood", new Color(0.42f, 0.25f, 0.12f)),
                gold = Material("Gold", new Color(0.95f, 0.72f, 0.18f)),
                stone = Material("Stone", new Color(0.58f, 0.58f, 0.55f)),
                roof = Material("Roof", new Color(0.55f, 0.16f, 0.13f)),
                selection = Material("Selection", new Color(0.2f, 0.95f, 0.35f, 0.75f)),
                ghostValid = Material("Valid Placement", new Color(0.25f, 0.95f, 0.45f, 0.45f)),
                ghostInvalid = Material("Invalid Placement", new Color(1f, 0.2f, 0.15f, 0.45f)),
                projectile = Material("Projectile", new Color(0.95f, 0.9f, 0.72f))
            };
        }

        private Material Material(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            material.name = name;
            material.color = color;
            return material;
        }

        private Material BuildingMaterial(BuildingKind kind, Team team)
        {
            if (kind == BuildingKind.Tower)
            {
                return Materials.stone;
            }

            return team == Team.Player ? Materials.player : Materials.enemy;
        }

        private Vector3 UnitScale(UnitKind kind)
        {
            if (kind == UnitKind.Worker)
            {
                return new Vector3(0.75f, 1.1f, 0.75f);
            }

            if (kind == UnitKind.Archer)
            {
                return new Vector3(0.72f, 1.35f, 0.72f);
            }

            return new Vector3(0.85f, 1.35f, 0.85f);
        }

        private float BuildingHeight(BuildingKind kind)
        {
            if (kind == BuildingKind.TownHall)
            {
                return 3f;
            }

            if (kind == BuildingKind.Tower)
            {
                return 4.8f;
            }

            return 2.2f;
        }

        private void EnsurePlacementGhost(BuildingKind kind)
        {
            if (placementGhost != null)
            {
                Destroy(placementGhost);
            }

            BuildingDefinition definition = buildingDefinitions[kind];
            placementGhost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            placementGhost.name = "Placement Ghost";
            placementGhost.transform.localScale = new Vector3(definition.footprint.x, 0.25f, definition.footprint.y);
            Destroy(placementGhost.GetComponent<Collider>());
        }

        private void UpdatePlacementGhost()
        {
            if (placementGhost == null || Camera.main == null)
            {
                return;
            }

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 250f))
            {
                Vector3 point = ClampToMap(hit.point);
                placementGhost.transform.position = point + Vector3.up * 0.12f;
                bool valid = CanPlaceBuilding(buildingDefinitions[pendingBuilding.Value], point) && playerFaction.CanAfford(buildingDefinitions[pendingBuilding.Value].cost) && CanPlayerBuildSelected();
                placementGhost.GetComponent<Renderer>().sharedMaterial = valid ? Materials.ghostValid : Materials.ghostInvalid;
            }
        }

        private void OnHealthDied(Health dead)
        {
            UnitAgent unit = dead.GetComponent<UnitAgent>();
            if (unit != null)
            {
                Units.Remove(unit);
                GetFaction(unit.team).population = Mathf.Max(0, GetFaction(unit.team).population - unit.definition.population);
            }

            BuildingAgent building = dead.GetComponent<BuildingAgent>();
            if (building != null)
            {
                Buildings.Remove(building);
                if (building.definition.populationProvided > 0 && building.IsComplete)
                {
                    GetFaction(building.team).populationCap = Mathf.Max(0, GetFaction(building.team).populationCap - building.definition.populationProvided);
                }

                if (building.definition.kind == BuildingKind.TownHall)
                {
                    EndGame(building.team == Team.Enemy ? "Victory! The enemy Town Hall has fallen." : "Defeat. Your Town Hall was destroyed.");
                }
            }

            Selectable selectable = dead.GetComponent<Selectable>();
            if (selectable != null)
            {
                Selected.Remove(selectable);
            }

            Destroy(dead.gameObject);
        }

        private void EndGame(string message)
        {
            IsGameOver = true;
            GameOverText = message;
            hud?.ShowGameOver(message);
        }
    }
}
