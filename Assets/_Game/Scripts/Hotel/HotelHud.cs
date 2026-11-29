using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GOAP.GAME
{
    public sealed class HotelHud : MonoBehaviour
    {
        [SerializeField] private HotelSimulation hotel;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private GameObject agentPanel;
        [SerializeField] private TMP_Text agentDetails;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider tvSlider;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button quitButton;

        private HotelAgent selected;
        private float resumeTimeScale;
        public bool IsPaused => pausePanel.activeSelf;

        private void Start()
        {
            masterSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("Hotel.MasterVolume", 1f));
            AudioListener.volume = masterSlider.value;
            masterSlider.onValueChanged.AddListener(SetMasterVolume);
            float tvVolume = PlayerPrefs.GetFloat("Hotel.TvVolume", 1f);
            HotelRoomTv.Volume = tvVolume;
            if (tvSlider != null)
            {
                tvSlider.SetValueWithoutNotify(tvVolume);
                tvSlider.onValueChanged.AddListener(SetTvVolume);
            }
            resumeButton.onClick.AddListener(TogglePause);
            quitButton.onClick.AddListener(Quit);
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) TogglePause();
            if (!IsPaused && Mouse.current?.leftButton.wasPressedThisFrame == true &&
                EventSystem.current?.IsPointerOverGameObject() != true)
            {
                Ray ray = viewCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                selected = Physics.Raycast(ray, out RaycastHit hit, 200f)
                    ? hit.collider.GetComponentInParent<HotelAgent>()
                    : null;
            }

            summary.text = $"Hóspedes {hotel.GuestsInside}   |   Livres {hotel.RoomsAvailable}   |   " +
                $"A limpar {hotel.RoomsDirty}   |   Na fila {hotel.Reception.GuestsWaiting}";
            agentPanel.SetActive(selected != null);
            if (selected == null) return;
            string next = selected.actionQueue == null ? "" :
                string.Join("\n", selected.actionQueue.Select(action => "• " + action.actionName));
            agentDetails.text = $"<b>{selected.name}</b>  ·  {selected.JobLabel}\n\n" +
                $"<b>Objetivo</b>\n{selected.GoalLabel}\n\n<b>Ação atual</b>\n{selected.ActionLabel}" +
                (next.Length == 0 ? "" : $"\n\n<b>Próximas ações</b>\n{next}");
        }

        private void TogglePause()
        {
            bool pausing = !IsPaused;
            if (pausing)
            {
                resumeTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = resumeTimeScale;
            }
            pausePanel.SetActive(pausing);
        }

        private void OnDisable()
        {
            if (pausePanel != null && IsPaused)
            {
                Time.timeScale = resumeTimeScale;
                pausePanel.SetActive(false);
            }
        }

        private static void SetMasterVolume(float volume)
        {
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("Hotel.MasterVolume", volume);
        }

        private static void SetTvVolume(float volume)
        {
            HotelRoomTv.Volume = volume;
            PlayerPrefs.SetFloat("Hotel.TvVolume", volume);
        }

        private static void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }
    }
}
