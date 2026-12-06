using UnityEngine;

namespace BrewRush
{
    public enum ItemPreparationState
    {
        Ingredient,
        EmptyContainer,
        PreparedIngredient,
        FinishedProduct,
        InProgressProduct,
        Unheated,
        Heating,
        Ready,
        Burnt
    }

    [CreateAssetMenu(menuName = "Brew Rush/Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private DraggableItem prefab;
        [SerializeField] private ItemPreparationState preparationState;

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public DraggableItem Prefab => prefab;
        public ItemPreparationState PreparationState => preparationState;
    }
}
