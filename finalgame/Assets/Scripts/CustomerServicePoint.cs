using UnityEngine;

namespace BrewRush
{
    public sealed class CustomerServicePoint : Interactable
    {
        [SerializeField] private Transform waitingPosition;
        [SerializeField] private Transform approachWaypoint;
        [SerializeField] private Collider dropVolume;
        [SerializeField] private ItemPlacementPoint tray;
        [SerializeField] private ItemPlacementPoint[] trays = System.Array.Empty<ItemPlacementPoint>();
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
            if (!CanServeOrder)
                return;

            var product = FindStagedProduct(true, out bool hasProduct);
            if (product == null)
            {
                if (hasProduct)
                    ledger.RecordIncorrectAttempt();
                else
                    ledger.ShowNotice("Place a finished product on a serving spot.");
                return;
            }

            var customer = Customer;
            if (!customer.TryReceive(product.Definition))
                return;

            product.Discard();
            if (customer.Order.IsComplete)
                ledger.RecordPayment(customer.Order, customer.PatienceFraction, waitingPosition.position + Vector3.up * 2.82f);
            else
                ledger.ShowNotice("Item served.");
        }

        internal void RecordTimeout(CustomerAgent customer)
        {
            if (Customer != customer)
                return;
            if (ledger != null)
                ledger.RecordLostCustomer(customer.Order);
        }

        public override string GetInstruction(bool isHolding)
        {
            if (CanServeOrder)
                return "[E] Serve order";
            if (FindStagedProduct(false, out _) != null)
                return "Hold [LMB] to retrieve the item.";
            if (Customer == null || Customer.State == CustomerState.Leaving)
                return "Waiting for a customer.";
            if (Customer.State == CustomerState.Arriving)
                return "Customer approaching.";
            if (Customer.State == CustomerState.Satisfied)
                return "Order complete.";
            return string.Empty;
        }

        private DraggableItem FindStagedProduct(bool matchOrder, out bool hasProduct)
        {
            hasProduct = false;
            int count = Mathf.Max(1, trays.Length);
            for (int i = 0; i < count; i++)
            {
                var spot = trays.Length > 0 ? trays[i] : tray;
                var product = spot != null ? spot.Occupant : null;
                if (product == null || !product.isActiveAndEnabled || product.IsDragging || product.IsPlacementLocked)
                    continue;

                hasProduct = true;
                if (!matchOrder || (product.PreparationState == ItemPreparationState.FinishedProduct &&
                    ledger.IsMenuProduct(product.Definition) && Customer.CanReceive(product.Definition)))
                    return product;
            }
            return null;
        }

        private void LateUpdate()
        {
            if (dropVolume != null)
                dropVolume.enabled = ledger != null && ledger.AcceptingOrders;
        }

        protected override void OnDisable()
        {
            if (dropVolume != null)
                dropVolume.enabled = false;
            base.OnDisable();
        }
    }
}
