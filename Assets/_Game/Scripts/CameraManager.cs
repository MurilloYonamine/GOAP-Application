using System;
using UnityEngine;

namespace GOAP.GAME
{
    public sealed class CameraManager : MonoBehaviour
    {
        [Serializable]
        public sealed class FocusView
        {
            public string label;
            public Transform target;
            [Min(0.5f)] public float orthographicSize = 5f;
            [Tooltip("Rotação horizontal em relação à visão geral.")]
            [Range(-180f, 180f)] public float yawOffset;
        }

        [SerializeField] private Camera viewCamera;
        [SerializeField, Min(0.05f)] private float transitionTime = 0.35f;
        [SerializeField] private FocusView[] views = Array.Empty<FocusView>();

        private Vector3 overviewPosition;
        private Quaternion overviewRotation;
        private float overviewSize;
        private Vector3 positionVelocity;
        private float sizeVelocity;
        private float currentYawOffset;
        private float yawVelocity;

        public int ViewCount => views.Length;
        public int SelectedIndex { get; private set; }
        public Transform FocusedTarget { get; private set; }
        public event Action FocusChanged;

        private void Awake()
        {
            if (viewCamera == null || !viewCamera.orthographic)
            {
                enabled = false;
                return;
            }

            overviewPosition = viewCamera.transform.position;
            overviewRotation = viewCamera.transform.rotation;
            overviewSize = viewCamera.orthographicSize;
        }

        public string GetLabel(int index) => views[index].label;

        // A opção de índice zero recupera o enquadramento original da câmera.
        public void SelectView(int index)
        {
            if (!isActiveAndEnabled || index < 0 || index > views.Length) return;
            Transform target = index == 0 ? null : views[index - 1].target;
            if (index > 0 && target == null) return;

            SelectedIndex = index;
            FocusedTarget = target;
            FocusChanged?.Invoke();
        }

        private void OnDisable() => FocusChanged?.Invoke();

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            Vector3 destination = overviewPosition;
            float size = overviewSize;
            FocusView focus = FocusedTarget != null ? views[SelectedIndex - 1] : null;
            float targetYaw = focus != null ? focus.yawOffset : 0f;
            currentYawOffset = Mathf.SmoothDampAngle(currentYawOffset, targetYaw, ref yawVelocity, transitionTime);
            Quaternion rotation = Quaternion.AngleAxis(currentYawOffset, Vector3.up) * overviewRotation;
            if (focus != null)
            {
                // A rotação horizontal conserva a inclinação original da câmera.
                Vector3 forward = rotation * Vector3.forward;
                float distance = Mathf.Abs(forward.y) > 0.01f
                    ? (FocusedTarget.position.y - overviewPosition.y) / forward.y
                    : Vector3.Distance(overviewPosition, FocusedTarget.position);
                destination = FocusedTarget.position - forward * distance;
                size = focus.orthographicSize;
            }

            Transform cameraTransform = viewCamera.transform;
            Vector3 position = Vector3.SmoothDamp(cameraTransform.position, destination,
                ref positionVelocity, transitionTime);
            cameraTransform.SetPositionAndRotation(position, rotation);
            viewCamera.orthographicSize = Mathf.SmoothDamp(viewCamera.orthographicSize, size,
                ref sizeVelocity, transitionTime);
        }
    }
}
