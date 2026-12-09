using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal static class ForestMilitaryLayout
{
    private const float PlayableGroundSize = 62f;
    private const float BackdropGroundSize = 112f;
    private const float FenceHalfSpan = 30.2f;
    private const float BackdropFloor = -0.02f;
    private const float ForestFloor = 0.008f;
    private static readonly float[] m_groundCoordinates = { -BackdropGroundSize * 0.5f, -31f, -10f, 10f, 31f, BackdropGroundSize * 0.5f };
    private static readonly float[] m_groundTextureCoordinates = { 0f, 0.09f, 0.29f, 0.71f, 0.91f, 1f };
    private static readonly Vector2 m_westGrove = new(-6.15f, 3.75f);
    private static readonly Vector2 m_eastGrove = new(6.90f, 1.88f);

    internal static void Build(ArenaMapBuilder map)
    {
        Material soil = map.Material("Woodland Substrate", new Color(0.29f, 0.29f, 0.20f));
        Material ground = map.Material("Forest Floor and Hardstand", Color.white, 0f, CreateGroundTexture(map));
        Material concrete = map.Material("Poured Concrete", new Color(0.42f, 0.42f, 0.37f));
        Material olive = map.Material("Weathered Olive Steel", new Color(0.26f, 0.30f, 0.18f), 0.08f);
        Material darkSteel = map.Material("Dark Fence Steel", new Color(0.20f, 0.22f, 0.17f), 0.08f);
        Material safetyPaint = map.Material("Faded Amber", new Color(0.57f, 0.43f, 0.27f));
        Material foliage = map.Material("Woodland Foliage", Color.white, 0f, CreateFoliagePalette(map));

        map.Ground(PlayableGroundSize, PlayableGroundSize, soil).GetComponent<MeshRenderer>().enabled = false;
        RenderMesh(map, map.Root, "Moss, Clay and Broken Concrete", CreateGroundMesh(), ground, false).name = "Backdrop Ground";
        BuildMilitaryBase(map, concrete, olive, safetyPaint);
        BuildPerimeter(map, darkSteel, concrete);
        BuildWoodland(map, foliage, soil);
        PlaceGameplayMarkers(map);
    }

    private static void BuildMilitaryBase(ArenaMapBuilder map, Material concrete, Material olive, Material safetyPaint)
    {
        Transform militaryBase = map.Group("Woodland Forward Base");
        map.Prop(militaryBase, "Buildings/Tent_002.prefab", new Vector3(-8.8f, 0f, 7.0f), 90f, 0.68f);
        map.Prop(militaryBase, "Buildings/Tent_010.prefab", new Vector3(8.7f, 0f, 8.1f), -10f, 0.70f);
        map.Prop(militaryBase, "Buildings/Radiostation_001.prefab", new Vector3(10.8f, 0f, -7.8f), -12f, 0.62f);
        map.Prop(militaryBase, "Buildings/Tower_003.prefab", new Vector3(-14.2f, 0f, 16.2f), 0f, 0.58f);
        map.Prop(militaryBase, "Vehicles/Hummer_003.prefab", new Vector3(12.5f, 0f, 10.7f), -63f, 0.79f);

        BarrierLine(map, militaryBase, new Vector3(-6.0f, 0f, -4.5f), 3, 12f, concrete, safetyPaint);
        BarrierLine(map, militaryBase, new Vector3(6.4f, 0f, 3.2f), 3, 8f, concrete, safetyPaint);
        BarrierLine(map, militaryBase, new Vector3(-3.9f, 0f, 7.4f), 2, 95f, concrete, safetyPaint);
        BarrierLine(map, militaryBase, new Vector3(4.5f, 0f, -7.4f), 2, 88f, concrete, safetyPaint);

        AddSupplyBay(map, militaryBase, "West Quartermaster", new Vector3(-9.5f, 0f, 1.8f), 90f, olive, concrete);
        AddSupplyBay(map, militaryBase, "East Field Storage", new Vector3(9.4f, 0f, -3.6f), -90f, olive, concrete);

        map.Prop(militaryBase, "Decorations/Barrel_005.prefab", new Vector3(-10.6f, 0f, 0.7f), 20f, 0.85f);
        map.Prop(militaryBase, "Decorations/Barrel_005.prefab", new Vector3(10.8f, 0f, -4.9f), -13f, 0.82f);
        map.Prop(militaryBase, "Decorations/Box_005.prefab", new Vector3(-11.2f, 0f, 6.3f), 12f, 0.87f);
        map.Prop(militaryBase, "Decorations/Tires_001.prefab", new Vector3(11.5f, 0f, 8.8f), 95f, 0.80f);
    }

    private static void BarrierLine(ArenaMapBuilder map, Transform parent, Vector3 center, int count, float yaw,
        Material concrete, Material safetyPaint)
    {
        Transform line = map.Group("Battered Concrete Road Barrier", parent);
        line.localPosition = center;
        line.localRotation = Quaternion.Euler(0f, yaw, 0f);
        for (int i = 0; i < count; i++)
        {
            float x = (i - (count - 1) * 0.5f) * 1.23f;
            map.Box(line, "Footing", new Vector3(x, 0.12f, 0f), new Vector3(1.18f, 0.24f, 0.62f), concrete, true);
            map.Box(line, "Barrier", new Vector3(x, 0.39f, 0f), new Vector3(1.14f, 0.60f, 0.32f), concrete, true);
            map.Box(line, "Edge Marking", new Vector3(x, 0.693f, 0f), new Vector3(0.45f, 0.014f, 0.27f), safetyPaint, false, 8f);
        }
    }

    private static void AddSupplyBay(ArenaMapBuilder map, Transform parent, string name, Vector3 position, float yaw,
        Material olive, Material concrete)
    {
        Transform bay = map.Group(name, parent);
        bay.localPosition = position;
        bay.localRotation = Quaternion.Euler(0f, yaw, 0f);
        map.Box(bay, "Pallet Base", new Vector3(0f, 0.07f, 0f), new Vector3(2.5f, 0.14f, 0.96f), concrete, true);
        map.Box(bay, "Sealed Containers", new Vector3(0.43f, 0.40f, 0f), new Vector3(1.44f, 0.60f, 0.80f), olive, true);
        map.Box(bay, "Container Lid", new Vector3(0.43f, 0.70f, 0f), new Vector3(1.51f, 0.08f, 0.84f), olive);
    }

    private static void BuildPerimeter(ArenaMapBuilder map, Material steel, Material stone)
    {
        Transform perimeter = map.Group("Forest Service Perimeter");
        for (int side = 0; side < 4; side++)
        {
            Transform fence = map.Group("Service Fence", perimeter);
            fence.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
            map.Box(fence, "Perimeter Collision", new Vector3(0f, 1.1f, FenceHalfSpan),
                new Vector3(FenceHalfSpan * 2f + 0.6f, 2.2f, 0.55f), steel, true)
                .GetComponent<Renderer>().enabled = false;

            float postHeight = side == 2 ? 0.84f : 1.45f;
            for (int i = -10; i <= 10; i++)
            {
                float x = i * 2.86f;
                map.Box(fence, "Concrete Plinth", new Vector3(x, 0.095f, FenceHalfSpan), new Vector3(0.34f, 0.19f, 0.36f), stone);
                map.Box(fence, "Fence Post", new Vector3(x, postHeight * 0.5f, FenceHalfSpan), new Vector3(0.13f, postHeight, 0.13f), steel);
            }

            for (int rail = 1; rail <= 2; rail++)
                map.Box(fence, "Fence Rail", new Vector3(0f, rail * postHeight / 3f, FenceHalfSpan),
                    new Vector3(FenceHalfSpan * 2f, 0.07f, 0.07f), steel);
        }
    }

    private static void PlaceGameplayMarkers(ArenaMapBuilder map)
    {
        map.Player(new Vector3(0f, 0f, -1.7f));
        map.Supply("West Refill", new Vector3(-8.4f, 0f, 2.5f), 90f);
        map.Supply("East Refill", new Vector3(8.2f, 0f, -3.0f), -90f);

        var entries = new[]
        {
            new Vector2(-11.5f, 20.3f), new Vector2(-4.5f, 20.8f), new Vector2(3.7f, 20.1f), new Vector2(10.8f, 19.9f),
            new Vector2(20.2f, 8.4f), new Vector2(20.8f, 1.6f), new Vector2(20.1f, -7.5f),
            new Vector2(11.1f, -20.2f), new Vector2(4.5f, -19.8f), new Vector2(-3.7f, -20.7f), new Vector2(-11.6f, -19.6f),
            new Vector2(-20.1f, -8.1f), new Vector2(-20.8f, 0.5f), new Vector2(-20.4f, 8.3f)
        };

        for (int i = 0; i < entries.Length; i++)
            map.Spawn($"Woodland Entry {i + 1:00}", new Vector3(entries[i].x, 0f, entries[i].y));
    }

    private static Texture2D CreateGroundTexture(ArenaMapBuilder map)
    {
        const int resolution = 1024;
        var texture = new Texture2D(resolution, resolution, TextureFormat.RGB24, true);
        texture.name = "Woodland Ground Albedo";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;
        var pixels = new Color32[resolution * resolution];
        var needles = new Color(0.29f, 0.275f, 0.18f);
        var moss = new Color(0.33f, 0.40f, 0.22f);
        var clay = new Color(0.45f, 0.40f, 0.30f);
        var concrete = new Color(0.515f, 0.50f, 0.44f);
        var paint = new Color(0.66f, 0.53f, 0.32f);
        float[] groundSamples = CreateGroundSamples(resolution);

        for (int row = 0; row < resolution; row++)
        {
            for (int column = 0; column < resolution; column++)
            {
                float x = groundSamples[column];
                float z = groundSamples[row];
                float noise = Mathf.PerlinNoise(x * 0.39f + 71.1f, z * 0.39f + 53.6f);
                float growth = Mathf.PerlinNoise(x * 1.33f + 18.9f, z * 1.33f + 40.6f);
                float softlyGrained = Mathf.PerlinNoise(x * 5.8f + 73.5f, z * 5.8f + 41.8f);
                float grit = Sample(column, row, 131);
                float woodlandTrack = TrackDistance(x, z);
                float wear = (noise - 0.5f) * 1.4f;
                float padDistance = Mathf.Max(Mathf.Abs(x) - 6.4f, Mathf.Abs(z) - 6.7f);
                float raggedEdge = padDistance + wear * 0.56f + (growth - 0.5f) * 0.38f;
                float pad = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.25f, 0.47f, raggedEdge));
                float track = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.54f, 2.63f, woodlandTrack + wear));
                float bed = Mathf.Max(MossBed(x, z, m_westGrove, 2.45f, 1.42f), MossBed(x, z, m_eastGrove, 2.05f, 1.8f));
                float encroachment = bed * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.69f, noise * 0.53f + growth * 0.47f));
                pad *= 1f - encroachment;

                Color color = Color.Lerp(needles, moss, Mathf.InverseLerp(0.26f, 0.77f, noise * 0.60f + growth * 0.40f));
                color = Color.Lerp(color, clay, track * 0.93f);
                color = Color.Lerp(color, concrete, pad);
                color *= 0.89f + growth * 0.10f + grit * 0.06f + softlyGrained * 0.10f;

                float seam = Mathf.Min(SlabSeam(x + 1.1f, 3.21f), SlabSeam(z - 0.6f, 3.84f));
                float irregularSeam = seam + (softlyGrained - 0.5f) * 0.035f;
                if (irregularSeam < 0.022f)
                    color *= 1f - pad * (0.065f + growth * 0.075f);

                float rail = Mathf.Abs(Mathf.Abs(x) - 5.5f);
                float stripe = Mathf.Abs(z + 0.22f);
                bool siteMarking = (rail < 0.064f && stripe > 2.1f && stripe < 5.75f) ||
                    (Mathf.Abs(Mathf.Abs(z) - 5.75f) < 0.064f && Mathf.Abs(x) > 3.55f && Mathf.Abs(x) < 5.55f);
                if (siteMarking)
                    color = Color.Lerp(color, paint, Mathf.Clamp01(grit - 0.21f) * pad * 0.55f);

                pixels[row * resolution + column] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(true);
        return map.Save(texture, "Woodland Ground Albedo.asset");
    }

    private static float[] CreateGroundSamples(int resolution)
    {
        // Allocate more texture space near the hardstand without a seam at the playable boundary.
        var samples = new float[resolution];
        int segment = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float uv = (i + 0.5f) / resolution;
            if (uv > m_groundTextureCoordinates[segment + 1])
                segment++;

            float t = Mathf.InverseLerp(m_groundTextureCoordinates[segment], m_groundTextureCoordinates[segment + 1], uv);
            samples[i] = Mathf.Lerp(m_groundCoordinates[segment], m_groundCoordinates[segment + 1], t);
        }

        return samples;
    }

    private static float MossBed(float x, float z, Vector2 center, float radiusX, float radiusZ)
    {
        float dx = (x - center.x) / radiusX;
        float dz = (z - center.y) / radiusZ;
        return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 1f, dx * dx + dz * dz));
    }

    private static float SlabSeam(float value, float spacing)
    {
        float local = Mathf.Repeat(value, spacing);
        return Mathf.Min(local, spacing - local);
    }

    private static float TrackDistance(float x, float z)
    {
        float roundedCorner = new Vector2(Mathf.Max(0f, Mathf.Abs(x) - 16.3f), Mathf.Max(0f, Mathf.Abs(z) - 16.3f)).magnitude;
        float perimeter = Mathf.Abs(roundedCorner - 3.9f);
        const float serviceRoadEnd = FenceHalfSpan - 2.5f;
        float west = Mathf.Max(Mathf.Abs(z - 0.8f - 0.48f * Mathf.Sin(x * 0.34f)), Mathf.Max(x + 5.8f, -serviceRoadEnd - x));
        float east = Mathf.Max(Mathf.Abs(z + 0.85f - 0.70f * Mathf.Sin(x * 0.31f)), Mathf.Max(5.9f - x, x - serviceRoadEnd));
        float north = Mathf.Max(Mathf.Abs(x - 0.8f + 0.60f * Mathf.Sin(z * 0.42f)), Mathf.Max(5.8f - z, z - serviceRoadEnd));
        float south = Mathf.Max(Mathf.Abs(x + 0.55f + 0.67f * Mathf.Sin(z * 0.32f)), Mathf.Max(z + 5.8f, -serviceRoadEnd - z));
        return Mathf.Min(perimeter, Mathf.Min(Mathf.Min(west, east), Mathf.Min(north, south)));
    }

    private static Mesh CreateGroundMesh()
    {
        int size = m_groundCoordinates.Length;
        var vertices = new Vector3[size * size];
        var uvs = new Vector2[vertices.Length];
        var normals = new Vector3[vertices.Length];
        var triangles = new List<int>((size - 1) * (size - 1) * 6);
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                int index = row * size + column;
                vertices[index] = new Vector3(m_groundCoordinates[column], BackdropFloor, m_groundCoordinates[row]);
                uvs[index] = new Vector2(m_groundTextureCoordinates[column], m_groundTextureCoordinates[row]);
                normals[index] = Vector3.up;
                if (row == size - 1 || column == size - 1)
                    continue;

                triangles.Add(index);
                triangles.Add(index + size);
                triangles.Add(index + size + 1);
                triangles.Add(index);
                triangles.Add(index + size + 1);
                triangles.Add(index + 1);
            }
        }

        return new Mesh
        {
            name = "Woodland Ground Surface",
            vertices = vertices,
            uv = uvs,
            normals = normals,
            triangles = triangles.ToArray()
        };
    }

    private static Texture2D CreateFoliagePalette(ArenaMapBuilder map)
    {
        var texture = new Texture2D(16, 1, TextureFormat.RGB24, false);
        texture.name = "Pine and Understory Palette";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(new[]
        {
            new Color32(90, 76, 53, 255), new Color32(110, 94, 68, 255),
            new Color32(39, 65, 44, 255), new Color32(54, 88, 49, 255),
            new Color32(71, 103, 53, 255), new Color32(86, 115, 63, 255),
            new Color32(50, 77, 53, 255), new Color32(68, 98, 61, 255),
            new Color32(81, 113, 60, 255), new Color32(100, 126, 66, 255),
            new Color32(113, 138, 75, 255), new Color32(130, 141, 77, 255),
            new Color32(128, 114, 73, 255), new Color32(149, 136, 91, 255),
            new Color32(107, 122, 78, 255), new Color32(147, 154, 102, 255)
        });
        texture.Apply();
        return map.Save(texture, "Pine and Understory Palette.asset");
    }

    private static void BuildWoodland(ArenaMapBuilder map, Material foliage, Material soil)
    {
        Transform woodland = map.Group("Evergreen Woodland");
        var pines = new FoliageGeometry[4];
        var grass = new FoliageGeometry[4];
        for (int quarter = 0; quarter < 4; quarter++)
        {
            pines[quarter] = new FoliageGeometry();
            grass[quarter] = new FoliageGeometry();
        }

        const int pineGrid = 13;
        const float pineSpacing = 4.55f;
        for (int row = 0; row < pineGrid; row++)
        {
            for (int column = 0; column < pineGrid; column++)
            {
                float x = (column - pineGrid / 2) * pineSpacing + (Sample(column, row, 23) - 0.5f) * 2.5f;
                float z = (row - pineGrid / 2) * pineSpacing + (Sample(column, row, 52) - 0.5f) * 2.5f;
                float distance = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                bool nearCorner = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) > FenceHalfSpan - 3.7f;
                if (distance < 21.8f || nearCorner || TrackDistance(x, z) < 2.63f || NearMilitaryLandmark(x, z))
                    continue;

                float height = 3.7f + Sample(column, row, 28) * 2.62f;
                if (z < -12f)
                    height *= 0.69f;
                float width = 0.87f + Sample(column, row, 61) * 0.48f;
                AddPine(pines[Quadrant(x, z)], new Vector3(x, 0f, z), height, width, row * pineGrid + column);
                AddPineCollider(map, woodland, soil, x, z, 0.33f * width);
            }
        }

        const int grassGrid = 32;
        const float grassSpacing = 1.84f;
        for (int row = 0; row < grassGrid; row++)
        {
            for (int column = 0; column < grassGrid; column++)
            {
                float x = (column - (grassGrid - 1) * 0.5f) * grassSpacing + (Sample(column, row, 32) - 0.5f) * 1.45f;
                float z = (row - (grassGrid - 1) * 0.5f) * grassSpacing + (Sample(column, row, 75) - 0.5f) * 1.45f;
                bool nearPad = Mathf.Abs(x) < 7.25f && Mathf.Abs(z) < 7.35f;
                float patch = Mathf.PerlinNoise(x * 0.29f + 78.9f, z * 0.29f + 65.5f);
                if (nearPad || TrackDistance(x, z) < 2.42f || NearMilitaryLandmark(x, z) || Sample(column, row, 83) > patch + 0.17f)
                    continue;

                int seed = row * grassGrid + column;
                AddUnderstory(grass[Quadrant(x, z)], new Vector3(x, ForestFloor, z), 0.15f + Sample(column, row, 95) * 0.32f, seed);
            }
        }

        AddWoodlandBackdrop(pines);
        AddCampGrove(map, woodland, soil, pines, grass, m_westGrove, new Vector2(-1.38f, 0.38f), 2.78f, 147);
        AddCampGrove(map, woodland, soil, pines, grass, m_eastGrove, new Vector2(1.26f, 0.92f), 2.46f, 322);

        for (int quarter = 0; quarter < 4; quarter++)
        {
            RenderMesh(map, woodland, $"Pine Canopies {quarter + 1}", pines[quarter].ToMesh(), foliage, true);
            RenderMesh(map, woodland, $"Ferns and Woodland Grasses {quarter + 1}", grass[quarter].ToMesh(), foliage, false);
        }
    }

    private static void AddWoodlandBackdrop(FoliageGeometry[] pines)
    {
        const int gridSize = 17;
        const float spacing = 6.55f;
        for (int row = 0; row < gridSize; row++)
        {
            for (int column = 0; column < gridSize; column++)
            {
                float x = (column - gridSize / 2) * spacing + (Sample(column, row, 154) - 0.5f) * 3.0f;
                float z = (row - gridSize / 2) * spacing + (Sample(column, row, 165) - 0.5f) * 3.0f;
                float distance = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                if (distance < FenceHalfSpan + 2.2f || Sample(column, row, 176) < 0.20f)
                    continue;

                float height = 3.8f + Sample(column, row, 187) * 2.5f;
                if (z < -FenceHalfSpan && z > -40f)
                    height *= 0.58f;

                float width = 0.86f + Sample(column, row, 198) * 0.48f;
                AddPine(pines[Quadrant(x, z)], new Vector3(x, ForestFloor, z), height, width, 1000 + row * gridSize + column, true);
            }
        }
    }

    private static void AddCampGrove(ArenaMapBuilder map, Transform woodland, Material soil, FoliageGeometry[] pines,
        FoliageGeometry[] grass, Vector2 center, Vector2 companionOffset, float height, int seed)
    {
        int quarter = Quadrant(center.x, center.y);
        Vector3 position = new(center.x, 0f, center.y);
        Vector3 companion = position + new Vector3(companionOffset.x, 0f, companionOffset.y);
        AddPine(pines[quarter], position, height, 0.84f, seed);
        AddPine(pines[quarter], companion, height * 0.79f, 0.64f, seed + 9);
        AddPineCollider(map, woodland, soil, position.x, position.z, 0.28f);
        AddPineCollider(map, woodland, soil, companion.x, companion.z, 0.22f);

        for (int i = 0; i < 24; i++)
        {
            float angle = i * 2.39996f;
            float spread = 0.30f + Mathf.Sqrt(i / 23f) * 1.36f;
            Vector3 tuft = position + Radial(spread, ForestFloor, angle);
            tuft.x += companionOffset.x * Sample(seed, i, 36) * 0.70f;
            float tuftHeight = 0.23f + Sample(seed, i, 17) * 0.19f;
            AddUnderstory(grass[quarter], tuft, tuftHeight, seed + i, i % 3 != 1);
        }
    }

    private static void AddPineCollider(ArenaMapBuilder map, Transform woodland, Material soil, float x, float z, float width)
    {
        GameObject trunk = map.Box(woodland, "Pine Trunk Collision", new Vector3(x, 0.75f, z), new Vector3(width, 1.5f, width), soil, true);
        trunk.GetComponent<Renderer>().enabled = false;
    }

    private static bool NearMilitaryLandmark(float x, float z)
    {
        bool northCamp = x > -13f && x < 13.4f && z > 5.3f && z < 11.4f;
        bool watchtower = Mathf.Abs(x + 14.2f) < 2.1f && Mathf.Abs(z - 16.2f) < 2.1f;
        bool westSupply = Mathf.Abs(x + 9.5f) < 2.2f && Mathf.Abs(z - 1.8f) < 1.7f;
        bool eastSupply = Mathf.Abs(x - 9.4f) < 2.1f && Mathf.Abs(z + 3.6f) < 1.7f;
        bool radio = Mathf.Abs(x - 10.8f) < 2.1f && Mathf.Abs(z + 7.8f) < 3.25f;
        return northCamp || watchtower || westSupply || eastSupply || radio;
    }

    private static int Quadrant(float x, float z)
    {
        return (x < 0f ? 0 : 1) + (z < 0f ? 0 : 2);
    }

    private static void AddPine(FoliageGeometry geometry, Vector3 position, float height, float width, int seed, bool distant = false)
    {
        float yaw = Sample(seed, 78, 15) * Mathf.PI * 2f;
        const int trunkSides = 7;
        for (int side = 0; side < trunkSides; side++)
        {
            float angle0 = yaw + side * Mathf.PI * 2f / trunkSides;
            float angle1 = yaw + (side + 1) * Mathf.PI * 2f / trunkSides;
            Vector3 base0 = position + Radial(0.19f * width, 0f, angle0);
            Vector3 base1 = position + Radial(0.19f * width, 0f, angle1);
            Vector3 top0 = position + Radial(0.09f * width, height * 0.77f, angle0);
            Vector3 top1 = position + Radial(0.09f * width, height * 0.77f, angle1);
            geometry.Face(base0, top0, base1, side % 2);
            geometry.Face(base1, top0, top1, side % 2);
        }

        int tiers = distant ? 3 : 4 + (seed % 3 == 0 ? 0 : 1);
        int branches = distant ? 8 : 12;
        for (int tier = 0; tier < tiers; tier++)
        {
            float t = tier / (float)(tiers - 1);
            float skirtHeight = height * Mathf.Lerp(0.28f, 0.83f, t);
            float skirtRadius = width * Mathf.Lerp(1.40f, 0.41f, t);
            float tipHeight = Mathf.Min(height, skirtHeight + height * Mathf.Lerp(0.34f, 0.17f, t));
            float tierYaw = yaw + tier * 0.77f;
            Vector3 peak = position + new Vector3(t * 0.12f, tipHeight, -t * 0.04f);
            Vector3 underside = position + Vector3.up * (skirtHeight - 0.03f);
            for (int branch = 0; branch < branches; branch++)
            {
                Vector3 first = position + BranchTip(seed, tier, branch, branches, skirtRadius, skirtHeight, tierYaw);
                Vector3 next = position + BranchTip(seed, tier, (branch + 1) % branches, branches, skirtRadius, skirtHeight, tierYaw);
                int palette = 2 + (seed + tier + branch / 2) % 6;
                geometry.Face(first, peak, next, palette);
                geometry.Face(first, next, underside, 2 + (tier + seed) % 2);
            }
        }
    }

    private static Vector3 BranchTip(int seed, int tier, int branch, int branchCount, float width, float height, float yaw)
    {
        float angle = yaw + branch * Mathf.PI * 2f / branchCount;
        float jitter = Sample(seed, branch, tier + 45);
        float radius = width * (branch % 2 == 0 ? 0.91f + jitter * 0.17f : 0.56f + jitter * 0.25f);
        return Radial(radius, height + (jitter - 0.5f) * width * 0.30f, angle);
    }

    private static Vector3 Radial(float radius, float height, float angle)
    {
        return new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
    }

    private static void AddUnderstory(FoliageGeometry geometry, Vector3 position, float height, int seed, bool broadLeaves = false)
    {
        bool fern = broadLeaves || seed % 4 == 0;
        int leafCount = fern ? 6 : 7;
        float yaw = Sample(seed, 36, 8) * Mathf.PI * 2f;
        for (int leaf = 0; leaf < leafCount; leaf++)
        {
            float angle = yaw + leaf * Mathf.PI * 2f / leafCount;
            float length = height * (0.50f + Sample(seed, leaf, 17) * 0.52f);
            Vector3 direction = Radial(1f, 0f, angle);
            Vector3 side = new Vector3(-direction.z, 0f, direction.x);
            Vector3 fold = position + direction * (length * 0.57f) + Vector3.up * (height * 0.62f);
            Vector3 tip = position + direction * (length * (fern ? 1.37f : 0.94f)) + Vector3.up * (height * (fern ? 0.50f : 0.96f));
            Vector3 spread = side * length * (fern ? 0.30f : 0.09f);
            Vector3 left = fold - spread;
            Vector3 right = fold + spread;
            int tone = 8 + (seed + leaf) % 8;
            geometry.DoubleSidedFace(position, left, right, tone);
            geometry.DoubleSidedFace(left, tip, right, tone);
            if (fern)
            {
                geometry.DoubleSidedFace(position, fold, left + side * (-length * 0.29f), tone);
                geometry.DoubleSidedFace(position, right + side * (length * 0.29f), fold, tone);
            }
        }
    }

    private static Transform RenderMesh(ArenaMapBuilder map, Transform parent, string name, Mesh mesh, Material material, bool castShadows)
    {
        mesh.name = name;
        Transform visual = map.Group(name, parent);
        MeshFilter filter = visual.gameObject.AddComponent<MeshFilter>();
        filter.sharedMesh = map.Save(mesh, $"{name}.asset");
        MeshRenderer renderer = visual.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return visual;
    }

    private static float Sample(int x, int z, int seed)
    {
        unchecked
        {
            uint hash = (uint)x * 0x9E3779B9u + (uint)z * 0x85EBCA6Bu + (uint)seed * 0xC2B2AE35u;
            hash ^= hash >> 16;
            hash *= 0x7FEB352Du;
            hash ^= hash >> 15;
            hash *= 0x846CA68Bu;
            hash ^= hash >> 16;
            return (hash & 0x00FFFFFFu) / 16777215f;
        }
    }

    private sealed class FoliageGeometry
    {
        private readonly List<Vector3> m_vertices = new();
        private readonly List<Vector2> m_uv = new();
        private readonly List<int> m_triangles = new();

        internal void Face(Vector3 first, Vector3 second, Vector3 third, int tone)
        {
            var uv = new Vector2((tone + 0.5f) / 16f, 0.5f);
            m_triangles.Add(m_vertices.Count);
            m_vertices.Add(first);
            m_triangles.Add(m_vertices.Count);
            m_vertices.Add(second);
            m_triangles.Add(m_vertices.Count);
            m_vertices.Add(third);
            m_uv.Add(uv);
            m_uv.Add(uv);
            m_uv.Add(uv);
        }

        internal void DoubleSidedFace(Vector3 first, Vector3 second, Vector3 third, int tone)
        {
            Face(first, second, third, tone);
            Face(first, third, second, tone);
        }

        internal Mesh ToMesh()
        {
            var mesh = new Mesh();
            mesh.SetVertices(m_vertices);
            mesh.SetUVs(0, m_uv);
            mesh.SetTriangles(m_triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
