using System;
using BrewRush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class BrewRushPlatingAuthoring
{
    [MenuItem("Tools/Brew Rush/Connect Second Plate Dock")]
    private static void Connect()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/FoodTruck.unity" || EditorApplication.isPlaying)
            throw new InvalidOperationException("Open FoodTruck in Edit Mode.");

        var source = GameObject.Find("Plating Station").GetComponent<PreparationStation>();
        var left = GameObject.Find("Plate Dock").GetComponent<ItemPlacementPoint>();
        var right = GameObject.Find("Food Staging").GetComponent<ItemPlacementPoint>();
        var sourceFood = GameObject.Find("Food On Plate").GetComponent<ItemPlacementPoint>();

        var stationObject = new GameObject("Plating Station Right");
        Undo.RegisterCreatedObjectUndo(stationObject, "Add second plating station");
        stationObject.transform.SetParent(source.transform.parent, false);
        stationObject.transform.position = right.transform.position;
        var station = Undo.AddComponent<PreparationStation>(stationObject);
        EditorUtility.CopySerialized(source, station);

        var targetObject = UnityEngine.Object.Instantiate(sourceFood.gameObject, stationObject.transform);
        Undo.RegisterCreatedObjectUndo(targetObject, "Add second food target");
        targetObject.name = "Food On Plate Right";
        targetObject.transform.position = right.transform.position + (sourceFood.transform.position - left.transform.position);
        var foodPoint = targetObject.GetComponent<ItemPlacementPoint>();
        var foodData = new SerializedObject(foodPoint);
        foodData.FindProperty("supportPoint").objectReferenceValue = right;
        foodData.FindProperty("interactionOwner").objectReferenceValue = station;
        foodData.ApplyModifiedProperties();

        var rightData = new SerializedObject(right);
        var plate = new SerializedObject(left).FindProperty("acceptedItems").GetArrayElementAtIndex(0).objectReferenceValue;
        var accepted = rightData.FindProperty("acceptedItems");
        int index = accepted.arraySize;
        accepted.InsertArrayElementAtIndex(index);
        accepted.GetArrayElementAtIndex(index).objectReferenceValue = plate;
        rightData.FindProperty("interactionOwner").objectReferenceValue = station;
        rightData.FindProperty("displayName").stringValue = "Right Plate Dock";
        rightData.ApplyModifiedProperties();
        Undo.RecordObject(right.gameObject, "Name right plate dock");
        right.gameObject.name = "Plate Dock Right";

        var stationData = new SerializedObject(station);
        var slots = stationData.FindProperty("slots");
        slots.GetArrayElementAtIndex(0).objectReferenceValue = right;
        slots.GetArrayElementAtIndex(1).objectReferenceValue = foodPoint;
        stationData.ApplyModifiedProperties();

        var gameData = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<GameManager>());
        var stations = gameData.FindProperty("stationsAndDispensers");
        index = stations.arraySize;
        stations.InsertArrayElementAtIndex(index);
        stations.GetArrayElementAtIndex(index).objectReferenceValue = station;
        gameData.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
