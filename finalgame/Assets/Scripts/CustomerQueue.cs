using System;
using UnityEngine;

namespace BrewRush
{
    public sealed class CustomerQueue : MonoBehaviour
    {
        private const int CustomerLimit = 3;

        [SerializeField] private CustomerAgent customerPrefab;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform entranceWaypoint;
        [SerializeField] private Transform exitWaypoint;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private CustomerServicePoint[] stops = Array.Empty<CustomerServicePoint>();
        [SerializeField] private ItemDefinition[] menu = Array.Empty<ItemDefinition>();
        internal bool TrySpawn(int capacity, float patienceDuration, float twoItemChance)
        {
            if (customerPrefab == null || playerCamera == null || spawnPoint == null || entranceWaypoint == null ||
                exitWaypoint == null || exitPoint == null || menu.Length == 0)
                return false;

            CustomerServicePoint next = null;
            int active = 0;
            foreach (var stop in stops)
            {
                if (stop == null)
                    continue;
                if (stop.Customer != null)
                    active++;
                else if (next == null && stop.isActiveAndEnabled)
                    next = stop;
            }
            if (next == null || active >= Mathf.Clamp(capacity, 1, CustomerLimit))
                return false;

            var customer = Instantiate(customerPrefab, spawnPoint.position, spawnPoint.rotation);
            if (!next.TryReserve(customer))
            {
                Destroy(customer.gameObject);
                return false;
            }
            customer.Initialize(next, CustomerOrder.Generate(menu, twoItemChance), playerCamera, entranceWaypoint.position,
                exitWaypoint.position, exitPoint.position, patienceDuration);
            return true;
        }

        internal void Close(ServingLedger ledger)
        {
            foreach (var stop in stops)
            {
                var customer = stop != null ? stop.Customer : null;
                if (customer == null)
                    continue;
                ledger.RecordLostCustomer(customer.Order, false);
                customer.gameObject.SetActive(false);
                Destroy(customer.gameObject);
            }
        }
    }
}
