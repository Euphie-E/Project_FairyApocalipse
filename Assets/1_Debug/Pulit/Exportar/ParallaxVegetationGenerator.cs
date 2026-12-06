using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[DisallowMultipleComponent]
public class ParallaxVegetationGenerator : MonoBehaviour
{
    [Serializable]
    public class VegetationCategory
    {
        public string categoryName = "Vegetation";
        public bool enabled = true;

        [Header("Prefabs")]
        public GameObject[] prefabs;

        [Header("Distribution")]
        [Min(0)] public int quantity = 300;
        [Min(0)] public float minSpacing = 4f;

        [Range(0, 90)]
        public float maxSlope = 45f;

        public float heightOffset = 0f;

        [Header("Scale and Rotation")]
        public Vector2 scaleRange = new Vector2(0.8f, 1.5f);
        public bool randomRotation = true;
        public bool alignToGround = false;

        [Header("Natural Distribution")]
        [Range(0, 1)]
        public float clusterStrength = 0.6f;

        [Min(0.001f)]
        public float noiseScale = 0.025f;

        [Header("Culling")]
        [Tooltip("0 = Disabled. 0.01 = 1% of screen height.")]
        [Range(0f, 0.15f)]
        public float cullingThreshold = 0f;
    }

    [Header("Ground")]
    public GameObject[] groundObjects;

    [Header("Generation Area")]
    public Vector2 areaSize = new Vector2(200f, 200f);
    public int seed = 12345;

    [Min(1)]
    public int attemptsPerObject = 20;

    [Header("Organization")]
    [Min(1)]
    public float chunkSize = 50f;

    [Tooltip("Empty = preserve original prefab layers.")]
    public string targetLayer = "";

    [Header("Optimization")]
    public bool removeColliders = true;
    public bool removeRigidbodies = true;
    public bool removeScripts = true;
    public bool removeAnimators = true;

    public bool disableCastShadows = true;
    public bool disableReceiveShadows = false;
    public bool disableLightProbes = false;
    public bool disableReflectionProbes = true;

    [Header("Vegetation Categories")]
    public VegetationCategory[] categories =
    {
        new VegetationCategory
        {
            categoryName = "Trees",
            quantity = 300,
            minSpacing = 8f,
            scaleRange = new Vector2(0.8f, 2f)
        },

        new VegetationCategory
        {
            categoryName = "Bushes",
            quantity = 400,
            minSpacing = 3f,
            cullingThreshold = 0.015f
        },

        new VegetationCategory
        {
            categoryName = "Rocks",
            quantity = 200,
            minSpacing = 5f,
            scaleRange = new Vector2(0.8f, 3f),
            cullingThreshold = 0.005f
        },

        new VegetationCategory
        {
            categoryName = "SmallPlants",
            quantity = 500,
            minSpacing = 2f,
            cullingThreshold = 0.025f
        }
    };

    private const string GeneratedRootName =
        "__GeneratedVegetation";

#if UNITY_EDITOR

    private class GroundSurface
    {
        public Collider collider;
        public Bounds bounds;
    }

    // ==========================================
    // GENERATION
    // ==========================================

