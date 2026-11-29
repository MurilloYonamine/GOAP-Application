using TMPro;
using UnityEngine;

namespace GOAP.GAME
{
    [RequireComponent(typeof(TMP_Dropdown))]
    public sealed class HotelCameraSelector : MonoBehaviour
    {
        [SerializeField] private CameraManager cameraManager;
        [SerializeField] private HotelHud hotelHud;

        private TMP_Dropdown dropdown;

        private void Awake()
        {
            dropdown = GetComponent<TMP_Dropdown>();
            if (cameraManager == null)
            {
                dropdown.interactable = false;
                enabled = false;
                return;
            }

            dropdown.options.Clear();
            dropdown.options.Add(new TMP_Dropdown.OptionData("Visão geral"));
            for (int index = 0; index < cameraManager.ViewCount; index++)
                dropdown.options.Add(new TMP_Dropdown.OptionData(cameraManager.GetLabel(index)));
            dropdown.SetValueWithoutNotify(cameraManager.SelectedIndex);
            dropdown.RefreshShownValue();
        }

        private void OnEnable() => dropdown.onValueChanged.AddListener(SelectView);

        private void OnDisable() => dropdown.onValueChanged.RemoveListener(SelectView);

        private void Update()
        {
            bool canSelect = cameraManager.isActiveAndEnabled && (hotelHud == null || !hotelHud.IsPaused);
            if (dropdown.interactable == canSelect) return;
            if (!canSelect) dropdown.Hide();
            dropdown.interactable = canSelect;
        }

        private void SelectView(int index)
        {
            cameraManager.SelectView(index);
            dropdown.SetValueWithoutNotify(cameraManager.SelectedIndex);
        }
    }
}
