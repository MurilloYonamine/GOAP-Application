using System;
using GOAP.EDU;
using UnityEngine;

namespace GOAP.GAME
{
    // Associa a ação do planejador a um destino e à operação executada no hotel.
    public sealed class HotelAction : GoapAction
    {
        public Func<Transform> Destination { get; set; }
        public Func<float> Seconds { get; set; }
        public Func<bool> Complete { get; set; }
        public Action OnArrival { get; set; }

        public override bool PrePerform()
        {
            Transform point = Destination();
            target = point != null ? point.gameObject : null;
            duration = Seconds();
            return target != null;
        }

        public override bool PostPerform() => Complete();
    }
}