    [ContextMenu("Generate Vegetation")]
    public void Generate()
    {
        if (Application.isPlaying)
            return;

        if (groundObjects == null || groundObjects.Length == 0)
        {
            Debug.LogWarning("Assign the ground objects first.", this);
            return;
        }

        int layer = string.IsNullOrWhiteSpace(targetLayer)
            ? -1
            : LayerMask.NameToLayer(targetLayer);

        if (layer == -1 && !string.IsNullOrWhiteSpace(targetLayer))
        {
            Debug.LogError("Target layer does not exist.", this);
            return;
        }

        List<GameObject> temporaryObjects =
            new List<GameObject>();

        List<GroundSurface> surfaces =
            new List<GroundSurface>();

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName("Generate Parallax Vegetation");

        try
        {
            CreateTemporarySurfaces(temporaryObjects, surfaces);

            Physics.SyncTransforms();

            surfaces.RemoveAll(surface =>
                surface.collider == null ||
                surface.collider.bounds.size.sqrMagnitude <= 0f);

            if (surfaces.Count == 0)
            {
                Debug.LogWarning("No valid ground surfaces found.", this);
                return;
            }

            float highestPoint = float.NegativeInfinity;
            float lowestPoint = float.PositiveInfinity;

            foreach (GroundSurface surface in surfaces)
            {
                surface.bounds = surface.collider.bounds;

                highestPoint = Mathf.Max(
                    highestPoint,
                    surface.bounds.max.y
                );

                lowestPoint = Mathf.Min(
                    lowestPoint,
                    surface.bounds.min.y
                );
            }

            float rayHeight = highestPoint + 10f;
            float rayDistance = rayHeight - lowestPoint + 10f;

            ClearInternal();

            Transform root = CreateContainer(
                GeneratedRootName,
                transform
            );

            System.Random random = new System.Random(seed);

            int totalGenerated = 0;

            if (categories != null)
            {
                foreach (VegetationCategory category in categories)
                {
                    if (category == null || !category.enabled)
                        continue;

                    if (category.prefabs == null ||
                        category.prefabs.Length == 0)
                        continue;

                    totalGenerated += GenerateCategory(
                        category,
                        root,
                        surfaces,
                        random,
                        rayHeight,
                        rayDistance,
                        layer
                    );
                }
            }

            EditorSceneManager.MarkSceneDirty(gameObject.scene);

            Debug.Log(
                $"Parallax generated: {totalGenerated} objects.",
                this
            );
        }
        finally
        {
            foreach (GameObject temporary in temporaryObjects)
            {
                if (temporary != null)
                    DestroyImmediate(temporary);
            }

            Undo.CollapseUndoOperations(undoGroup);
        }
    }

    // ==========================================
    // TEMPORARY GROUND COLLIDERS
    // ==========================================

