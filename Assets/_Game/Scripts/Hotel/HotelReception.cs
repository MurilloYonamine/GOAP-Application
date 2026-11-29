using System.Collections.Generic;
using UnityEngine;

namespace GOAP.GAME
{
    // A recepção gerencia as filas, atribui quartos e registra o checkout.
    public sealed class HotelReception
    {
        private readonly HotelRoom[] rooms;
        private readonly Transform frontDesk;
        private readonly Transform[] queuePoints;
        private readonly List<HotelAgent> waiting = new();
        private readonly List<HotelAgent> checkingOut = new();

        public HotelReception(HotelRoom[] rooms, Transform frontDesk, Transform[] queuePoints)
        {
            this.rooms = rooms;
            this.frontDesk = frontDesk;
            this.queuePoints = queuePoints;
        }

        public bool HasCheckout => checkingOut.Count > 0;
        public int GuestsWaiting => waiting.Count;

        public Transform QueuePoint(HotelAgent guest)
        {
            if (queuePoints.Length == 0) return frontDesk;
            int index = waiting.IndexOf(guest);
            if (index < 0) index = waiting.Count;
            return queuePoints[Mathf.Min(index, queuePoints.Length - 1)];
        }

        public void RequestBooking(HotelAgent guest)
        {
            if (!waiting.Contains(guest)) waiting.Add(guest);
        }

        public void RequestCheckout(HotelAgent guest)
        {
            if (!checkingOut.Contains(guest)) checkingOut.Add(guest);
        }

        public bool AcceptBooking()
        {
            if (waiting.Count == 0) return false;
            foreach (HotelRoom room in rooms)
            {
                if (room == null || room.State != HotelRoom.Condition.Available) continue;
                HotelAgent guest = waiting[0];
                waiting.RemoveAt(0);
                room.SetCondition(HotelRoom.Condition.Occupied);
                guest.AssignedRoom = room;
                return true;
            }
            return false;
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
    }
}
