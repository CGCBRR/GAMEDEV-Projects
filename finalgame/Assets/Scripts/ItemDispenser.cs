using UnityEngine;

namespace BrewRush
{
    [DisallowMultipleComponent]
    public sealed class ItemDispenser : MonoBehaviour
    {
        [SerializeField] private ItemDefinition stock;
        [SerializeField] private ItemPlacementPoint pickupPoint;

        private void LateUpdate()
        {
            if (Time.timeScale == 0f)
                return;
            if (pickupPoint == null || !pickupPoint.isActiveAndEnabled || pickupPoint.Occupant != null ||
                pickupPoint.DiscardsItems || stock == null || stock.Prefab == null || !pickupPoint.Accepts(stock))
                return;

            DraggableItem item = Instantiate(stock.Prefab, pickupPoint.transform.position, pickupPoint.transform.rotation);
            if (!pickupPoint.TryPlace(item))
                Destroy(item.gameObject);
        }
    }
}
