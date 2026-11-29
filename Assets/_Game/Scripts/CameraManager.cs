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
        }

        [SerializeField] private Camera viewCamera;
        [SerializeField, Min(0.05f)] private float transitionTime = 0.35f;
        [SerializeField] private FocusView[] views = Array.Empty<FocusView>();

        private Vector3 overviewPosition;
        private float overviewSize;
        private Vector3 positionVelocity;
        private float sizeVelocity;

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
            if (FocusedTarget != null)
            {
                // O deslocamento mantém o ângulo diagonal e centraliza o novo alvo.
                Vector3 forward = viewCamera.transform.forward;
                float distance = Mathf.Abs(forward.y) > 0.01f
                    ? (FocusedTarget.position.y - overviewPosition.y) / forward.y
                    : Vector3.Distance(overviewPosition, FocusedTarget.position);
                destination = FocusedTarget.position - forward * distance;
                size = views[SelectedIndex - 1].orthographicSize;
            }

            Transform cameraTransform = viewCamera.transform;
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, destination,
                ref positionVelocity, transitionTime);
            viewCamera.orthographicSize = Mathf.SmoothDamp(viewCamera.orthographicSize, size,
                ref sizeVelocity, transitionTime);
        }
    }
}
