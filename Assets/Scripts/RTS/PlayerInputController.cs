using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LowPolyRTS
{
    public sealed class PlayerInputController : MonoBehaviour
    {
        private readonly List<Selectable> selectionBuffer = new List<Selectable>();
        private Vector2 dragStart;
        private bool dragging;
        private const float DragThreshold = 8f;

        private void Update()
        {
            if (RTSGameManager.Instance.IsGameOver)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            HandleSelection();
            HandleCommands();
        }

        private void HandleSelection()
        {
            if (Input.GetMouseButtonDown(0))
            {
                dragStart = Input.mousePosition;
                dragging = false;
            }

            if (Input.GetMouseButton(0) && Vector2.Distance(dragStart, Input.mousePosition) > DragThreshold)
            {
                dragging = true;
                RTSHud.Instance?.ShowSelectionBox(dragStart, Input.mousePosition);
            }

            if (!Input.GetMouseButtonUp(0))
            {
                return;
            }

            RTSHud.Instance?.HideSelectionBox();

            if (RTSGameManager.Instance.HasPendingBuilding())
            {
                if (TryGetGroundPoint(out Vector3 point))
                {
                    RTSGameManager.Instance.TryPlacePendingBuilding(point);
                }

                return;
            }

            if (dragging)
            {
                BoxSelect(dragStart, Input.mousePosition);
            }
            else
            {
                ClickSelect();
            }
        }

        private void HandleCommands()
        {
            if (!Input.GetMouseButtonDown(1))
            {
                return;
            }

            if (RTSGameManager.Instance.HasPendingBuilding())
            {
                RTSGameManager.Instance.CancelPlacement();
                return;
            }

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 250f))
            {
                return;
            }

            ResourceNode resource = hit.collider.GetComponentInParent<ResourceNode>();
            Health health = hit.collider.GetComponentInParent<Health>();
            Selectable targetSelectable = health != null ? health.GetComponent<Selectable>() : null;

            int formationIndex = 0;
            foreach (Selectable selectable in RTSGameManager.Instance.Selected)
            {
                UnitAgent unit = selectable != null ? selectable.unit : null;
                if (unit == null || !selectable.IsPlayerOwned)
                {
                    continue;
                }

                if (resource != null && unit.IsWorker)
                {
                    unit.Gather(resource);
                }
                else if (health != null && targetSelectable != null && targetSelectable.team == Team.Player && unit.IsWorker)
                {
                    unit.Repair(health);
                }
                else if (health != null && targetSelectable != null && targetSelectable.team != Team.Player)
                {
                    unit.Attack(health);
                }
                else
                {
                    Vector3 offset = FormationOffset(formationIndex++);
                    unit.MoveTo(hit.point + offset);
                }
            }
        }

        private void ClickSelect()
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 250f))
            {
                RTSGameManager.Instance.ClearSelection();
                return;
            }

            Selectable selectable = hit.collider.GetComponentInParent<Selectable>();
            if (selectable != null && selectable.IsPlayerOwned)
            {
                RTSGameManager.Instance.SetSelection(new[] { selectable });
            }
            else
            {
                RTSGameManager.Instance.ClearSelection();
            }
        }

        private void BoxSelect(Vector2 start, Vector2 end)
        {
            Rect rect = ScreenRect(start, end);
            selectionBuffer.Clear();

            for (int i = 0; i < RTSGameManager.Instance.Units.Count; i++)
            {
                UnitAgent unit = RTSGameManager.Instance.Units[i];
                if (unit == null || unit.team != Team.Player)
                {
                    continue;
                }

                Vector3 screen = Camera.main.WorldToScreenPoint(unit.transform.position);
                if (screen.z > 0f && rect.Contains(screen))
                {
                    selectionBuffer.Add(unit.GetComponent<Selectable>());
                }
            }

            RTSGameManager.Instance.SetSelection(selectionBuffer);
        }

        private bool TryGetGroundPoint(out Vector3 point)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 250f))
            {
                point = hit.point;
                return true;
            }

            point = Vector3.zero;
            return false;
        }

        private static Rect ScreenRect(Vector2 a, Vector2 b)
        {
            float x = Mathf.Min(a.x, b.x);
            float y = Mathf.Min(a.y, b.y);
            float width = Mathf.Abs(a.x - b.x);
            float height = Mathf.Abs(a.y - b.y);
            return new Rect(x, y, width, height);
        }

        private static Vector3 FormationOffset(int index)
        {
            int row = index / 4;
            int col = index % 4;
            return new Vector3((col - 1.5f) * 1.4f, 0f, row * 1.4f);
        }
    }
}
