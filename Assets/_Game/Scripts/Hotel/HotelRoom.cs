using UnityEngine;

namespace GOAP.GAME
{
    public sealed class HotelRoom : MonoBehaviour
    {
        public enum Condition { Available, Occupied, Dirty }

        [SerializeField] private Transform stayPoint;
        [SerializeField] private Transform cleaningPoint;
        [SerializeField, Min(0.1f)] private float staySeconds = 9f;
        [SerializeField, Min(0.1f)] private float cleaningSeconds = 3f;
        [SerializeField] private Renderer statusMarker;

        public HotelRoomTv Tv { get; private set; }

        private void Awake() => Tv = GetComponentInChildren<HotelRoomTv>();

        public Transform StayPoint => stayPoint;
        public Transform CleaningPoint => cleaningPoint;
        public float StaySeconds => staySeconds;
        public float CleaningSeconds => cleaningSeconds;
        public Condition State { get; private set; }

        public void SetCondition(Condition state)
        {
            State = state;
            if (statusMarker == null) return;
            var properties = new MaterialPropertyBlock();
            statusMarker.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", state switch
            {
                Condition.Occupied => new Color(0.96f, 0.68f, 0.25f),
                Condition.Dirty => new Color(0.90f, 0.31f, 0.30f),
                _ => new Color(0.33f, 0.80f, 0.63f)
            });
            statusMarker.SetPropertyBlock(properties);
        }
    }
}
