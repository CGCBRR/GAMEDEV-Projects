using System;
using System.Linq;
using BrewRush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal static class BrewRushPolishPass
{
    private const string Models = "Assets/Models/CozyPark/";
    private const string Art = "Assets/Materials/CozyPark/";
    private const string Jazz = "Assets/Resources/BrewRushAudio/Jazz Brunch.mp3";

    [MenuItem("Tools/Brew Rush/Apply Lakeside Park")]
    private static void ApplyPark()
    {
        if (EditorSceneManager.GetActiveScene().name != "FoodTruck")
            throw new InvalidOperationException("Open FoodTruck before applying the park.");

        string[] models = { "nature/tree_oak.fbx", "nature/tree_fat.fbx", "nature/tree_default.fbx",
            "nature/tree_tall.fbx", "nature/plant_bushLarge.fbx", "nature/plant_bushDetailed.fbx",
            "nature/flower_purpleA.fbx", "nature/flower_redA.fbx", "nature/flower_yellowA.fbx",
            "nature/rock_largeC.fbx", "furniture/bench.fbx", "furniture/tableCross.fbx",
            "city/city-a.obj", "city/city-c.obj", "city/city-e.obj" };
        RequireModels(models);
        if (!AssetDatabase.IsValidFolder(Art.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Materials", "CozyPark");

        Transform outdoors = GameObject.Find("Outdoor Environment").transform;
        if (outdoors.Find("Lakeside Park") != null)
            throw new InvalidOperationException("Lakeside Park already exists.");
        Transform park = Group(outdoors, "Lakeside Park");
        Transform trees = Group(park, "Cherry Blossom Grove");
        Transform garden = Group(park, "Lakeside Planting");
        Transform skyline = Group(park, "City Across the Lake");
        Transform furniture = Group(park, "Park Furniture");

        Material petal = Material("Cherry Petal", new Color32(247, 165, 186, 255));
        Material pink = Material("Cherry Blossom", new Color32(230, 129, 162, 255));
        Material blush = Material("Blush Blossom", new Color32(255, 191, 209, 255));
        Material bark = Material("Cherry Bark", new Color32(125, 91, 79, 255));
        Material oak = Material("Oiled Oak", new Color32(176, 125, 85, 255), .22f);
        Material pebble = Material("Warm Stone Path", new Color32(217, 195, 165, 255));
        Material paving = Material("Cycle Lane", new Color32(178, 149, 137, 255));
        Material water = Material("Blue Green Lake", new Color32(104, 164, 176, 255), .53f);
        Material green = Material("New Growth", new Color32(129, 161, 99, 255));
        Material shore = Material("Spring Meadow", new Color32(154, 179, 114, 255));
        Material foliage = Material("Pale Green Leaves", new Color32(176, 187, 110, 255));

        outdoors.Find("Trees").gameObject.SetActive(false);
        outdoors.Find("Distant Mountains").gameObject.SetActive(false);
        outdoors.Find("Grass Field").GetComponent<Renderer>().sharedMaterial = shore;
        Transform previousPark = outdoors.Find("Countryside Art");
        previousPark.gameObject.SetActive(false);
        Transform lake = Group(park, "Lake and Pebble Shore");
        foreach (string part in new[] { "Pale Pebble Shore", "Sage Lake Edge", "Countryside Lake", "Lake Surface Highlights" })
        {
            GameObject copy = UnityEngine.Object.Instantiate(previousPark.Find(part).gameObject, lake);
            copy.name = part;
            if (part == "Countryside Lake")
                copy.GetComponent<Renderer>().sharedMaterial = water;
            if (part == "Lake Surface Highlights")
                AddMotion(copy.transform, null, .08f, 0f, 0f, .16f, new Vector3(1f, 0f, .3f));
        }
        lake.localPosition = new Vector3(17f, 0f, -2f);
        lake.localScale = new Vector3(1.3f, 1f, .93f);
        Transform entrance = outdoors.Find("Pathway/Path to Truck");
        entrance.localPosition = new Vector3(.68f, .006f, -7.1f);
        entrance.localScale = new Vector3(2.5f, .012f, 6.5f);
        entrance.GetComponent<Renderer>().sharedMaterial = pebble;

        Ribbon(park, "Lakeside Walk", .028f, -8.65f, 2.4f, pebble);
        Ribbon(park, "Cycling Lane", .025f, -11.85f, 1.75f, paving);
        Ribbon(park, "Cycling Lane Edge", .029f, -12.69f, .05f, pebble);
        Ribbon(park, "Walk Border", .030f, -7.48f, .08f, oak);

        Vector3[] springTrees = { new(-5.7f,0,-6.3f), new(5.0f,0,-7.1f),
            new(-11f,0,-11.5f), new(11.3f,0,-12.7f), new(-15f,0,-21f), new(16f,0,-23f) };
        for (int i = 0; i < springTrees.Length; i++)
        {
            Transform tree = Place(trees, i % 2 == 0 ? "nature/tree_oak.fbx" : "nature/tree_fat.fbx",
                $"Cherry Blossom {i + 1}", springTrees[i], i < 2 ? 5.05f : 4.65f, 37f * i);
            foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
            {
                var palette = renderer.sharedMaterials.Select(material =>
                    IsFoliage(material) ? (i % 3 == 0 ? blush : pink) : bark).ToArray();
                renderer.sharedMaterials = palette;
            }
            AddMotion(tree, null, 0f, 1.1f, i * .12f, .17f);
            if (i < 4)
                Fall(trees, $"Blossoms {i + 1}", springTrees[i] + new Vector3(0f, 4.1f, 0f), petal, .22f, 3.8f);
        }

        var random = new System.Random(372);
        for (int i = 0; i < 19; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (14f + (float)random.NextDouble() * 14f);
            float z = -7f - (float)random.NextDouble() * 29f;
            Place(garden, i % 3 == 0 ? "nature/tree_tall.fbx" : "nature/tree_default.fbx",
                "Park Tree", new Vector3(x, 0, z), 3.2f + 2.6f * (float)random.NextDouble(), i * 33f);
        }
        for (int i = 0; i < 36; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (3.8f + (float)random.NextDouble() * 14f);
            float z = i < 19 ? -5.7f - (float)random.NextDouble() * 1.4f : -14.8f - (float)random.NextDouble() * 2.4f;
            string[] flowers = { "flower_purpleA", "flower_redA", "flower_yellowA" };
            string plant = i % 4 == 0 ? "plant_bushDetailed" : (i % 7 == 0 ? "plant_bushLarge" : flowers[i % 3]);
            var planting = Place(garden, "nature/" + plant + ".fbx", "Shore Planting", new Vector3(x,0,z),
                plant.StartsWith("plant") ? .72f : .36f, i * 41f);
            if (plant.StartsWith("plant"))
                SetMaterial(planting, green);
        }
        for (int i = 0; i < 6; i++)
        {
            float x = -11f + i * 4.7f;
            Place(garden, "nature/rock_largeC.fbx", "Shore Stone", new Vector3(x, 0, -15.9f + Mathf.Abs(x) * -.14f),
                .41f + i % 3 * .13f, i * 24f);
        }
        Fall(garden, " drifting leaves", new Vector3(11, 4, -13), foliage, .45f, 2.6f);

        Place(furniture, "furniture/bench.fbx", "West Bench", new Vector3(-5.9f,0,-10.1f), .73f, 180f);
        Place(furniture, "furniture/bench.fbx", "Lake Bench", new Vector3(4.5f,0,-13.7f), .73f, 180f);
        Place(furniture, "furniture/bench.fbx", "East Bench", new Vector3(10f,0,-13.7f), .73f, 195f);
        Place(furniture, "furniture/tableCross.fbx", "Picnic Table", new Vector3(-9.8f,0,-14.2f), .8f, 20f);
        Place(furniture, "furniture/tableCross.fbx", "Picnic Table", new Vector3(9.1f,0,-8.6f), .8f, 70f);

        string[] towers = { "city/city-a.obj", "city/city-c.obj", "city/city-e.obj" };
        for (int i = 0; i < 15; i++)
        {
            string tower = towers[i % 3];
            float x = -38f + i * 5.55f;
            float z = -48f - (float)random.NextDouble() * 9f;
            var building = Place(skyline, tower, $"Skyline {i + 1}", new Vector3(x, 0, z),
                5.1f + (float)random.NextDouble() * 5.3f + (i == 8 ? 2f : 0f), 90f * (i % 3));
            Material cityMaterial = Material("Skyline " + i % 3, new Color32(176, 186, 202, 255), .13f,
                AssetDatabase.LoadAssetAtPath<Texture2D>(Models + tower.Replace(".obj", "-0.png")));
            SetMaterial(building, cityMaterial);
        }

        var sun = GameObject.Find("Sun").GetComponent<Light>();
        sun.transform.rotation = Quaternion.Euler(36f, 310f, 0f);
        sun.color = new Color32(255, 228, 197, 255);
        sun.intensity = 1.75f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .76f;
        var fill = GameObject.Find("Interior Fill").GetComponent<Light>();
        fill.color = new Color32(255, 225, 182, 255);
        fill.intensity = 1.1f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color32(192, 210, 223, 255);
        RenderSettings.ambientEquatorColor = new Color32(160, 169, 151, 255);
        RenderSettings.ambientGroundColor = new Color32(116, 127, 106, 255);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color32(186, 207, 220, 255);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 17f;
        RenderSettings.fogEndDistance = 100f;
        AddVolume(park);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Brew Rush lakeside park saved.");
    }

    [MenuItem("Tools/Brew Rush/Apply Truck Visuals")]
    private static void ApplyTruck()
    {
        if (EditorSceneManager.GetActiveScene().name != "FoodTruck")
            throw new InvalidOperationException("Open FoodTruck before applying truck visuals.");

        RequireModels("furniture/kitchenCabinetDrawer.fbx", "furniture/kitchenCabinetUpper.fbx",
            "furniture/pottedPlant.fbx", "furniture/kitchenCoffeeMachine.fbx",
            "food/plate.fbx", "food/bread.fbx", "food/croissant.fbx", "food/carton.fbx", "food/cup.fbx");
        Transform interior = GameObject.Find("Food Truck/Interior Art").transform;
        if (interior.Find("Cafe Furnishings") != null)
            throw new InvalidOperationException("Cafe Furnishings already exist.");
        Transform furnishings = Group(interior, "Cafe Furnishings");
        Material oak = Material("Oiled Oak", new Color32(176, 125, 85, 255), .22f);
        foreach (string counter in new[] { "Wooden Service Counter", "Preparation Countertop", "Plating Countertop" })
            GameObject.Find(counter).GetComponent<Renderer>().sharedMaterial = oak;

        var station = GameObject.Find("Espresso Machine").transform;
        var casing = station.Find("Espresso Machine Housing");
        if (casing != null && casing.TryGetComponent(out Renderer old))
        {
            Bounds envelope = old.bounds;
            var display = Place(station, "furniture/kitchenCoffeeMachine.fbx", "Espresso Machine Model",
                Vector3.zero, envelope.size.y, 180f);
            Fit(display, envelope);
            old.enabled = false;
        }
        for (int i = 0; i < 4; i++)
        {
            float x = -2.92f + i * 1.18f;
            var drawer = Place(furnishings, "furniture/kitchenCabinetDrawer.fbx", "Oak Drawer Front",
                Vector3.zero, .72f, 180f);
            Fit(drawer, new Bounds(new Vector3(x, .995f, .875f), new Vector3(1.12f,.76f,.09f)));
        }
        Place(furnishings, "furniture/pottedPlant.fbx", "Potted Herb", new Vector3(-3.2f,1.5f,1.51f), .29f, 35f);
        Place(furnishings, "furniture/pottedPlant.fbx", "Window Plant", new Vector3(-2.96f,1.64f,-1.65f), .29f, 15f);
        Place(furnishings, "furniture/pottedPlant.fbx", "Window Plant", new Vector3(1.63f,1.64f,-1.67f), .27f, 40f);

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Models + "food/colormap.png");
        Material raw = Material("Pastry", Color.white, .12f, texture);
        Material toasted = Material("Golden Pastry", new Color32(245,196,136,255), .12f, texture);
        Material burnt = Material("Burnt Pastry", new Color32(105,66,45,255), .09f, texture);
        Material ivory = Material("Ivory Ceramic", new Color32(246,239,222,255), .43f);

        SwapFood("Bread", "bread", raw, false);
        SwapFood("Heated Bread", "bread", toasted, false);
        SwapFood("Burnt Bread", "bread", burnt, false);
        SwapFood("Toast", "bread", toasted, true);
        SwapFood("Croissant", "croissant", raw, false);
        SwapFood("Oven Ready Croissant", "croissant", toasted, false);
        SwapFood("Burnt Croissant", "croissant", burnt, false);
        SwapFood("Heated Croissant", "croissant", toasted, true);
        SwapFood("Empty Plate", "plate", ivory, false);
        SwapFood("Milk", "carton", raw, false);
        SwapFood("Empty Coffee Cup", "cup", ivory, false);

        var importer = (AudioImporter)AssetImporter.GetAtPath(Jazz);
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.Streaming;
        settings.preloadAudioData = false;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Brew Rush truck and item models saved.");
    }

    [MenuItem("Tools/Brew Rush/Refine Park Composition")]
    private static void RefinePark()
    {
        Transform park = GameObject.Find("Outdoor Environment/Lakeside Park").transform;
        Shader skyShader = Shader.Find("BrewRush/Lakeside Sky");
        if (skyShader == null || !skyShader.isSupported)
            throw new InvalidOperationException("Lakeside sky shader failed to import.");
        string skyPath = Art + "Lakeside Sky.mat";
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null)
        {
            sky = new Material(skyShader);
            AssetDatabase.CreateAsset(sky, skyPath);
        }
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        Camera camera = GameObject.Find("Player Camera").GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Skybox;

        Transform grove = park.Find("Cherry Blossom Grove");
        grove.Find("Cherry Blossom 1").localPosition = new Vector3(-6.35f, 0, -8.1f);
        grove.Find("Cherry Blossom 2").localPosition = new Vector3(5.8f, 0, -8.9f);
        grove.Find("Cherry Blossom 1").localScale = Vector3.one * .88f;
        grove.Find("Cherry Blossom 2").localScale = Vector3.one * .88f;
        grove.Find("Blossoms 1").localPosition = new Vector3(-5.5f, 3.8f, -8.2f);
        grove.Find("Blossoms 2").localPosition = new Vector3(4.7f, 3.8f, -8.9f);

        Transform skyline = park.Find("City Across the Lake");
        var towers = skyline.Cast<Transform>().ToArray();
        for (int i = 0; i < towers.Length; i++)
        {
            Transform tower = towers[i];
            tower.localPosition += new Vector3((i % 3 - 1) * 1.65f, 0, i % 3 == 0 ? -4f : 0f);
            if (i % 4 == 1 || i % 4 == 2)
                tower.localScale = new Vector3(1.45f, .55f + .08f * (i % 3), 1.28f);
        }
        Transform furniture = park.Find("Park Furniture");
        foreach (Transform bench in furniture)
            if (bench.name.Contains("Bench"))
                bench.localScale = new Vector3(1.95f, 1, 1);

        Transform garden = park.Find("Lakeside Planting");
        for (int i = 0; i < 10; i++)
        {
            float x = -26f + 5.7f * i;
            float z = -37f - (i % 3) * 2.2f;
            Place(garden, i % 2 == 0 ? "nature/tree_fat.fbx" : "nature/tree_oak.fbx",
                "Trees on Far Bank", new Vector3(x,0,z), 2.6f + .65f * (i % 4), i * 48f);
        }

        Material pollen = Material("Warm Sunlit Pollen", new Color32(255, 236, 175, 255));
        Fall(park, "Sunlit Pollen", new Vector3(.15f, 3.4f, -6.55f), pollen, .11f, .7f);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Brew Rush park composition refined.");
    }

    [MenuItem("Tools/Brew Rush/Verify Scene and Item References")]
    private static void Verify()
    {
        var issues = new System.Collections.Generic.List<string>();
        GameObject player = GameObject.Find("First Person Player");
        GameObject game = GameObject.Find("Game Manager");
        foreach (string typeName in new[] { "FirstPersonController", "PlayerInteractor", "PlayerItemDrag" })
            if (player.GetComponent(typeName) == null)
                issues.Add("Missing " + typeName);
        RequireReferences(player.GetComponent<FirstPersonController>(), issues, "view");
        RequireReferences(player.GetComponent<PlayerInteractor>(), issues, "viewCamera", "prompt");
        RequireReferences(game.GetComponent<GameManager>(), issues, "queue", "ledger", "intro", "timer", "phase");
        foreach (var point in UnityEngine.Object.FindObjectsByType<ItemPlacementPoint>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
            RequireReferences(point, issues, "indicator", "idleMaterial", "availableMaterial", "targetedMaterial");

        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Items" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var item = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<DraggableItem>();
            if (item == null || item.Definition == null || item.GetComponent<BoxCollider>() == null ||
                item.Definition.Prefab != item)
                issues.Add("Missing item links on " + path);
            count++;
        }

        foreach (string name in new[] { "Jazz Brunch", "Park Bed", "Distant Birds 1", "Distant Birds 2" })
            if (Resources.Load<AudioClip>("BrewRushAudio/" + name) == null)
                issues.Add("Missing imported audio " + name);

        var phases = new SerializedObject(game.GetComponent<GameManager>()).FindProperty("phases");
        float length = 0;
        for (int i = 0; i < phases.arraySize; i++)
            length += phases.GetArrayElementAtIndex(i).FindPropertyRelative("seconds").floatValue;
        if (!Mathf.Approximately(length, 360f))
            issues.Add("Shift length is " + length);

        Debug.Log($"Brew Rush audit checked {count} item prefabs, controls, placement references, audio and shift length. " +
            $"{issues.Count} findings. {string.Join(" | ", issues.Distinct())}");
    }

    private static void RequireReferences(UnityEngine.Object target,
        System.Collections.Generic.List<string> issues, params string[] fields)
    {
        if (target == null)
            return;
        var serialized = new SerializedObject(target);
        foreach (string field in fields)
            if (serialized.FindProperty(field)?.objectReferenceValue == null)
                issues.Add(target.name + "." + field);
    }

    private static void SwapFood(string prefabName, string model, Material material, bool plated)
    {
        string path = "Assets/Prefabs/Items/" + prefabName + ".prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform surface = plated ? root.transform.Find("Plated Food") : root.transform;
            var visuals = surface.GetComponentsInChildren<MeshRenderer>();
            if (visuals.Length == 0)
                throw new InvalidOperationException("Missing existing mesh bounds on " + prefabName);
            Bounds original = BoundsFor(visuals);
            Transform replacement = Place(surface, $"food/{model}.fbx", "Imported " + model,
                Vector3.zero, original.size.y, model == "bread" ? 0f : 24f);
            Fit(replacement, original);
            SetMaterial(replacement, material);
            foreach (var renderer in visuals)
                renderer.enabled = false;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void AddVolume(Transform parent)
    {
        var volume = Group(parent, "Afternoon Color").gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Art + "Afternoon.asset");
        var grading = profile.Add<ColorAdjustments>();
        grading.contrast.Override(4f);
        grading.saturation.Override(-7f);
        var bloom = profile.Add<Bloom>();
        bloom.intensity.Override(.16f);
        bloom.threshold.Override(1.35f);
        volume.sharedProfile = profile;
        var camera = GameObject.Find("Player Camera").GetComponent<Camera>();
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        EditorUtility.SetDirty(profile);
    }

    private static void Fall(Transform parent, string name, Vector3 position, Material material,
        float size, float rate)
    {
        Transform fall = Group(parent, name);
        fall.localPosition = position;
        var particles = fall.gameObject.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * .06f, size * .21f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
        main.maxParticles = 45;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.rateOverTime = rate;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(4.5f, .35f, 3.6f);
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(.07f, .35f);
        velocity.y = new ParticleSystem.MinMaxCurve(-.64f, -.39f);
        velocity.z = new ParticleSystem.MinMaxCurve(.02f, .23f);
        var spin = particles.rotationOverLifetime;
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-.8f, .8f);
        var noise = particles.noise;
        noise.enabled = true;
        noise.strength = .16f;
        noise.frequency = .45f;
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Petal Mesh.asset");
        if (mesh == null)
        {
            mesh = new Mesh { name = "Petal Mesh" };
            mesh.vertices = new[] { new Vector3(0, -.5f, 0), new Vector3(-.3f,-.05f,.05f),
                new Vector3(-.24f,.36f,0), new Vector3(0,.48f,-.04f), new Vector3(.3f,.30f,0),
                new Vector3(.29f,-.12f,.04f), new Vector3(0,0,-.1f) };
            mesh.triangles = new[] { 0,1,6, 1,2,6, 2,3,6, 3,4,6, 4,5,6, 5,0,6 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Art + "Petal Mesh.asset");
        }
        var renderer = fall.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = mesh;
        material.SetFloat("_Cull", 0f);
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void Ribbon(Transform parent, string name, float y, float z, float width, Material material)
    {
        const int segments = 36;
        var vertices = new Vector3[(segments + 1) * 2];
        var indices = new int[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            float x = Mathf.Lerp(-29f, 29f, i / (float)segments);
            float curve = Mathf.Cos(x * .13f) * .85f - Mathf.Abs(x) * .054f;
            vertices[i * 2] = new Vector3(x, y, z + curve - width / 2f);
            vertices[i * 2 + 1] = new Vector3(x, y, z + curve + width / 2f);
            if (i == segments)
                continue;
            int k = i * 2;
            int t = i * 6;
            indices[t] = k;
            indices[t + 1] = k + 1;
            indices[t + 2] = k + 2;
            indices[t + 3] = k + 1;
            indices[t + 4] = k + 3;
            indices[t + 5] = k + 2;
        }
        var mesh = new Mesh { name = name, vertices = vertices, triangles = indices };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, Art + name + ".asset");
        GameObject path = Group(parent, name).gameObject;
        path.AddComponent<MeshFilter>().sharedMesh = mesh;
        path.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void AddMotion(Transform target, Vector3[] points, float bob, float sway,
        float phase, float frequency, Vector3 drift = default)
    {
        var motion = new SerializedObject(target.gameObject.AddComponent<ParkMotion>());
        motion.FindProperty("bobHeight").floatValue = drift == Vector3.zero ? bob : 0f;
        motion.FindProperty("swayDegrees").floatValue = sway;
        motion.FindProperty("frequency").floatValue = frequency;
        motion.FindProperty("startOffset").floatValue = phase;
        motion.FindProperty("drift").vector3Value = drift * bob;
        if (points != null)
        {
            SerializedProperty path = motion.FindProperty("waypoints");
            path.arraySize = points.Length;
            for (int i = 0; i < points.Length; i++)
                path.GetArrayElementAtIndex(i).vector3Value = points[i];
        }
        motion.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool IsFoliage(Material material)
    {
        if (material == null)
            return true;
        Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
        return color.g > color.r * 1.075f || material.name.Contains("leaf", StringComparison.OrdinalIgnoreCase)
            || material.name.Contains("green", StringComparison.OrdinalIgnoreCase);
    }

    private static Transform Group(Transform parent, string name)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static Transform Place(Transform parent, string asset, string name, Vector3 floor,
        float height, float rotation)
    {
        Transform holder = Group(parent, name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Models + asset), holder);
        model.transform.localRotation = Quaternion.Euler(0, rotation, 0);
        Bounds bounds = BoundsFor(model.GetComponentsInChildren<Renderer>());
        model.transform.localScale *= height / Mathf.Max(bounds.size.y, .001f);
        bounds = BoundsFor(model.GetComponentsInChildren<Renderer>());
        model.transform.position += holder.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        holder.localPosition = floor;
        return holder;
    }

    private static void Fit(Transform target, Bounds envelope)
    {
        Bounds bounds = BoundsFor(target.GetComponentsInChildren<Renderer>());
        target.localScale = Vector3.Scale(target.localScale, new Vector3(
            envelope.size.x / Mathf.Max(.001f, bounds.size.x),
            envelope.size.y / Mathf.Max(.001f, bounds.size.y),
            envelope.size.z / Mathf.Max(.001f, bounds.size.z)));
        target.position += envelope.center - BoundsFor(target.GetComponentsInChildren<Renderer>()).center;
    }

    private static Bounds BoundsFor(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1))
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static Material Material(string name, Color tint, float smoothness = .12f, Texture2D texture = null)
    {
        string path = Art + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Smoothness", smoothness);
        if (texture != null)
            material.SetTexture("_BaseMap", texture);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void SetMaterial(Transform root, Material material)
    {
        foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
    }

    private static void RequireModels(params string[] paths)
    {
        foreach (string path in paths)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Models + path) == null)
                throw new InvalidOperationException("Could not load model " + path);
    }
}
