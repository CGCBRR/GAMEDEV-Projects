using System;
using System.Linq;
using System.Reflection;
using BrewRush;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class BrewRushPlatingCheck
{
    [MenuItem("Tools/Brew Rush/Check Plate Docks")]
    private static void Check()
    {
        var left = GameObject.Find("Plate Dock").GetComponent<ItemPlacementPoint>();
        var right = (GameObject.Find("Plate Dock Right") ?? GameObject.Find("Food Staging"))
            .GetComponent<ItemPlacementPoint>();
        var food = GameObject.Find("Food On Plate").GetComponent<ItemPlacementPoint>();
        var plate = (ItemDefinition)new SerializedObject(left).FindProperty("acceptedItems")
            .GetArrayElementAtIndex(0).objectReferenceValue;
        Verify("both empty plates fit at once", () =>
        {
            var first = Lift(plate);
            var second = Lift(plate);
            try
            {
                Require(Drop(first, left) && Drop(second, right), "Both holders must accept a plate");
                Require(left.Occupant == first && right.Occupant == second, "Both plates must remain in place");
            }
            finally
            {
                Object.DestroyImmediate(first.gameObject);
                Object.DestroyImmediate(second.gameObject);
            }
        });
        Verify("white plate stays visible when placed", () =>
        {
            var item = Lift(plate);
            try
            {
                Require(Drop(item, left), "Could not place a plate");
                Call(typeof(ItemPlacementPoint), food, "LateUpdate");
                var marker = (Renderer)new SerializedObject(food).FindProperty("indicator").objectReferenceValue;
                Require(marker == null || !marker.enabled, "The teal food marker covers the white plate");
                Require(item.GetComponentsInChildren<Renderer>().Any(renderer => renderer.enabled), "Plate mesh is hidden");
                Require(food.GetComponent<Collider>().enabled, "Hot food must still be accepted");
            }
            finally
            {
                Object.DestroyImmediate(item.gameObject);
                Call(typeof(ItemPlacementPoint), food, "LateUpdate");
            }
        });
    }

    [MenuItem("Tools/Brew Rush/Open Truck for Plate Check")]
    private static void OpenTruck()
    {
        Require(EditorApplication.isPlaying, "Enter Play Mode first");
        Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
            .Single(button => button.GetComponentInChildren<TMPro.TMP_Text>().text == "Start Shift")
            .onClick.Invoke();
    }

    [MenuItem("Tools/Brew Rush/Stage Both Plates")]
    private static void StagePlates()
    {
        Verify("both white plates stay visible in Play Mode", () =>
        {
            Require(EditorApplication.isPlaying, "Enter Play Mode first");
            Object.FindFirstObjectByType<GameManager>().BeginShift();
            foreach (string name in new[] { "Plate Dock", "Plate Dock Right" })
            {
                var dock = GameObject.Find(name).GetComponent<ItemPlacementPoint>();
                var plate = (ItemDefinition)new SerializedObject(dock).FindProperty("acceptedItems")
                    .GetArrayElementAtIndex(name == "Plate Dock" ? 0 : 4).objectReferenceValue;
                PlaceFromAim(Lift(plate), dock);
            }
            foreach (string name in new[] { "Food On Plate", "Food On Plate Right" })
            {
                var target = GameObject.Find(name).GetComponent<ItemPlacementPoint>();
                Call(typeof(ItemPlacementPoint), target, "LateUpdate");
                var marker = (Renderer)new SerializedObject(target).FindProperty("indicator").objectReferenceValue;
                Require(!marker.enabled, "Idle marker must stay hidden on " + name);
                Require(target.GetComponent<Collider>().enabled, name + " must accept food");
                Call(typeof(ItemPlacementPoint), target, "SetPreview", true, true);
                Require(marker.enabled, "Compatible food must highlight " + name);
                Call(typeof(ItemPlacementPoint), target, "SetPreview", false, false);
                Require(!marker.enabled, "After release, hide the marker on " + name);
            }
        });
    }

    [MenuItem("Tools/Brew Rush/Plate Both Pastries")]
    private static void PlatePastries()
    {
        Verify("toast and croissant plate independently", () =>
        {
            Require(EditorApplication.isPlaying, "Enter Play Mode first");
            var targetNames = new[] { "Food On Plate", "Food On Plate Right" };
            var outputs = new ItemPlacementPoint[2];
            for (int i = 0; i < targetNames.Length; i++)
            {
                var target = GameObject.Find(targetNames[i]).GetComponent<ItemPlacementPoint>();
                var data = new SerializedObject(target);
                var hotFood = (ItemDefinition)data.FindProperty("acceptedItems").GetArrayElementAtIndex(i).objectReferenceValue;
                outputs[i] = (ItemPlacementPoint)data.FindProperty("supportPoint").objectReferenceValue;
                PlaceFromAim(Lift(hotFood), target);
            }
            foreach (string name in new[] { "Plating Station", "Plating Station Right" })
            {
                var station = GameObject.Find(name).GetComponent<PreparationStation>();
                Call(typeof(PreparationStation), station, "TryStart");
                Call(typeof(PreparationStation), station, "Advance", .2f);
            }
            Require(outputs[0].Occupant?.Definition.Id == "toast", "Left plate must make toast");
            Require(outputs[1].Occupant?.PreparationState == ItemPreparationState.FinishedProduct &&
                outputs[1].Occupant.Definition.DisplayName.IndexOf("croissant", StringComparison.OrdinalIgnoreCase) >= 0,
                "Right plate must make a plated croissant");
        });
    }

    private static void PlaceFromAim(DraggableItem item, ItemPlacementPoint expected)
    {
        var drag = Object.FindFirstObjectByType<PlayerItemDrag>();
        var held = typeof(PlayerItemDrag).GetField("heldItem", BindingFlags.Instance | BindingFlags.NonPublic);
        var position = expected.transform.position;
        var eye = new Vector3(position.x, 2.15f, -.05f);
        held.SetValue(drag, item);
        try
        {
            Physics.SyncTransforms();
            var ray = new Ray(eye, (position + Vector3.up * .022f - eye).normalized);
            var target = (ItemPlacementPoint)Call(typeof(PlayerItemDrag), drag, "FindDropTarget", ray);
            Require(target == expected, "Could not aim at " + expected.name);
            Require(Drop(item, target), "Could not place " + item.Definition.DisplayName + " on " + expected.name);
        }
        finally
        {
            held.SetValue(drag, null);
        }
    }

    private static void Verify(string test, Action action)
    {
        try { action(); Debug.Log("Plating PASS - " + test); }
        catch (Exception e) { Debug.LogWarning("Plating FAIL - " + test + ": " + e.GetBaseException().Message); }
    }

    private static DraggableItem Lift(ItemDefinition definition)
    {
        var item = Object.Instantiate(definition.Prefab, new Vector3(0, 100, 0), Quaternion.identity);
        if (!EditorApplication.isPlaying)
            Call(typeof(DraggableItem), item, "Awake");
        Require((bool)Call(typeof(DraggableItem), item, "BeginDrag"), "Cannot lift " + definition.DisplayName);
        return item;
    }

    private static bool Drop(DraggableItem item, ItemPlacementPoint point)
    {
        Physics.SyncTransforms();
        var placed = (bool)Call(typeof(PlayerItemDrag), null, "TryDrop", item, point);
        Call(typeof(DraggableItem), item, "EndDrag", placed);
        return placed;
    }

    private static object Call(Type owner, object target, string method, params object[] args) =>
        owner.GetMethod(method, BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(target, args);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
