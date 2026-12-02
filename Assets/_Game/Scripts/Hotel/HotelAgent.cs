using System;
using System.Collections.Generic;
using GOAP.EDU;
using UnityEngine;
using UnityEngine.AI;

namespace GOAP.GAME
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class HotelAgent : GoapAgent
    {
        public enum Job { Guest, Receptionist, Housekeeper }

        [SerializeField] private Job job;
        [SerializeField] private HotelSimulation hotel;
        [SerializeField, Min(0.1f)] private float handlingSeconds = 0.6f;

        [Header("Housekeeping")]
        [SerializeField] private Transform staffPoint;
        [SerializeField, Min(1)] private int roomsBeforeRest = 2;
        [SerializeField, Min(0.1f)] private float restSeconds = 4f;

        private const string Tired = "isTired";
        private const string Rested = "isRested";

        private const string BookingRequested = "bookingRequested";
        private const string RoomAssigned = "roomAssigned";
        private const string AtRoom = "atRoom";
        private const string Stayed = "stayComplete";
        private const string TvAvailable = "tvAvailable";
        private const string CheckoutRequested = "checkoutRequested";
        private const string CheckedOut = "checkedOut";
        private const string Gone = "leftHotel";
        private const string BookingWaiting = "bookingWaiting";
        private const string RoomAvailable = "roomAvailable";
        private const string CheckoutWaiting = "checkoutWaiting";
        private const string BookingServed = "bookingServed";
        private const string CheckoutServed = "checkoutServed";
        private const string RoomDirty = "roomDirty";
        private const string HasSupplies = "hasCleaningSupplies";
        private const string AtDirtyRoom = "atDirtyRoom";
        private const string RoomClean = "roomClean";

        private const float NavMeshSampleRadius = 0.85f;
        private static readonly float[] HousekeeperApproachRadii = { 0.75f, 1.5f };

        private NavMeshAgent navigation;
        private HotelRoom cleaningRoom;
        private HotelAction running;
        private Vector3 destination;
        private float remaining;
        private float navigationDeadline;
        private float nextPlanTime;
        private float nextNavigationWarningTime;
        private bool arrived;
        private bool bookingRequested;
        private bool atRoom;
        private bool stayed;
        private bool checkoutRequested;
        private bool hasSupplies;
        private bool atDirtyRoom;
        private int roomsSinceRest;

        private Transform StaffPoint => staffPoint != null ? staffPoint : hotel.Supplies;

        public HotelRoom AssignedRoom { get; set; }
        public bool HasCheckedOut { get; set; }
        public string GoalLabel { get; private set; }
        public string ActionLabel => running != null ? running.actionName : "Aguardando";
        public string JobLabel => job switch
        {
            Job.Receptionist => "Recepção",
            Job.Housekeeper => "Camareira",
            _ => "Hóspede"
        };

        public void Initialize(HotelSimulation simulation) => hotel = simulation;

        protected override void Start()
        {
            navigation = GetComponent<NavMeshAgent>();
            planner = new GoapPlanner();
            if (hotel == null)
            {
                enabled = false;
                return;
            }

            if (!navigation.isOnNavMesh &&
                NavMesh.SamplePosition(transform.position, out NavMeshHit start, 1.5f, navigation.areaMask))
                navigation.Warp(start.position);

            switch (job)
            {
                case Job.Guest: ConfigureGuest(); break;
                case Job.Receptionist: ConfigureReception(); break;
                case Job.Housekeeper: ConfigureCleaning(); break;
            }
        }

        private void ConfigureGuest()
        {
            AddAction("Pedir quarto", Array.Empty<string>(), BookingRequested,
                () => hotel.Reception.QueuePoint(this), () => handlingSeconds, () =>
                {
                    bookingRequested = true;
                    hotel.Reception.RequestBooking(this);
                    return true;
                });
            AddAction("Ir ao quarto", new[] { RoomAssigned }, AtRoom,
                () => AssignedRoom.StayPoint, () => 0f, () => atRoom = true);
            AddAction("Descansar no quarto", new[] { AtRoom }, Stayed,
                () => AssignedRoom.StayPoint, () => AssignedRoom.StaySeconds, () => stayed = true);
            AddAction("Assistir TV", new[] { AtRoom, TvAvailable }, Stayed,
                () => AssignedRoom.StayPoint, () => AssignedRoom.StaySeconds, () =>
                {
                    AssignedRoom.Tv.Stop();
                    stayed = true;
                    return true;
                }, () => AssignedRoom.Tv.PlayRandom(), 0.8f);
            AddAction("Pedir checkout", new[] { Stayed }, CheckoutRequested,
                () => hotel.CheckOutPoint, () => handlingSeconds, () =>
                {
                    checkoutRequested = true;
                    hotel.Reception.RequestCheckout(this);
                    return true;
                });
            AddAction("Sair do hotel", new[] { CheckedOut }, Gone,
                () => hotel.Entrance, () => 0f, () =>
                {
                    hotel.GuestLeft(this);
                    return true;
                });
        }

        private void ConfigureReception()
        {
            AddAction("Entregar quarto", new[] { BookingWaiting, RoomAvailable }, BookingServed,
                () => hotel.FrontDesk, () => hotel.ServiceSeconds, hotel.Reception.AcceptBooking);
            AddAction("Registrar checkout", new[] { CheckoutWaiting }, CheckoutServed,
                () => hotel.FrontDesk, () => hotel.ServiceSeconds, hotel.Reception.AcceptCheckout);
        }

        private void ConfigureCleaning()
        {
            AddAction("Buscar material", new[] { RoomDirty }, HasSupplies,
                () => StaffPoint, () => handlingSeconds, () => hasSupplies = true);
            AddAction("Ir ao quarto sujo", new[] { RoomDirty, HasSupplies }, AtDirtyRoom,
                () => cleaningRoom.CleaningPoint, () => 0f, () => atDirtyRoom = true);
            AddAction("Limpar quarto", new[] { RoomDirty, HasSupplies, AtDirtyRoom }, RoomClean,
                () => cleaningRoom.CleaningPoint, () => cleaningRoom.CleaningSeconds, FinishCleaning);
            AddAction("Descansar", new[] { Tired }, Rested,
                () => StaffPoint, () => restSeconds, () =>
                {
                    roomsSinceRest = 0;
                    return true;
                });
        }

        private bool FinishCleaning()
        {
            if (!hotel.Housekeeping.CompleteCleaning(cleaningRoom, this)) return false;

            roomsSinceRest++;
            ClearCleaningAssignment();
            return true;
        }

        private void ClearCleaningAssignment()
        {
            if (cleaningRoom != null && hotel != null)
                hotel.Housekeeping.ReleaseCleaningRoom(cleaningRoom, this);
            cleaningRoom = null;
            hasSupplies = false;
            atDirtyRoom = false;
        }

        private void OnDisable()
        {
            if (job != Job.Housekeeper) return;

            ClearCleaningAssignment();
            running = null;
            currentAction = null;
            actionQueue = null;
            if (navigation != null && navigation.isOnNavMesh)
                navigation.ResetPath();
        }

        private void AddAction(string label, string[] conditions, string effect, Func<Transform> point,
            Func<float> seconds, Func<bool> complete, Action onArrival = null, float cost = 1f)
        {
            var action = gameObject.AddComponent<HotelAction>();
            action.actionName = label;
            action.Destination = point;
            action.Seconds = seconds;
            action.Complete = complete;
            action.OnArrival = onArrival;
            action.cost = cost;
            foreach (string condition in conditions) action.preconditionsDict.Add(condition, 1);
            action.effectsDict.Add(effect, 1);
            actions.Add(action);
        }

        private void Update()
        {
            if (navigation == null || Time.timeScale == 0f) return;
            if (!navigation.isOnNavMesh)
            {
                if (cleaningRoom != null || running != null) InvalidatePlan();
                return;
            }
            if (running != null)
            {
                TickAction();
                return;
            }

            if (Time.time < nextPlanTime) return;
            if (actionQueue == null || actionQueue.Count == 0)
            {
                nextPlanTime = Time.time + 0.2f;
                MakePlan();
            }

            if (actionQueue?.Count > 0) BeginAction((HotelAction)actionQueue.Dequeue());
        }

        private void MakePlan()
        {
            var facts = new Dictionary<string, int>();
            string goal;
            switch (job)
            {
                case Job.Receptionist:
                    if (hotel.Reception.HasCheckout) facts.Add(CheckoutWaiting, 1);
                    if (hotel.Reception.GuestsWaiting > 0) facts.Add(BookingWaiting, 1);
                    if (hotel.RoomsAvailable > 0) facts.Add(RoomAvailable, 1);
                    GoalLabel = hotel.Reception.HasCheckout ? "Finalizar saída" : "Atender reservas";
                    goal = hotel.Reception.HasCheckout ? CheckoutServed : BookingServed;
                    break;
                case Job.Housekeeper:
                    if (roomsSinceRest >= roomsBeforeRest)
                    {
                        facts.Add(Tired, 1);
                        GoalLabel = "Recuperar energia";
                        goal = Rested;
                        break;
                    }

                    if (cleaningRoom == null)
                        cleaningRoom = hotel.Housekeeping.ClaimDirtyRoom(this);
                    if (cleaningRoom == null)
                    {
                        GoalLabel = "Aguardar limpeza";
                        return;
                    }
                    facts.Add(RoomDirty, 1);
                    if (hasSupplies) facts.Add(HasSupplies, 1);
                    if (atDirtyRoom) facts.Add(AtDirtyRoom, 1);
                    GoalLabel = $"Liberar {cleaningRoom.name}";
                    goal = RoomClean;
                    break;
                default:
                    if (AssignedRoom != null)
                    {
                        facts.Add(RoomAssigned, 1);
                        if (AssignedRoom.Tv != null && AssignedRoom.Tv.HasVideo)
                            facts.Add(TvAvailable, 1);
                    }
                    if (atRoom) facts.Add(AtRoom, 1);
                    if (stayed) facts.Add(Stayed, 1);
                    if (HasCheckedOut) facts.Add(CheckedOut, 1);
                    if (HasCheckedOut) { GoalLabel = "Sair do hotel"; goal = Gone; }
                    else if (checkoutRequested) { GoalLabel = "Aguardar checkout"; return; }
                    else if (stayed) { GoalLabel = "Fazer checkout"; goal = CheckoutRequested; }
                    else if (AssignedRoom != null) { GoalLabel = "Completar estadia"; goal = Stayed; }
                    else if (bookingRequested) { GoalLabel = "Aguardar quarto"; return; }
                    else { GoalLabel = "Reservar quarto"; goal = BookingRequested; }
                    break;
            }

            actionQueue = planner.ActionPlan(actions, new Dictionary<string, int> { { goal, 1 } }, facts);
        }

        private void BeginAction(HotelAction action)
        {
            if (!action.PrePerform())
            {
                ReportNavigationFailure(action, "a ação não tem um destino atribuído");
                InvalidatePlan();
                return;
            }

            if (!TryBuildPath(action.target.transform.position, out Vector3 reachablePosition,
                    out NavMeshPath path, out string failure))
            {
                ReportNavigationFailure(action, failure);
                InvalidatePlan();
                return;
            }

            destination = reachablePosition;
            arrived = IsAtDestination();
            if (!arrived && !navigation.SetPath(path))
            {
                ReportNavigationFailure(action, "o NavMeshAgent recusou o caminho calculado");
                InvalidatePlan();
                return;
            }

            remaining = action.duration;
            navigationDeadline = Time.time + 35f;
            running = action;
            currentAction = action;
            if (arrived)
            {
                navigation.ResetPath();
                action.OnArrival?.Invoke();
            }
        }

        private bool TryBuildPath(Vector3 targetPosition, out Vector3 reachablePosition,
            out NavMeshPath path, out string failure)
        {
            path = new NavMeshPath();
            bool sampledNavMesh = false;
            if (TryBuildPathCandidate(targetPosition, path, ref sampledNavMesh, out reachablePosition))
            {
                failure = null;
                return true;
            }

            if (job == Job.Housekeeper)
            {
                foreach (float radius in HousekeeperApproachRadii)
                {
                    for (int direction = 0; direction < 8; direction++)
                    {
                        float angle = direction * Mathf.PI / 4f;
                        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                        if (!TryBuildPathCandidate(targetPosition + offset, path, ref sampledNavMesh,
                                out reachablePosition)) continue;

                        failure = null;
                        return true;
                    }
                }
            }

            reachablePosition = default;
            failure = sampledNavMesh
                ? "há NavMesh perto do destino, mas nenhum caminho completo até ele"
                : "não há NavMesh perto do destino";
            return false;
        }

        private bool TryBuildPathCandidate(Vector3 targetPosition, NavMeshPath path, ref bool sampledNavMesh,
            out Vector3 reachablePosition)
        {
            reachablePosition = default;
            if (!NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, NavMeshSampleRadius,
                    navigation.areaMask)) return false;

            sampledNavMesh = true;
            path.ClearCorners();
            if (!navigation.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;

            reachablePosition = hit.position;
            return true;
        }

        private void ReportNavigationFailure(HotelAction action, string reason)
        {
            if (Time.time < nextNavigationWarningTime) return;
            nextNavigationWarningTime = Time.time + 5f;

            string targetName = action.target != null ? action.target.name : "sem destino";
            Debug.LogWarning($"{name}: não conseguiu iniciar '{action.actionName}' para '{targetName}': {reason}.", this);
        }

        private void TickAction()
        {
            if (!arrived)
            {
                if (Time.time >= navigationDeadline)
                {
                    InvalidatePlan();
                    return;
                }

                if (!IsAtDestination()) return;
                navigation.ResetPath();
                arrived = true;
                running.OnArrival?.Invoke();
            }

            remaining -= Time.deltaTime;
            if (remaining > 0f) return;
            HotelAction finished = running;
            running = null;
            currentAction = null;
            if (!finished.PostPerform()) InvalidatePlan();
        }

        private bool IsAtDestination() =>
            (navigation.nextPosition - destination).sqrMagnitude <= 0.33f * 0.33f;

        private void InvalidatePlan()
        {
            running = null;
            currentAction = null;
            actionQueue = null;
            if (navigation.isOnNavMesh) navigation.ResetPath();
            if (job == Job.Housekeeper) ClearCleaningAssignment();
            nextPlanTime = Time.time + 0.5f;
        }
    }
}
