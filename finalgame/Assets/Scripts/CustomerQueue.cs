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
        [SerializeField, Min(.1f)] private float patienceDuration = 60f;
        [SerializeField, Min(0f)] private float firstArrivalDelay = 1f;
        [SerializeField, Min(.1f)] private float spawnInterval = 6f;

        private float nextArrival;

        private void OnEnable() => nextArrival = Time.time + firstArrivalDelay;

        private void Update()
        {
            if (Time.time >= nextArrival && TrySpawn())
                nextArrival = Time.time + spawnInterval;
        }

        private bool TrySpawn()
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
            if (next == null || active >= CustomerLimit)
                return false;

            var customer = Instantiate(customerPrefab, spawnPoint.position, spawnPoint.rotation);
            if (!next.TryReserve(customer))
            {
                Destroy(customer.gameObject);
                return false;
            }
            customer.Initialize(next, CustomerOrder.Generate(menu), playerCamera, entranceWaypoint.position,
                exitWaypoint.position, exitPoint.position, patienceDuration);
            return true;
        }
    }
}
