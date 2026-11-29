using UnityEngine;

namespace GOAP.GAME
{
    public class GameManager : Singleton<GameManager>
    {
        [SerializeField] private HotelSimulation hotel;

        private void Start()
        {
            if (hotel != null) hotel.Begin();
        }
    }
}
