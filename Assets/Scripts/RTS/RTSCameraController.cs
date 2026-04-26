using UnityEngine;

namespace LowPolyRTS
{
    public sealed class RTSCameraController : MonoBehaviour
    {
        private Transform cameraTransform;
        private float height = 34f;
        private Vector3 focus = new Vector3(0f, 0f, -4f);

        private const float PanSpeed = 26f;
        private const float EdgeSize = 16f;
        private const float MinHeight = 16f;
        private const float MaxHeight = 48f;

        private void Start()
        {
            cameraTransform = Camera.main.transform;
            ApplyCamera();
        }

        private void Update()
        {
            if (cameraTransform == null)
            {
                return;
            }

            Vector3 move = Vector3.zero;
            if (Input.GetKey(KeyCode.W) || Input.mousePosition.y >= Screen.height - EdgeSize)
            {
                move.z += 1f;
            }

            if (Input.GetKey(KeyCode.S) || Input.mousePosition.y <= EdgeSize)
            {
                move.z -= 1f;
            }

            if (Input.GetKey(KeyCode.D) || Input.mousePosition.x >= Screen.width - EdgeSize)
            {
                move.x += 1f;
            }

            if (Input.GetKey(KeyCode.A) || Input.mousePosition.x <= EdgeSize)
            {
                move.x -= 1f;
            }

            if (move.sqrMagnitude > 0f)
            {
                focus += move.normalized * PanSpeed * Time.deltaTime;
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                height = Mathf.Clamp(height - scroll * 3.5f, MinHeight, MaxHeight);
            }

            focus = RTSGameManager.Instance.ClampToMap(focus);
            ApplyCamera();
        }

        private void ApplyCamera()
        {
            cameraTransform.position = focus + new Vector3(0f, height, -height * 0.85f);
            cameraTransform.rotation = Quaternion.Euler(58f, 0f, 0f);
        }
    }
}