    private void CreateTemporarySurfaces(
        List<GameObject> temporaryObjects,
        List<GroundSurface> surfaces)
    {
        HashSet<MeshFilter> processedMeshes =
            new HashSet<MeshFilter>();

        HashSet<Terrain> processedTerrains =
            new HashSet<Terrain>();

        foreach (GameObject ground in groundObjects)
        {
            if (ground == null || !ground.activeInHierarchy)
                continue;

            foreach (MeshFilter filter in
                     ground.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null ||
                    !processedMeshes.Add(filter))
                    continue;

                GameObject temporary =
                    new GameObject("__TemporaryGroundCollider");

                temporaryObjects.Add(temporary);

                temporary.transform.SetParent(
                    filter.transform,
                    false
                );

                MeshCollider collider =
                    temporary.AddComponent<MeshCollider>();

                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;

                surfaces.Add(new GroundSurface
                {
                    collider = collider
                });
            }

            foreach (Terrain terrain in
                     ground.GetComponentsInChildren<Terrain>())
            {
                if (terrain.terrainData == null ||
                    !processedTerrains.Add(terrain))
                    continue;

                GameObject temporary =
                    new GameObject("__TemporaryTerrainCollider");

                temporaryObjects.Add(temporary);

                temporary.transform.SetParent(
                    terrain.transform,
                    false
                );

                TerrainCollider collider =
                    temporary.AddComponent<TerrainCollider>();

                collider.terrainData = terrain.terrainData;

                surfaces.Add(new GroundSurface
                {
                    collider = collider
                });
            }
        }
    }

    // ==========================================
    // CATEGORY GENERATION
    // ==========================================

    private int GenerateCategory(
        VegetationCategory category,
        Transform root,
        List<GroundSurface> surfaces,
        System.Random random,
        float rayHeight,
        float rayDistance,
        int layer)
    {
        List<GameObject> validPrefabs = new List<GameObject>();

        foreach (GameObject prefab in category.prefabs)
        {
            if (prefab != null)
                validPrefabs.Add(prefab);
        }

        if (validPrefabs.Count == 0 || category.quantity <= 0)
            return 0;

        Transform categoryRoot = CreateContainer(
            category.categoryName,
            root
        );

        Dictionary<Vector2Int, Transform> chunks =
            new Dictionary<Vector2Int, Transform>();

        Dictionary<Vector2Int, List<Vector3>> spatialGrid =
            new Dictionary<Vector2Int, List<Vector3>>();

        int generated = 0;
        int attempts = 0;

        int maxAttempts =
            category.quantity * Mathf.Max(1, attemptsPerObject);

        float noiseOffsetX = RandomRange(random, 0f, 1000f);
        float noiseOffsetZ = RandomRange(random, 0f, 1000f);

        while (generated < category.quantity &&
               attempts < maxAttempts)
        {
            attempts++;

            float x = transform.position.x +
                RandomRange(
                    random,
                    -Mathf.Abs(areaSize.x) * 0.5f,
                    Mathf.Abs(areaSize.x) * 0.5f
                );

            float z = transform.position.z +
                RandomRange(
                    random,
                    -Mathf.Abs(areaSize.y) * 0.5f,
                    Mathf.Abs(areaSize.y) * 0.5f
                );

            Vector3 origin = new Vector3(x, rayHeight, z);

            // Natural vegetation clusters.
            float noise = Mathf.PerlinNoise(
                x * category.noiseScale + noiseOffsetX,
                z * category.noiseScale + noiseOffsetZ
            );

            float clusterProbability = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.InverseLerp(0.3f, 0.75f, noise)
            );

            float probability = Mathf.Lerp(
                1f,
                clusterProbability,
                category.clusterStrength
            );

            if (random.NextDouble() > probability)
                continue;

            // Ground detection.
            if (!FindGround(
                    origin,
                    rayDistance,
                    surfaces,
                    out RaycastHit hit))
                continue;

            float slope = Vector3.Angle(
                hit.normal,
                Vector3.up
            );

            if (slope > category.maxSlope)
                continue;

            Vector3 position = hit.point;

            position.y += category.heightOffset;

            // Minimum spacing inside this category.
            if (!HasMinimumSpacing(
                    position,
                    category.minSpacing,
                    spatialGrid))
                continue;

            GameObject prefab = validPrefabs[
                random.Next(validPrefabs.Count)
            ];

            Transform chunk = GetChunk(
                position,
                categoryRoot,
                chunks
            );

            GameObject instance = Instantiate(
                prefab,
                chunk
            );

            instance.name = prefab.name;

            instance.transform.position = position;

            float rotationY = category.randomRotation
                ? RandomRange(random, 0f, 360f)
                : 0f;

            Quaternion rotation =
                Quaternion.Euler(0f, rotationY, 0f) *
                prefab.transform.localRotation;

            if (category.alignToGround)
            {
                rotation =
                    Quaternion.FromToRotation(
                        Vector3.up,
                        hit.normal
                    ) * rotation;
            }

            instance.transform.rotation = rotation;

            float scale = RandomRange(
                random,
                Mathf.Max(0.01f, Mathf.Min(
                    category.scaleRange.x,
                    category.scaleRange.y
                )),
                Mathf.Max(0.01f, Mathf.Max(
                    category.scaleRange.x,
                    category.scaleRange.y
                ))
            );

            instance.transform.localScale =
                prefab.transform.localScale * scale;

            OptimizeInstance(instance, category, layer);

            Undo.RegisterCreatedObjectUndo(
                instance,
                "Generate Vegetation"
            );

            RegisterPosition(
                position,
                category.minSpacing,
                spatialGrid
            );

            generated++;
        }

        Debug.Log(
            $"{category.categoryName}: " +
            $"{generated}/{category.quantity} generated.",
            this
        );

        return generated;
    }

    // ==========================================
    // GROUND DETECTION
    // ==========================================

    private bool FindGround(
        Vector3 origin,
        float distance,
        List<GroundSurface> surfaces,
        out RaycastHit bestHit)
    {
        bestHit = default;

        bool found = false;
        float bestDistance = float.PositiveInfinity;

        Ray ray = new Ray(origin, Vector3.down);

        foreach (GroundSurface surface in surfaces)
        {
            Bounds bounds = surface.bounds;

            if (origin.x < bounds.min.x ||
                origin.x > bounds.max.x ||
                origin.z < bounds.min.z ||
                origin.z > bounds.max.z)
                continue;

            if (surface.collider.Raycast(
                    ray,
                    out RaycastHit hit,
                    distance))
            {
                if (hit.distance < bestDistance)
                {
                    bestHit = hit;
                    bestDistance = hit.distance;
                    found = true;
                }
            }
        }

        return found;
    }

    // ==========================================
    // SPATIAL GRID
    // ==========================================

    private Vector2Int GetGridPosition(
        Vector3 position,
        float cellSize)
    {
        return new Vector2Int(
            Mathf.FloorToInt(position.x / cellSize),
            Mathf.FloorToInt(position.z / cellSize)
        );
    }

    private bool HasMinimumSpacing(
        Vector3 position,
        float spacing,
        Dictionary<Vector2Int, List<Vector3>> grid)
    {
        if (spacing <= 0f)
            return true;

        Vector2Int cell = GetGridPosition(position, spacing);

        float spacingSquared = spacing * spacing;

        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                Vector2Int nearbyCell =
                    cell + new Vector2Int(x, z);

                if (!grid.TryGetValue(
                        nearbyCell,
                        out List<Vector3> points))
                    continue;

                foreach (Vector3 point in points)
                {
                    float dx = position.x - point.x;
                    float dz = position.z - point.z;

                    if (dx * dx + dz * dz < spacingSquared)
                        return false;
                }
            }
        }

        return true;
    }

    private void RegisterPosition(
        Vector3 position,
        float spacing,
        Dictionary<Vector2Int, List<Vector3>> grid)
    {
        if (spacing <= 0f)
            return;

        Vector2Int cell = GetGridPosition(position, spacing);

        if (!grid.TryGetValue(cell, out List<Vector3> points))
        {
            points = new List<Vector3>();
            grid.Add(cell, points);
        }

        points.Add(position);
    }

    // ==========================================
    // CHUNKS
    // ==========================================

    private Transform GetChunk(
        Vector3 position,
        Transform parent,
        Dictionary<Vector2Int, Transform> chunks)
    {
        float size = Mathf.Max(1f, chunkSize);

        Vector2Int key = GetGridPosition(position, size);

        if (chunks.TryGetValue(key, out Transform chunk))
            return chunk;

        chunk = CreateContainer(
            $"Chunk_{key.x}_{key.y}",
            parent
        );

        chunks.Add(key, chunk);

        return chunk;
    }

    private Transform CreateContainer(
        string objectName,
        Transform parent)
    {
        GameObject container = new GameObject(objectName);

        container.transform.SetParent(parent, false);

        Undo.RegisterCreatedObjectUndo(
            container,
            "Create Vegetation Container"
        );

        return container.transform;
    }

    // ==========================================
    // OPTIMIZATION
    // ==========================================

    private void OptimizeInstance(
        GameObject instance,
        VegetationCategory category,
        int layer)
    {
        if (removeScripts)
            RemoveComponents<MonoBehaviour>(instance);

        if (removeAnimators)
        {
            RemoveComponents<Animator>(instance);
            RemoveComponents<Animation>(instance);
        }

        if (removeRigidbodies)
        {
            RemoveComponents<Joint>(instance);
            RemoveComponents<Rigidbody>(instance);
        }

        if (removeColliders)
            RemoveComponents<Collider>(instance);

        foreach (Transform child in
                 instance.GetComponentsInChildren<Transform>(true))
        {
            if (layer >= 0)
                child.gameObject.layer = layer;
        }

        foreach (Renderer renderer in
                 instance.GetComponentsInChildren<Renderer>(true))
        {
            if (disableCastShadows)
                renderer.shadowCastingMode =
                    ShadowCastingMode.Off;

            if (disableReceiveShadows)
                renderer.receiveShadows = false;

            if (disableLightProbes)
                renderer.lightProbeUsage =
                    LightProbeUsage.Off;

            if (disableReflectionProbes)
                renderer.reflectionProbeUsage =
                    ReflectionProbeUsage.Off;
        }

        ApplyCulling(instance, category.cullingThreshold);
    }

    private void RemoveComponents<T>(GameObject instance)
        where T : Component
    {
        foreach (T component in
                 instance.GetComponentsInChildren<T>(true))
        {
            if (component != null)
                DestroyImmediate(component);
        }
    }

    // ==========================================
    // OPTIONAL LOD CULLING
    // ==========================================

    private void ApplyCulling(
        GameObject instance,
        float threshold)
    {
        if (threshold <= 0f)
            return;

        // Preserve existing LOD Groups.
        if (instance.GetComponentInChildren<LODGroup>(true) != null)
            return;

        MeshRenderer[] renderers =
            instance.GetComponentsInChildren<MeshRenderer>(true);

        if (renderers.Length == 0)
            return;

        LODGroup lodGroup = instance.AddComponent<LODGroup>();

        lodGroup.fadeMode = LODFadeMode.None;

        LOD[] lods =
        {
            new LOD(threshold, renderers)
        };

        lodGroup.SetLODs(lods);
        lodGroup.RecalculateBounds();
    }

    // ==========================================
    // CLEAR
    // ==========================================

    [ContextMenu("Clear Vegetation")]
    public void Clear()
    {
        if (Application.isPlaying)
            return;

        ClearInternal();

        EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    private void ClearInternal()
    {
        Transform root = transform.Find(GeneratedRootName);

        if (root != null)
            Undo.DestroyObjectImmediate(root.gameObject);
    }

    // ==========================================
    // FIT AREA
    // ==========================================

    [ContextMenu("Fit Area to Ground")]
    public void FitAreaToGround()
    {
        if (Application.isPlaying || groundObjects == null)
            return;

        Bounds bounds = default;
        bool found = false;

        foreach (GameObject ground in groundObjects)
        {
            if (ground == null)
                continue;

            foreach (MeshRenderer renderer in
                     ground.GetComponentsInChildren<MeshRenderer>())
            {
                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            foreach (Terrain terrain in
                     ground.GetComponentsInChildren<Terrain>())
            {
                if (terrain.terrainData == null)
                    continue;

                Vector3 size = terrain.terrainData.size;

                Bounds terrainBounds = new Bounds(
                    terrain.transform.position + size * 0.5f,
                    size
                );

                if (!found)
                {
                    bounds = terrainBounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(terrainBounds);
                }
            }
        }

        if (!found)
            return;

        Undo.RecordObject(this, "Fit Vegetation Area");
        Undo.RecordObject(transform, "Fit Vegetation Area");

        // Move only the generator, preserving generated objects.
        Transform generatedRoot = transform.Find(GeneratedRootName);

        Vector3 rootPosition = generatedRoot != null
            ? generatedRoot.position
            : Vector3.zero;

        if (generatedRoot != null)
            Undo.RecordObject(generatedRoot, "Fit Vegetation Area");

        transform.position = new Vector3(
            bounds.center.x,
            transform.position.y,
            bounds.center.z
        );

        if (generatedRoot != null)
            generatedRoot.position = rootPosition;

        areaSize = new Vector2(
            bounds.size.x,
            bounds.size.z
        );

        EditorUtility.SetDirty(this);

        EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    private float RandomRange(
        System.Random random,
        float min,
        float max)
    {
        return Mathf.Lerp(
            min,
            max,
            (float)random.NextDouble()
        );
    }

    // ==========================================
    // GIZMOS
    // ==========================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.8f);

        Vector3 size = new Vector3(
            Mathf.Abs(areaSize.x),
            1f,
            Mathf.Abs(areaSize.y)
        );

        Gizmos.DrawWireCube(transform.position, size);

        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.05f);

        Gizmos.DrawCube(transform.position, size);
    }

#endif
}

