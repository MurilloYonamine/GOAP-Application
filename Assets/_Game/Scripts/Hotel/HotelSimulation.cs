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
        [SerializeField, Min(1)] private int guestCount = 12;
        [SerializeField, Min(0.2f)] private float arrivalInterval = 1.2f;
        [SerializeField, Min(0.1f)] private float serviceSeconds = 0.8f;

        private readonly List<HotelAgent> guests = new();
        private readonly List<HotelAgent> waiting = new();
        private readonly List<HotelAgent> checkingOut = new();
        private readonly Dictionary<HotelRoom, HotelAgent> cleaningAssignments = new();

        public Transform Entrance => entrance;
        public Transform CheckOutPoint => checkOutPoint;
        public Transform FrontDesk => frontDesk;
        public Transform Supplies => supplies;
        public float ServiceSeconds => serviceSeconds;
        public int GuestsInside => guests.Count;
        public int CompletedStays { get; private set; }
        public int RoomsAvailable => CountRooms(HotelRoom.Condition.Available);
        public int RoomsDirty => CountRooms(HotelRoom.Condition.Dirty);
        public int GuestsWaiting => waiting.Count;

        private void Awake()
        {
            foreach (HotelRoom room in rooms)
                if (room != null) room.SetCondition(HotelRoom.Condition.Available);
        }

        private IEnumerator Start()
        {
            if (guestPrefab == null || entrance == null) yield break;

            for (int index = 0; index < guestCount; index++)
            {
                Vector3 position = entrance.position;
                position += entrance.right * ((index % 3) - 1) * 0.4f;
                HotelAgent guest = Instantiate(guestPrefab, position, entrance.rotation, transform);
                guest.name = $"Hóspede {index + 1:00}";
                guest.Initialize(this);
                guests.Add(guest);
                yield return new WaitForSeconds(arrivalInterval);
            }
        }

        public Transform QueuePoint(HotelAgent guest)
        {
            if (receptionQueue.Length == 0) return frontDesk;
            int index = waiting.IndexOf(guest);
            if (index < 0) index = waiting.Count;
            return receptionQueue[Mathf.Min(index, receptionQueue.Length - 1)];
        }

        public void RequestBooking(HotelAgent guest)
        {
            if (!waiting.Contains(guest)) waiting.Add(guest);
        }

        public void RequestCheckout(HotelAgent guest)
        {
            if (!checkingOut.Contains(guest)) checkingOut.Add(guest);
        }

        public bool HasCheckout => checkingOut.Count > 0;

        public bool AcceptBooking()
        {
            HotelRoom room = FindRoom(HotelRoom.Condition.Available);
            if (room == null || waiting.Count == 0) return false;

            HotelAgent guest = waiting[0];
            waiting.RemoveAt(0);
            room.SetCondition(HotelRoom.Condition.Occupied);
            guest.AssignedRoom = room;
            return true;
        }

        public bool AcceptCheckout()
        {
            if (checkingOut.Count == 0) return false;

            HotelAgent guest = checkingOut[0];
            checkingOut.RemoveAt(0);
            guest.AssignedRoom.SetCondition(HotelRoom.Condition.Dirty);
            guest.AssignedRoom = null;
            guest.HasCheckedOut = true;
            return true;
        }

        public void GuestLeft(HotelAgent guest)
        {
            guests.Remove(guest);
            CompletedStays++;
            Destroy(guest.gameObject);
        }

        public HotelRoom ClaimDirtyRoom(HotelAgent housekeeper)
        {
            foreach (HotelRoom room in rooms)
            {
                if (room == null || room.State != HotelRoom.Condition.Dirty) continue;
                if (!cleaningAssignments.TryAdd(room, housekeeper)) continue;
                return room;
            }
            return null;
        }

        public void ReleaseCleaningRoom(HotelRoom room, HotelAgent housekeeper)
        {
            if (room != null && cleaningAssignments.TryGetValue(room, out HotelAgent assigned) &&
                assigned == housekeeper)
                cleaningAssignments.Remove(room);
        }

        public bool CompleteCleaning(HotelRoom room, HotelAgent housekeeper)
        {
            if (room == null || room.State != HotelRoom.Condition.Dirty ||
                !cleaningAssignments.TryGetValue(room, out HotelAgent assigned) || assigned != housekeeper)
                return false;

            room.SetCondition(HotelRoom.Condition.Available);
            cleaningAssignments.Remove(room);
            return true;
        }

        private HotelRoom FindRoom(HotelRoom.Condition state)
        {
            foreach (HotelRoom room in rooms)
                if (room != null && room.State == state) return room;
            return null;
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
