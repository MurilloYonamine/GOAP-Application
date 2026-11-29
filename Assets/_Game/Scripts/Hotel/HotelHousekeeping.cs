using System.Collections.Generic;

namespace GOAP.GAME
{
    // Cada quarto sujo fica reservado para uma camareira até a limpeza ou a liberação da reserva.
    public sealed class HotelHousekeeping
    {
        private readonly HotelRoom[] rooms;
        private readonly Dictionary<HotelRoom, HotelAgent> assignments = new();

        public HotelHousekeeping(HotelRoom[] rooms) => this.rooms = rooms;

        public HotelRoom ClaimDirtyRoom(HotelAgent housekeeper)
        {
            foreach (HotelRoom room in rooms)
            {
                if (room == null || room.State != HotelRoom.Condition.Dirty) continue;
                if (assignments.TryAdd(room, housekeeper)) return room;
            }
            return null;
        }

        public void ReleaseCleaningRoom(HotelRoom room, HotelAgent housekeeper)
        {
            if (OwnsAssignment(room, housekeeper)) assignments.Remove(room);
        }

        public bool CompleteCleaning(HotelRoom room, HotelAgent housekeeper)
        {
            if (!OwnsAssignment(room, housekeeper) || room.State != HotelRoom.Condition.Dirty) return false;
            room.SetCondition(HotelRoom.Condition.Available);
            assignments.Remove(room);
            return true;
        }

        private bool OwnsAssignment(HotelRoom room, HotelAgent housekeeper) =>
            room != null && assignments.TryGetValue(room, out HotelAgent assigned) && assigned == housekeeper;
    }
}
