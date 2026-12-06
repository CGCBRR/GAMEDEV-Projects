using UnityEngine;

namespace BrewRush
{
    public sealed class CustomerServicePoint : Interactable, IItemDeliveryReceiver
    {
        [SerializeField] private Transform waitingPosition;
        [SerializeField] private Transform approachWaypoint;
        [SerializeField] private Collider dropVolume;

        public Transform WaitingPosition => waitingPosition;
        public Transform ApproachWaypoint => approachWaypoint;
        public CustomerAgent Customer { get; private set; }
        public override InteractionMode Mode => InteractionMode.InstructionOnly;

        internal bool TryReserve(CustomerAgent customer)
        {
            if (!isActiveAndEnabled || Customer != null || customer == null || waitingPosition == null || approachWaypoint == null)
                return false;
            Customer = customer;
            return true;
        }

        internal void Release(CustomerAgent customer)
        {
            if (Customer == customer)
                Customer = null;
        }

        public bool CanReceive(ItemDefinition item) => isActiveAndEnabled && Customer != null && Customer.CanReceive(item);
        public bool TryReceive(ItemDefinition item) => CanReceive(item) && Customer.TryReceive(item);

        public override string GetInstruction(bool isHolding)
        {
            if (Customer == null || Customer.State == CustomerState.Leaving)
                return "Waiting for a customer.";
            if (Customer.State == CustomerState.Arriving)
                return "Customer approaching.";
            if (Customer.State == CustomerState.Satisfied)
                return "Order complete.";
            return "Drag a requested item onto this tray.";
        }

        private void LateUpdate()
        {
            if (dropVolume != null)
                dropVolume.enabled = Customer != null && Customer.State == CustomerState.Waiting;
        }

        protected override void OnDisable()
        {
            if (dropVolume != null)
                dropVolume.enabled = false;
            base.OnDisable();
        }
    }
}
