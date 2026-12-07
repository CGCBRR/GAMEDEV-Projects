using UnityEngine;

namespace BrewRush
{
    public sealed class CustomerServicePoint : Interactable
    {
        [SerializeField] private Transform waitingPosition;
        [SerializeField] private Transform approachWaypoint;
        [SerializeField] private Collider dropVolume;
        [SerializeField] private ItemPlacementPoint tray;
        [SerializeField] private ServingLedger ledger;

        public Transform WaitingPosition => waitingPosition;
        public Transform ApproachWaypoint => approachWaypoint;
        public CustomerAgent Customer { get; private set; }
        public override InteractionMode Mode => InteractionMode.Press;
        internal bool CanServeOrder => isActiveAndEnabled && ledger != null && ledger.AcceptingOrders && Customer != null &&
            Customer.State == CustomerState.Waiting && Customer.PatienceRemaining > 0f;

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

        public override void Press()
        {
            if (!CanServeOrder || tray == null || ledger == null)
                return;

            var product = tray.Occupant;
            if (product == null || !product.isActiveAndEnabled)
            {
                ledger.ShowNotice("Place a finished product on the tray.");
                return;
            }
            if (product.IsDragging || product.IsPlacementLocked)
                return;

            var customer = Customer;
            if (!ledger.IsMenuProduct(product.Definition) || product.PreparationState != ItemPreparationState.FinishedProduct ||
                !customer.TryReceive(product.Definition))
            {
                ledger.RecordIncorrectAttempt();
                return;
            }

            product.Discard();
            if (customer.Order.IsComplete)
            {
                if (dropVolume != null)
                    dropVolume.enabled = false;
                ledger.RecordPayment(customer.Order, customer.PatienceFraction, waitingPosition.position + Vector3.up * 2.82f);
            }
            else
                ledger.ShowNotice("Item served.");
        }

        internal void RecordTimeout(CustomerAgent customer)
        {
            if (Customer != customer)
                return;
            if (dropVolume != null)
                dropVolume.enabled = false;
            if (ledger != null)
                ledger.RecordLostCustomer(customer.Order);
        }

        public override string GetInstruction(bool isHolding)
        {
            if (CanServeOrder)
                return "[E] Serve order";
            if (tray != null && tray.Occupant != null)
                return "Hold [LMB] to retrieve the item.";
            if (Customer == null || Customer.State == CustomerState.Leaving)
                return "Waiting for a customer.";
            if (Customer.State == CustomerState.Arriving)
                return "Customer approaching.";
            if (Customer.State == CustomerState.Satisfied)
                return "Order complete.";
            return string.Empty;
        }

        private void LateUpdate()
        {
            if (dropVolume != null)
                dropVolume.enabled = CanServeOrder;
        }

        protected override void OnDisable()
        {
            if (dropVolume != null)
                dropVolume.enabled = false;
            base.OnDisable();
        }
    }
}