// ==============================================
// CUSTOM INSPECTOR
// ==============================================

#if UNITY_EDITOR

[CustomEditor(typeof(ParallaxVegetationGenerator))]
public class ParallaxVegetationGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        ParallaxVegetationGenerator generator =
            (ParallaxVegetationGenerator)target;

        EditorGUILayout.Space(15);

        EditorGUILayout.HelpBox(
            "Vegetation is generated only in the Editor. " +
            "Original prefabs are not modified.",
            MessageType.Info
        );

        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button(
                    "FIT AREA TO GROUND",
                    GUILayout.Height(30)))
            {
                generator.FitAreaToGround();
            }

            EditorGUILayout.Space(5);

            Color previousColor = GUI.backgroundColor;

            GUI.backgroundColor =
                new Color(0.5f, 0.9f, 0.5f);

            if (GUILayout.Button(
                    "GENERATE VEGETATION",
                    GUILayout.Height(40)))
            {
                generator.Generate();
            }

            GUI.backgroundColor =
                new Color(0.95f, 0.5f, 0.5f);

            if (GUILayout.Button(
                    "CLEAR VEGETATION",
                    GUILayout.Height(30)))
            {
                generator.Clear();
            }

            GUI.backgroundColor = previousColor;
        }
    }
}

#endif