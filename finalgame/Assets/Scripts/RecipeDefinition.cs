using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrewRush
{
    [CreateAssetMenu(menuName = "Brew Rush/Recipe")]
    public sealed class RecipeDefinition : ScriptableObject
    {
        [Serializable]
        public struct Ingredient
        {
            [SerializeField] private ItemDefinition item;
            [SerializeField, Min(1)] private int quantity;

            public ItemDefinition Item => item;
            public int Quantity => quantity;
        }

        [SerializeField] private Ingredient[] ingredients = Array.Empty<Ingredient>();
        [SerializeField] private ItemDefinition result;
        [SerializeField, Min(0)] private int price;

        public IReadOnlyList<Ingredient> Ingredients => ingredients;
        public ItemDefinition Result => result;
        public int Price => price;
    }
}
