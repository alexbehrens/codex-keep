using UnityEngine;

namespace LowPolyRTS
{
    public sealed class Selectable : MonoBehaviour
    {
        public Team team;
        public string displayName;
        public UnitAgent unit;
        public BuildingAgent building;
        public float selectionRadius = 1f;

        private GameObject selectionRing;

        public bool IsPlayerOwned => team == Team.Player;

        public void Configure(Team owner, string label, float radius)
        {
            team = owner;
            displayName = label;
            selectionRadius = radius;
            unit = GetComponent<UnitAgent>();
            building = GetComponent<BuildingAgent>();
            CreateSelectionRing();
            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            if (selectionRing != null)
            {
                selectionRing.SetActive(selected);
            }
        }

        private void CreateSelectionRing()
        {
            selectionRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            selectionRing.name = "Selection Ring";
            selectionRing.transform.SetParent(transform, false);
            selectionRing.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            selectionRing.transform.localScale = new Vector3(selectionRadius * 1.7f, 0.025f, selectionRadius * 1.7f);
            Destroy(selectionRing.GetComponent<Collider>());

            var renderer = selectionRing.GetComponent<Renderer>();
            renderer.sharedMaterial = RTSGameManager.Instance.Materials.selection;
        }
    }
}
