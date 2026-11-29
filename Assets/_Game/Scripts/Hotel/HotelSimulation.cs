using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GOAP.GAME
{
    public sealed class HotelSimulation : MonoBehaviour
    {
        [SerializeField] private HotelRoom[] rooms;
        [SerializeField] private HotelAgent guestPrefab;
        [SerializeField] private Transform entrance;
        [SerializeField] private Transform[] receptionQueue;
        [SerializeField] private Transform checkOutPoint;
        [SerializeField] private Transform frontDesk;
        [SerializeField] private Transform supplies;
        [SerializeField] private bool continuousArrivals;
        [Tooltip("Total de hóspedes no modo finito ou limite simultâneo no modo contínuo.")]
        [SerializeField, Min(1)] private int guestCount = 12;
        [SerializeField, Min(0.2f)] private float arrivalInterval = 1.2f;
        [SerializeField, Min(0.1f)] private float serviceSeconds = 0.8f;

        private readonly List<HotelAgent> guests = new();
        private bool started;

        public Transform Entrance => entrance;
        public Transform CheckOutPoint => checkOutPoint;
        public Transform FrontDesk => frontDesk;
        public Transform Supplies => supplies;
        public float ServiceSeconds => serviceSeconds;
        public int GuestsInside => guests.Count;
        public int CompletedStays { get; private set; }
        public int RoomsAvailable => CountRooms(HotelRoom.Condition.Available);
        public int RoomsDirty => CountRooms(HotelRoom.Condition.Dirty);
        public HotelReception Reception { get; private set; }
        public HotelHousekeeping Housekeeping { get; private set; }

        private void Awake()
        {
            Reception = new HotelReception(rooms, frontDesk, receptionQueue);
            Housekeeping = new HotelHousekeeping(rooms);

            foreach (HotelRoom room in rooms)
                if (room != null) room.SetCondition(HotelRoom.Condition.Available);
        }

        public void Begin()
        {
            if (started || !isActiveAndEnabled || guestPrefab == null || entrance == null) return;
            started = true;
            StartCoroutine(SpawnGuests());
        }

        private IEnumerator SpawnGuests()
        {
            int index = 0;
            while (continuousArrivals || index < guestCount)
            {
                if (guests.Count >= guestCount)
                {
                    yield return new WaitForSeconds(arrivalInterval);
                    continue;
                }

                Vector3 position = entrance.position;
                position += entrance.right * ((index % 3) - 1) * 0.4f;
                HotelAgent guest = Instantiate(guestPrefab, position, entrance.rotation, transform);
                guest.name = $"Hóspede {index + 1:00}";
                guest.Initialize(this);
                guests.Add(guest);
                index++;
                yield return new WaitForSeconds(arrivalInterval);
            }
        }

        public void GuestLeft(HotelAgent guest)
        {
            guests.Remove(guest);
            CompletedStays++;
            Destroy(guest.gameObject);
        }

        private int CountRooms(HotelRoom.Condition state)
        {
            int count = 0;
            foreach (HotelRoom room in rooms)
                if (room != null && room.State == state) count++;
            return count;
        }
    }
}
