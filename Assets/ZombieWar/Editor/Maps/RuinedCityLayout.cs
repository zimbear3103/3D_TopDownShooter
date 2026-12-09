using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal static class RuinedCityLayout
{
    private const float m_groundSize = 58f;
    private const float m_backdropSize = 112f;
    private const float m_edge = 27.5f;
    private const float m_roadEdge = 7.5f;

    internal static void Build(ArenaMapBuilder map)
    {
        var palette = new CityMaterials(map);
        var random = new System.Random(104729);

        map.Ground(m_groundSize, m_groundSize, palette.asphalt).GetComponent<MeshRenderer>().enabled = false;
        map.GroundBackdrop(m_backdropSize, m_backdropSize, palette.backdropAsphalt);
        BuildIntersection(map, palette, random);
        BuildBlocks(map, palette, random);
        BuildBackdropBlocks(map, palette, random);
        BuildWrecks(map, palette);
        BuildStreetDressing(map, palette);
        BuildAtmosphere(map, palette);
        PlaceGameplay(map);
    }

    private static void PlaceGameplay(ArenaMapBuilder map)
    {
        map.Player(new Vector3(0f, 0f, -0.6f));

        map.Spawn("North lane west", new Vector3(-4.15f, 0f, 22.4f));
        map.Spawn("North lane center", new Vector3(0.1f, 0f, 24.1f));
        map.Spawn("North lane east", new Vector3(4.1f, 0f, 21.8f));
        map.Spawn("East lane north", new Vector3(22.5f, 0f, 4.1f));
        map.Spawn("East lane center", new Vector3(24.4f, 0f, 0.1f));
        map.Spawn("East lane south", new Vector3(21.9f, 0f, -4.0f));
        map.Spawn("South lane east", new Vector3(4.25f, 0f, -22.6f));
        map.Spawn("South lane center", new Vector3(0f, 0f, -24.3f));
        map.Spawn("South lane west", new Vector3(-3.95f, 0f, -22f));
        map.Spawn("West lane south", new Vector3(-22.5f, 0f, -4.12f));
        map.Spawn("West lane center", new Vector3(-24.4f, 0f, 0.2f));
        map.Spawn("West lane north", new Vector3(-22f, 0f, 3.95f));

        map.Supply("Emergency supplies west", new Vector3(-6.65f, 0f, 2.4f), 90f);
        map.Supply("Emergency supplies east", new Vector3(6.65f, 0f, -1.8f), -90f);
    }

    private static void BuildIntersection(ArenaMapBuilder map, CityMaterials palette, System.Random random)
    {
        Transform streets = map.Group("Intersection");
        var geometry = new CityGeometry();
        for (int approach = 0; approach < 4; approach++)
        {
            Quaternion heading = Quaternion.Euler(0f, approach * 90f, 0f);
            for (int stripe = -8; stripe <= 8; stripe++)
            {
                float offset = stripe * 0.77f;
                float stain = Range(random, -0.11f, 0.11f);
                Vector3 start = heading * new Vector3(offset, 0.009f, m_roadEdge - 0.7f + stain);
                Material paint = (stripe + 8) % 4 == 1 ? palette.wornPaint : palette.crosswalk;
                geometry.Top(paint, start, Range(random, 0.37f, 0.49f), Range(random, 1.05f, 1.45f), approach * 90f);
                if (stripe % 3 == 0)
                    geometry.Top(palette.asphalt, start + heading * new Vector3(0.1f, 0.003f, 0.35f), 0.28f, 0.23f, approach * 90f + 12f);
            }

            Vector3 stopLine = heading * new Vector3(-3.32f, 0.008f, m_roadEdge + 1.1f);
            geometry.Top(palette.wornPaint, stopLine, 6.25f, 0.13f, approach * 90f);
            for (float distance = m_roadEdge + 2.55f; distance < m_edge - 1.15f; distance += 3.07f)
            {
                Vector3 centerline = heading * new Vector3(-0.12f, 0.008f, distance);
                geometry.Top(palette.yellowPaint, centerline, 0.13f, 1.22f, approach * 90f);
            }

            for (int patch = 0; patch < 8; patch++)
            {
                Vector3 center = heading * new Vector3(Range(random, -6.4f, 6.4f), 0.005f, Range(random, 6f, m_edge - 1.5f));
                geometry.Patch(patch % 3 == 0 ? palette.repair : palette.wetAsphalt, center,
                    Range(random, 0.65f, 2.3f), Range(random, 0.27f, 1.3f), random);
            }

            for (int crack = 0; crack < 4; crack++)
            {
                Vector3 start = heading * new Vector3(Range(random, 2.55f, 6.55f), 0.014f, Range(random, 0f, m_edge - 2.1f));
                Vector3 direction = heading * new Vector3(-0.78f, 0f, Range(random, -0.84f, 0.84f));
                Crack(geometry, palette, start, direction, random);
            }
        }

        geometry.Patch(palette.wetAsphalt, new Vector3(-2.3f, 0.005f, -2.6f), 1.5f, 0.73f, random);
        geometry.Patch(palette.wetAsphalt, new Vector3(3.6f, 0.005f, 1.5f), 1.07f, 0.4f, random);
        Vector3 manhole = new Vector3(2.1f, 0.025f, 0.8f);
        geometry.Tube(palette.iron, manhole - Vector3.up * 0.018f, manhole, 0.36f, 20);
        geometry.Tube(palette.utilityMetal, manhole, manhole + Vector3.up * 0.002f, 0.29f, 20);
        for (int slot = -2; slot <= 2; slot++)
        {
            Vector3 point = manhole + new Vector3(slot * 0.085f, 0.003f, 0f);
            geometry.Top(palette.iron, point, 0.025f, 0.34f);
        }
        geometry.Save(map, streets, "City Street Surface", false);
    }

    private static void Crack(CityGeometry geometry, CityMaterials palette, Vector3 start, Vector3 direction, System.Random random)
    {
        Vector3 point = start;
        Vector3 stride = direction;
        for (int segment = 0; segment < 6; segment++)
        {
            float wobble = Range(random, -38f, 38f);
            Vector3 next = point + Quaternion.Euler(0f, wobble, 0f) * stride * Range(random, 0.45f, 0.9f);
            geometry.Stroke(palette.crack, point, next, Mathf.Lerp(0.063f, 0.014f, segment / 5f));
            if (segment == 1 || segment == 3)
            {
                Vector3 branch = next + Quaternion.Euler(0f, wobble + 55f, 0f) * stride * 0.92f;
                geometry.Stroke(palette.crack, next, branch, 0.024f);
            }
            point = next;
            stride *= 0.93f;
        }
    }

    private static void BuildBlocks(ArenaMapBuilder map, CityMaterials palette, System.Random random)
    {
        Transform blocks = map.Group("Street Blocks");
        BuildBlock(map, blocks, palette, "Northwest Tenements", -1, 1, random);
        BuildBlock(map, blocks, palette, "Northeast Service Yard", 1, 1, random);
        BuildBlock(map, blocks, palette, "Southwest Abandoned Shops", -1, -1, random);
        BuildBlock(map, blocks, palette, "Southeast Checkpoint", 1, -1, random);

        Transform perimeter = map.Group("Closed Street Ends");
        for (int side = 0; side < 4; side++)
        {
            float yaw = side * 90f;
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            map.Box(perimeter, "Perimeter wall", heading * new Vector3(0f, 1.05f, m_edge + 0.15f),
                new Vector3(m_groundSize, 2.1f, 0.54f), palette.iron, true, yaw);
            map.Box(perimeter, "Gate crash barrier", heading * new Vector3(0f, 0.45f, m_edge - 0.22f),
                new Vector3(m_roadEdge * 2f - 0.2f, 0.9f, 0.53f), palette.kerb, true, yaw);
        }
    }

    private static void BuildBlock(ArenaMapBuilder map, Transform parent, CityMaterials palette, string name,
        int sideX, int sideZ, System.Random random)
    {
        Transform block = map.Group(name, parent);
        var geometry = new CityGeometry();
        float sidewalkCenter = (m_edge + m_roadEdge) * 0.5f;
        float sidewalkSize = m_edge - m_roadEdge;
        geometry.Box(palette.concrete, new Vector3(sideX * sidewalkCenter, 0.032f, sideZ * sidewalkCenter),
            new Vector3(sidewalkSize, 0.064f, sidewalkSize));
        for (int tile = 0; (tile + 1) * 1.23f <= sidewalkSize; tile++)
        {
            float distance = m_roadEdge + 0.65f + tile * 1.23f;
            float joint = m_roadEdge + tile * 1.23f;
            geometry.Box(palette.kerb, new Vector3(sideX * m_roadEdge, 0.073f, sideZ * distance), new Vector3(0.19f, 0.146f, 1.17f));
            geometry.Box(palette.kerb, new Vector3(sideX * distance, 0.073f, sideZ * m_roadEdge), new Vector3(1.17f, 0.146f, 0.19f));
            geometry.Top(palette.joint, new Vector3(sideX * (m_roadEdge + 0.98f), 0.068f, sideZ * joint), 1.9f, 0.028f);
            geometry.Top(palette.joint, new Vector3(sideX * joint, 0.068f, sideZ * (m_roadEdge + 0.98f)), 0.028f, 1.9f);
        }

        if (sideZ > 0)
        {
            AddBuilding(map, block, geometry, palette, new Vector3(sideX * 12.2f, 0f, 11.1f),
                sideX < 0 ? 6.1f : 5.35f, 5.4f, sideX < 0 ? 6.35f : 4.65f, sideX < 0, random);
            AddBuilding(map, block, geometry, palette, new Vector3(sideX * 17.5f, 0f, 16.7f),
                6.4f, 6.2f, sideX < 0 ? 5f : 6.7f, sideX > 0, random);
        }
        else
        {
            AddBuilding(map, block, geometry, palette, new Vector3(sideX * 13.7f, 0f, -12.35f),
                6.4f, 5.4f, sideX < 0 ? 3.05f : 2.55f, sideX < 0, random);
            AddBuilding(map, block, geometry, palette, new Vector3(sideX * 17.35f, 0f, -18.1f),
                5.7f, 3.8f, 3.5f, false, random);
        }

        AddBuilding(map, block, geometry, palette, new Vector3(sideX * 13.4f, 0f, sideZ * 23.95f),
            4.55f, 3.55f, sideZ > 0 ? 3.7f : 2.65f, sideX < 0, random);
        for (int pile = 0; pile < 4; pile++)
        {
            Vector3 center = new Vector3(sideX * (7.5f + pile * 1.1f), 0.064f, sideZ * (6.8f + Range(random, 0.1f, 4.2f)));
            ScatterRubble(geometry, palette, center, random);
        }
        geometry.Save(map, block, name, true);
    }

    private static void BuildBackdropBlocks(ArenaMapBuilder map, CityMaterials palette, System.Random random)
    {
        Transform district = map.Group("Backdrop District");
        var markings = new CityGeometry();
        for (int side = 0; side < 4; side++)
        {
            Quaternion heading = Quaternion.Euler(0f, side * 90f, 0f);
            for (float distance = m_edge + 2.5f; distance < m_backdropSize * 0.5f - 1f; distance += 3.07f)
            {
                Vector3 center = heading * new Vector3(-0.12f, 0.008f, distance);
                markings.Top(palette.yellowPaint, center, 0.13f, 1.22f, side * 90f);
                Vector3 patch = heading * new Vector3(Range(random, -5f, 5f), 0.002f, distance + 0.7f);
                markings.Patch(palette.repair, patch, 0.95f, 0.45f, random);
            }
        }
        markings.Save(map, district, "Street Continuations", false);

        const float blockOuterEdge = 54f;
        float sidewalkWidth = m_edge - m_roadEdge;
        float sidewalkCenter = (m_roadEdge + m_edge) * 0.5f;
        float rimWidth = blockOuterEdge - m_edge;
        float rimCenter = (blockOuterEdge + m_edge) * 0.5f;
        var buildings = new[]
        {
            new Vector2(12.5f, 34.3f), new Vector2(21.3f, 35.4f), new Vector2(17.1f, 44.5f),
            new Vector2(33.6f, 12.2f), new Vector2(37.2f, 21.7f), new Vector2(35.8f, 34.9f)
        };
        for (int quadrant = 0; quadrant < 4; quadrant++)
        {
            int sideX = quadrant % 2 == 0 ? -1 : 1;
            int sideZ = quadrant < 2 ? 1 : -1;
            var geometry = new CityGeometry();
            geometry.Box(palette.concrete, new Vector3(sideX * sidewalkCenter, 0.032f, sideZ * rimCenter),
                new Vector3(sidewalkWidth, 0.064f, rimWidth));
            geometry.Box(palette.concrete, new Vector3(sideX * rimCenter, 0.032f, sideZ * sidewalkCenter),
                new Vector3(rimWidth, 0.064f, sidewalkWidth));
            geometry.Box(palette.concrete, new Vector3(sideX * rimCenter, 0.032f, sideZ * rimCenter),
                new Vector3(rimWidth, 0.064f, rimWidth));
            geometry.Box(palette.kerb, new Vector3(sideX * m_roadEdge, 0.073f, sideZ * rimCenter),
                new Vector3(0.19f, 0.146f, rimWidth));
            geometry.Box(palette.kerb, new Vector3(sideX * rimCenter, 0.073f, sideZ * m_roadEdge),
                new Vector3(rimWidth, 0.146f, 0.19f));

            foreach (Vector2 point in buildings)
            {
                Vector3 position = new Vector3(sideX * point.x, 0f, sideZ * point.y);
                float width = Range(random, 5.2f, 7.6f);
                float depth = Range(random, 5.0f, 6.9f);
                float height = Range(random, 2.4f, sideZ > 0 ? 5.5f : 3.8f);
                bool warmWall = random.Next(2) == 0;
                geometry.Box(warmWall ? palette.brick : palette.plaster, position + Vector3.up * (height * 0.5f),
                    new Vector3(width, height, depth));
                geometry.Box(palette.roof, position + Vector3.up * (height + 0.1f),
                    new Vector3(width + 0.15f, 0.21f, depth + 0.15f));
                geometry.Box(palette.utilityMetal, position + new Vector3(width * 0.2f, height + 0.36f, 0.4f),
                    new Vector3(0.96f, 0.43f, 0.74f));
                for (int window = -1; window <= 1; window++)
                {
                    Vector3 center = position + new Vector3(window * width * 0.24f, 1.55f, -depth * 0.5f - 0.03f);
                    geometry.Box(warmWall && window == 0 ? palette.windowGlow : palette.window, center,
                        new Vector3(0.78f, 0.84f, 0.075f));
                }
            }
            geometry.Save(map, district, "Outer City Block " + (quadrant + 1), false);
        }
    }

    private static void AddBuilding(ArenaMapBuilder map, Transform parent, CityGeometry geometry, CityMaterials palette,
        Vector3 position, float width, float depth, float height, bool warmWall, System.Random random)
    {
        Material facade = warmWall ? palette.brick : palette.plaster;
        float front = position.z - depth * 0.5f;
        float back = position.z + depth * 0.5f;
        float x = position.x;
        float left = x - width * 0.5f;
        float right = x + width * 0.5f;
        int floors = Mathf.Clamp(Mathf.RoundToInt(height / 2.2f), 1, 3);

        map.Box(parent, "Masonry shell", position + Vector3.up * (height * 0.5f),
            new Vector3(width, height, depth), facade, true);
        geometry.Box(palette.concrete, new Vector3(x, 0.24f, position.z), new Vector3(width + 0.18f, 0.48f, depth + 0.18f));
        geometry.Box(palette.roof, new Vector3(x, height + 0.08f, position.z), new Vector3(width + 0.18f, 0.19f, depth + 0.18f));
        AddParapet(geometry, palette, left, right, front, back, height);
        geometry.Box(palette.iron, new Vector3(x + width * 0.22f, height + 0.43f, position.z + 0.64f), new Vector3(1.12f, 0.58f, 0.83f));
        geometry.Box(palette.utilityMetal, new Vector3(x + width * 0.22f, height + 0.74f, position.z + 0.64f), new Vector3(1.06f, 0.1f, 0.8f));

        float floorHeight = (height - 0.32f) / floors;
        int columns = width > 5.8f ? 4 : 3;
        for (int floor = 0; floor < floors; floor++)
        {
            float y = 1.18f + floorHeight * floor;
            geometry.Box(palette.kerb, new Vector3(x, y + floorHeight * 0.37f, front - 0.085f),
                new Vector3(width + 0.17f, 0.11f, 0.19f));
            for (int column = 0; column < columns; column++)
            {
                float post = left + width * (column + 0.5f) / columns;
                bool shopDoor = floor == 0 && column == 1;
                bool lit = floor + column == 2 && warmWall;
                AddWindow(geometry, palette, new Vector3(post, shopDoor ? 0.96f : y, front - 0.08f),
                    shopDoor ? 1.01f : 0.88f, shopDoor ? 1.7f : 0.95f, lit, (floor + column) % 3 == 0);
                if (floor == 0 || column % 2 == 0)
                {
                    AddWindow(geometry, palette, new Vector3(post, y, back + 0.075f), 0.78f, 0.83f,
                        false, column % 3 == 1, 180f);
                }
            }

            for (int column = 0; column < 2; column++)
            {
                float z = front + depth * (column + 1f) / 3f;
                bool onLeft = x > 0f;
                AddWindow(geometry, palette, new Vector3(onLeft ? left - 0.08f : right + 0.08f, y, z),
                    0.76f, 0.88f, false, column == 0, onLeft ? 90f : -90f);
            }
        }

        Vector3 canopy = new Vector3(x - 0.72f, Mathf.Min(2.22f, height * 0.73f), front - 0.56f);
        geometry.Box(warmWall ? palette.rust : palette.roof, canopy, new Vector3(width * 0.42f, 0.15f, 0.96f));
        geometry.Box(palette.iron, canopy + new Vector3(0f, -0.09f, -0.47f), new Vector3(width * 0.42f, 0.18f, 0.09f));
        for (int piece = 0; piece < 7; piece++)
        {
            Vector3 chip = new Vector3(x + Range(random, -width * 0.47f, width * 0.47f),
                Range(random, 0.46f, Mathf.Max(0.52f, height - 0.35f)), front - 0.016f);
            geometry.Box(piece % 3 == 0 ? palette.spalled : palette.darkWall, chip,
                new Vector3(Range(random, 0.13f, 0.45f), Range(random, 0.055f, 0.13f), 0.026f));
        }
    }

    private static void AddParapet(CityGeometry geometry, CityMaterials palette, float left, float right, float front, float back, float height)
    {
        float x = (left + right) * 0.5f;
        float width = right - left;
        float depth = back - front;
        float y = height + 0.28f;
        geometry.Box(palette.kerb, new Vector3(x, y, back), new Vector3(width + 0.16f, 0.31f, 0.22f));
        geometry.Box(palette.kerb, new Vector3(left, y, (front + back) * 0.5f), new Vector3(0.22f, 0.31f, depth));
        geometry.Box(palette.kerb, new Vector3(right, y, (front + back) * 0.5f), new Vector3(0.22f, 0.31f, depth));
        geometry.Box(palette.kerb, new Vector3(left + width * 0.21f, y, front), new Vector3(width * 0.42f, 0.31f, 0.24f));
        geometry.Box(palette.kerb, new Vector3(right - width * 0.18f, y, front), new Vector3(width * 0.36f, 0.31f, 0.24f));
        geometry.Beam(palette.iron, new Vector3(left + width * 0.37f, y, front),
            new Vector3(left + width * 0.57f, y - 0.19f, front + 0.2f), 0.046f);
    }

    private static void AddWindow(CityGeometry geometry, CityMaterials palette, Vector3 center, float width, float height,
        bool lit, bool boarded, float yaw = 0f)
    {
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 outwards = rotation * Vector3.back;
        Vector3 across = rotation * Vector3.right;
        geometry.Box(palette.kerb, center, new Vector3(width + 0.15f, height + 0.15f, 0.105f), rotation);
        geometry.Box(lit ? palette.windowGlow : palette.window, center + outwards * 0.061f,
            new Vector3(width, height, 0.047f), rotation);
        geometry.Box(palette.iron, center + outwards * 0.085f, new Vector3(width, 0.03f, 0.025f), rotation);
        geometry.Box(palette.iron, center + outwards * 0.085f, new Vector3(0.035f, height, 0.025f), rotation);
        geometry.Box(palette.concrete, center + new Vector3(0f, -height * 0.5f, 0f) + outwards * 0.05f,
            new Vector3(width + 0.22f, 0.065f, 0.18f), rotation);
        if (boarded)
        {
            Vector3 board = center + outwards * 0.119f;
            geometry.Beam(palette.board, board - across * (width * 0.47f) - Vector3.up * (height * 0.25f),
                board + across * (width * 0.46f) + Vector3.up * (height * 0.23f), 0.13f);
        }
    }

    private static void ScatterRubble(CityGeometry geometry, CityMaterials palette, Vector3 center, System.Random random)
    {
        for (int piece = 0; piece < 13; piece++)
        {
            float offsetX = Range(random, -0.95f, 0.95f);
            float offsetZ = Range(random, -0.87f, 0.87f);
            float width = Range(random, 0.075f, 0.36f);
            float height = Range(random, 0.035f, 0.16f);
            Material material = piece % 3 == 0 ? palette.rust : piece % 3 == 1 ? palette.spalled : palette.kerb;
            geometry.Box(material, center + new Vector3(offsetX, height * 0.35f, offsetZ),
                new Vector3(width, height, Range(random, 0.07f, 0.29f)),
                Quaternion.Euler(Range(random, -16f, 20f), Range(random, 0f, 180f), Range(random, -17f, 20f)));
        }
    }

    private static void BuildWrecks(ArenaMapBuilder map, CityMaterials palette)
    {
        Transform street = map.Group("Abandoned Vehicles");
        AddSaloon(map, street, palette, "Burned saloon", new Vector3(-6.8f, 0f, 7.35f), -22f, palette.carTeal);
        AddSaloon(map, street, palette, "Crumpled patrol car", new Vector3(7.1f, 0f, -4.85f), 36f, palette.carWhite);
        AddSaloon(map, street, palette, "Abandoned sedan", new Vector3(5.05f, 0f, 12.1f), -13f, palette.rust);
        AddBus(map, street, palette, new Vector3(-8.1f, 0f, -9.8f), -10f);
    }

    private static void AddSaloon(ArenaMapBuilder map, Transform parent, CityMaterials palette, string name,
        Vector3 position, float yaw, Material paint)
    {
        Transform wreck = map.Group(name, parent);
        wreck.localPosition = position;
        wreck.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var geometry = new CityGeometry();
        geometry.Hull(paint, palette.soot, 0.41f, 0.84f, 1.84f, 0.37f, 0.91f, 1.97f, 0.74f, 0.19f);
        geometry.Hull(palette.window, paint, 0.93f, 0.84f, 1.08f, -0.06f, 0.73f, 0.72f, 1.37f, 0.12f);
        geometry.Box(paint, new Vector3(0f, 1.39f, -0.04f), new Vector3(1.4f, 0.07f, 1.43f));
        geometry.Box(palette.soot, new Vector3(-0.23f, 0.925f, 1.23f), new Vector3(0.97f, 0.035f, 1.02f),
            Quaternion.Euler(0f, -7f, 0f));
        geometry.Box(palette.iron, new Vector3(-0.12f, 0.5f, 1.94f), new Vector3(1.54f, 0.15f, 0.1f),
            Quaternion.Euler(0f, -8f, 8f));
        geometry.Box(palette.iron, new Vector3(0.04f, 0.52f, -1.94f), new Vector3(1.58f, 0.17f, 0.12f));
        geometry.Box(palette.kerb, new Vector3(0.59f, 0.71f, 1.91f), new Vector3(0.26f, 0.14f, 0.05f));
        geometry.Box(palette.rust, new Vector3(-0.65f, 0.7f, -1.93f), new Vector3(0.22f, 0.12f, 0.05f));
        geometry.Beam(paint, new Vector3(-0.76f, 0.95f, 1.08f), new Vector3(-0.65f, 1.38f, 0.63f), 0.055f);
        geometry.Beam(paint, new Vector3(0.77f, 0.95f, 1.08f), new Vector3(0.66f, 1.38f, 0.63f), 0.055f);
        for (int side = -1; side <= 1; side += 2)
        {
            geometry.Box(paint, new Vector3(side * 0.817f, 1.12f, -0.12f), new Vector3(0.04f, 0.32f, 0.065f));
            geometry.Box(palette.iron, new Vector3(side * 0.93f, 0.78f, 0.15f), new Vector3(0.035f, 0.042f, 0.15f));
            AddWheel(geometry, palette, side, 1.18f, 0.78f, 0.3f);
            AddWheel(geometry, palette, side, -1.17f, 0.78f, 0.3f);
        }
        if (paint == palette.carWhite)
        {
            geometry.Box(palette.carTeal, new Vector3(0f, 1.452f, 0f), new Vector3(0.87f, 0.073f, 0.16f));
            geometry.Box(palette.rust, new Vector3(0.27f, 1.48f, 0f), new Vector3(0.29f, 0.064f, 0.16f));
        }
        Collider(wreck, "Wreck body", new Vector3(0f, 0.64f, 0f), new Vector3(1.83f, 1.28f, 3.76f));
        geometry.Save(map, wreck, name, true);
    }

    private static void AddBus(ArenaMapBuilder map, Transform parent, CityMaterials palette, Vector3 position, float yaw)
    {
        Transform bus = map.Group("Burned shuttle bus", parent);
        bus.localPosition = position;
        bus.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var geometry = new CityGeometry();
        geometry.Box(palette.soot, new Vector3(0f, 1.18f, 0f), new Vector3(2.13f, 1.65f, 6.4f));
        geometry.Box(palette.board, new Vector3(0f, 2.13f, 0f), new Vector3(2.19f, 0.17f, 6.36f));
        geometry.Box(palette.carWhite, new Vector3(0f, 0.92f, 0f), new Vector3(2.2f, 0.81f, 6.46f));
        geometry.Box(palette.board, new Vector3(0f, 1.25f, 0f), new Vector3(2.22f, 0.15f, 6.48f));
        geometry.Box(palette.iron, new Vector3(0f, 0.55f, 3.23f), new Vector3(2.18f, 0.14f, 0.12f));
        geometry.Box(palette.window, new Vector3(0f, 1.72f, 3.224f), new Vector3(1.79f, 0.53f, 0.08f));
        geometry.Box(palette.iron, new Vector3(0f, 1.72f, 3.28f), new Vector3(0.09f, 0.57f, 0.06f));
        for (int side = -1; side <= 1; side += 2)
        {
            AddWheel(geometry, palette, side, 1.88f, 0.96f, 0.38f);
            AddWheel(geometry, palette, side, -1.87f, 0.96f, 0.38f);
            for (int pane = 0; pane < 6; pane++)
            {
                float z = -2.63f + pane * 1.045f;
                geometry.Box(palette.window, new Vector3(side * 1.077f, 1.69f, z), new Vector3(0.044f, 0.5f, 0.87f));
                geometry.Box(palette.board, new Vector3(side * 1.107f, 1.71f, z + 0.48f), new Vector3(0.065f, 0.65f, 0.09f));
            }
        }
        Collider(bus, "Bus body", new Vector3(0f, 1.02f, 0f), new Vector3(2.22f, 2.04f, 6.48f));
        geometry.Save(map, bus, "City Shuttle Bus", true);
    }

    private static void AddWheel(CityGeometry geometry, CityMaterials palette, int side, float z, float axisOffset, float radius)
    {
        Vector3 inside = new Vector3(side * (axisOffset - 0.14f), radius + 0.025f, z);
        Vector3 outside = new Vector3(side * (axisOffset + 0.19f), radius + 0.025f, z);
        geometry.Tube(palette.soot, inside, outside, radius, 12);
        geometry.Tube(palette.utilityMetal, Vector3.Lerp(inside, outside, 0.9f), outside + Vector3.right * (side * 0.025f), radius * 0.58f, 10);
        geometry.Tube(palette.iron, outside, outside + Vector3.right * (side * 0.047f), radius * 0.25f, 8);
    }

    private static void BuildStreetDressing(ArenaMapBuilder map, CityMaterials palette)
    {
        Transform dressing = map.Group("Street Fixtures and Barricades");
        var geometry = new CityGeometry();
        AddLamp(geometry, palette, new Vector3(-7.79f, 0.07f, 7.85f), 90f, true);
        AddLamp(geometry, palette, new Vector3(7.85f, 0.07f, -7.79f), -90f, true);
        AddLamp(geometry, palette, new Vector3(7.79f, 0.07f, 7.85f), 0f, false);
        AddLamp(geometry, palette, new Vector3(-7.85f, 0.07f, -7.79f), 165f, false);
        AddFence(geometry, palette, new Vector3(10.35f, 0.07f, 7.9f), new Vector3(16f, 0.07f, 7.9f));
        AddFence(geometry, palette, new Vector3(-10.5f, 0.07f, -6.85f), new Vector3(-14.6f, 0.07f, -6.85f));
        AddConcreteBarrier(map, dressing, geometry, palette, new Vector3(-7.8f, 0f, 4.55f), 22f);
        AddConcreteBarrier(map, dressing, geometry, palette, new Vector3(7.8f, 0f, 5.1f), -22f);
        AddConcreteBarrier(map, dressing, geometry, palette, new Vector3(9.2f, 0f, -4.5f), -27f);
        map.Prop(dressing, "Decorations/Barrel_005.prefab", new Vector3(-7.7f, 0f, -5.6f), 22f, 0.84f);
        map.Prop(dressing, "Decorations/Barrier_004.prefab", new Vector3(7.9f, 0f, 8.3f), -15f, 0.82f);
        map.Prop(dressing, "Decorations/Tires_001.prefab", new Vector3(-8.7f, 0f, 6f), 15f, 0.87f);
        map.Prop(dressing, "Decorations/Box_005.prefab", new Vector3(8f, 0f, -6.85f), -15f, 0.68f);
        geometry.Save(map, dressing, "City Street Fixtures", true);
    }

    private static void AddLamp(CityGeometry geometry, CityMaterials palette, Vector3 foot, float yaw, bool working)
    {
        Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
        Vector3 crown = foot + Vector3.up * 3.09f;
        Vector3 tip = foot + heading * new Vector3(0f, 3.2f, 0.87f);
        geometry.Tube(palette.iron, foot, crown, 0.058f, 8);
        geometry.Tube(palette.iron, crown, tip, 0.041f, 8);
        geometry.Tube(palette.utilityMetal, foot, foot + Vector3.up * 0.33f, 0.112f, 8);
        geometry.Box(palette.iron, tip, new Vector3(0.29f, 0.14f, 0.39f), heading);
        geometry.Box(working ? palette.windowGlow : palette.window, tip - Vector3.up * 0.077f,
            new Vector3(0.22f, 0.035f, 0.29f), heading);
        if (!working)
        {
            Vector3 signal = foot + heading * new Vector3(0.06f, 2.25f, 0.23f);
            geometry.Box(palette.iron, signal, new Vector3(0.29f, 0.62f, 0.16f), heading);
            for (int lens = 0; lens < 3; lens++)
            {
                Vector3 origin = signal + heading * new Vector3(0f, 0.18f - 0.18f * lens, -0.083f);
                geometry.Tube(lens == 0 ? palette.rust : palette.window, origin, origin + heading * Vector3.back * 0.05f, 0.074f, 10);
            }
        }
    }

    private static void AddFence(CityGeometry geometry, CityMaterials palette, Vector3 start, Vector3 end)
    {
        const float height = 1.58f;
        Vector3 vertical = Vector3.up * height;
        Vector3 along = (end - start).normalized;
        float length = Vector3.Distance(start, end);
        geometry.Beam(palette.iron, start + vertical, end + vertical, 0.052f);
        geometry.Beam(palette.iron, start + Vector3.up * 0.08f, end + Vector3.up * 0.08f, 0.044f);
        for (int post = 0; post <= 3; post++)
        {
            Vector3 point = Vector3.Lerp(start, end, post / 3f);
            geometry.Tube(palette.iron, point, point + vertical + Vector3.up * 0.08f, 0.045f, 6);
        }
        for (float offset = -height; offset < length; offset += 0.23f)
        {
            float begin = Mathf.Max(0f, offset);
            float finish = Mathf.Min(length, offset + height);
            if (finish - begin < 0.061f)
                continue;
            Vector3 point = start + along * begin;
            Vector3 next = start + along * finish;
            float firstHeight = begin - offset;
            float lastHeight = finish - offset;
            geometry.Beam(palette.utilityMetal, point + Vector3.up * firstHeight, next + Vector3.up * lastHeight, 0.011f);
            geometry.Beam(palette.utilityMetal, point + Vector3.up * (height - firstHeight),
                next + Vector3.up * (height - lastHeight), 0.011f);
        }
    }

    private static void AddConcreteBarrier(ArenaMapBuilder map, Transform parent, CityGeometry geometry,
        CityMaterials palette, Vector3 position, float yaw)
    {
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        map.Box(parent, "Concrete barricade", position + Vector3.up * 0.34f, new Vector3(2.42f, 0.68f, 0.59f),
            palette.kerb, true, yaw);
        geometry.Box(palette.concrete, position + Vector3.up * 0.71f, new Vector3(2.4f, 0.085f, 0.39f), rotation);
        for (int stripe = 0; stripe < 6; stripe++)
        {
            float x = -0.94f + stripe * 0.37f;
            Vector3 from = position + rotation * new Vector3(x - 0.12f, 0.26f, -0.304f);
            Vector3 to = position + rotation * new Vector3(x + 0.1f, 0.61f, -0.304f);
            geometry.Beam(stripe % 2 == 0 ? palette.rust : palette.crosswalk, from, to, 0.093f);
        }
    }

    private static void BuildAtmosphere(ArenaMapBuilder map, CityMaterials palette)
    {
        Transform atmosphere = map.Group("Night Lighting and Edge Haze");
        PointLight(map, atmosphere, "West sodium spill", new Vector3(-7.15f, 2.7f, 5.9f),
            new Color(1f, 0.43f, 0.14f), 7.5f, 5f);
        PointLight(map, atmosphere, "Southeast fire glow", new Vector3(6.95f, 0.8f, -5.9f),
            new Color(1f, 0.26f, 0.055f), 5.3f, 4.1f);
        PointLight(map, atmosphere, "Service yard green light", new Vector3(10.1f, 1.15f, 8.15f),
            new Color(0.18f, 0.89f, 0.38f), 3.8f, 3.3f);

        AddParticles(map, atmosphere, "Service yard haze", new Vector3(10.45f, 0.24f, 8.4f), palette.smoke,
            new Color(0.28f, 0.55f, 0.33f), 0.26f, 2.15f, 1.9f, 0.15f, 4.4f, 12, 2789u);
        AddParticles(map, atmosphere, "Southwest haze", new Vector3(-10.06f, 0.26f, -6.96f), palette.smoke,
            new Color(0.26f, 0.57f, 0.4f), 0.2f, 1.82f, 1.55f, 0.14f, 4f, 10, 7877u);
        AddParticles(map, atmosphere, "Roofline smoke", new Vector3(-7.2f, 0.6f, 6.7f), palette.smoke,
            new Color(0.22f, 0.24f, 0.25f), 0.27f, 1.14f, 0.3f, 0.33f, 2.8f, 10, 1637u);
        AddParticles(map, atmosphere, "Wreck flame", new Vector3(7.04f, 0.35f, -5.96f), palette.fire,
            new Color(1f, 0.47f, 0.12f), 0.8f, 0.55f, 0.17f, 0.84f, 0.62f, 14, 3251u);
        AddParticles(map, atmosphere, "North wreck flame", new Vector3(-7.2f, 0.3f, 6.62f), palette.fire,
            new Color(1f, 0.42f, 0.12f), 0.73f, 0.47f, 0.22f, 0.77f, 0.61f, 11, 9079u);
    }

    private static void PointLight(ArenaMapBuilder map, Transform parent, string name, Vector3 position, Color color,
        float range, float intensity)
    {
        Transform source = map.Group(name, parent);
        source.localPosition = position;
        Light light = source.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
    }

    private static void AddParticles(ArenaMapBuilder map, Transform parent, string name, Vector3 position, Material material,
        Color color, float alpha, float size, float spread, float speed, float lifetime, int maxParticles, uint seed)
    {
        Transform emitter = map.Group(name, parent);
        emitter.localPosition = position;
        emitter.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem particles = emitter.gameObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        particles.useAutoRandomSeed = false;
        particles.randomSeed = seed;
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 5f;
        main.playOnAwake = true;
        main.maxParticles = maxParticles;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.64f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.52f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.63f, size);
        main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = maxParticles / lifetime * 0.82f;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 13f;
        shape.radius = spread;
        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color * 0.72f, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.21f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        ParticleSystemRenderer renderer = emitter.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void Collider(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var collider = new GameObject(name, typeof(BoxCollider));
        collider.transform.SetParent(parent, false);
        collider.transform.localPosition = center;
        collider.GetComponent<BoxCollider>().size = size;
    }

    private static float Range(System.Random random, float min, float max)
    {
        return min + (max - min) * (float)random.NextDouble();
    }

    private sealed class CityMaterials
    {
        internal readonly Material asphalt;
        internal readonly Material backdropAsphalt;
        internal readonly Material wetAsphalt;
        internal readonly Material repair;
        internal readonly Material crack;
        internal readonly Material crosswalk;
        internal readonly Material wornPaint;
        internal readonly Material yellowPaint;
        internal readonly Material concrete;
        internal readonly Material kerb;
        internal readonly Material joint;
        internal readonly Material brick;
        internal readonly Material plaster;
        internal readonly Material spalled;
        internal readonly Material darkWall;
        internal readonly Material roof;
        internal readonly Material window;
        internal readonly Material windowGlow;
        internal readonly Material iron;
        internal readonly Material utilityMetal;
        internal readonly Material rust;
        internal readonly Material board;
        internal readonly Material soot;
        internal readonly Material carTeal;
        internal readonly Material carWhite;
        internal readonly Material smoke;
        internal readonly Material fire;

        internal CityMaterials(ArenaMapBuilder map)
        {
            Texture2D noise = map.Save(MakeMicrotexture(), "City Grain.asset");
            Texture2D particles = map.Save(MakeParticleTexture(), "City Particle Falloff.asset");
            asphalt = map.Material("City Wet Asphalt", new Color(0.235f, 0.275f, 0.32f), 0.42f, noise);
            backdropAsphalt = map.Material("City Asphalt Base", asphalt.GetColor("_BaseColor"), 0.42f, noise,
                m_backdropSize / 2.45f);
            wetAsphalt = map.Material("City Dark Wet Patches", new Color(0.17f, 0.203f, 0.243f), 0.57f, noise);
            repair = map.Material("City Road Repairs", new Color(0.248f, 0.264f, 0.28f), 0.24f, noise);
            crack = map.Material("City Surface Fissures", new Color(0.115f, 0.14f, 0.17f), 0.16f);
            crosswalk = map.Material("City Worn Crosswalk", new Color(0.42f, 0.44f, 0.42f), 0.16f, noise);
            wornPaint = map.Material("City Distressed Road Paint", new Color(0.344f, 0.37f, 0.37f), 0.16f, noise);
            yellowPaint = map.Material("City Faded Lane Paint", new Color(0.40f, 0.35f, 0.23f), 0.21f, noise);
            concrete = map.Material("City Weathered Concrete", new Color(0.31f, 0.32f, 0.31f), 0.16f, noise);
            kerb = map.Material("City Cut Kerb", new Color(0.36f, 0.37f, 0.36f), 0.2f, noise);
            joint = map.Material("City Sidewalk Joints", new Color(0.185f, 0.205f, 0.22f), 0.16f);
            brick = map.Material("City Sooted Brick", new Color(0.32f, 0.237f, 0.205f), 0.15f,
                map.Save(MakeMasonryTexture(), "City Irregular Brick.asset"));
            plaster = map.Material("City Plaster", new Color(0.29f, 0.32f, 0.337f), 0.19f, noise);
            spalled = map.Material("City Plaster Chips", new Color(0.385f, 0.36f, 0.31f), 0.12f, noise);
            darkWall = map.Material("City Water Stains", new Color(0.211f, 0.21f, 0.208f), 0.19f, noise);
            roof = map.Material("City Tarred Roof", new Color(0.18f, 0.205f, 0.235f), 0.3f, noise);
            window = map.Material("City Cold Broken Glass", new Color(0.095f, 0.126f, 0.151f), 0.56f);
            windowGlow = map.Material("City Amber Windows", new Color(0.65f, 0.32f, 0.11f), 0.18f);
            windowGlow.EnableKeyword("_EMISSION");
            windowGlow.SetColor("_EmissionColor", new Color(0.82f, 0.3f, 0.072f));
            EditorUtility.SetDirty(windowGlow);
            AssetDatabase.SaveAssetIfDirty(windowGlow);
            iron = map.Material("City Painted Iron", new Color(0.128f, 0.151f, 0.164f), 0.33f, noise);
            utilityMetal = map.Material("City Utility Steel", new Color(0.27f, 0.291f, 0.29f), 0.28f, noise);
            rust = map.Material("City Burned Orange", new Color(0.39f, 0.19f, 0.103f), 0.23f, noise);
            board = map.Material("City Old Boarding", new Color(0.31f, 0.255f, 0.18f), 0.17f, noise);
            soot = map.Material("City Charred Rubber", new Color(0.11f, 0.117f, 0.122f), 0.17f, noise);
            carTeal = map.Material("City Faded Petrol Paint", new Color(0.18f, 0.31f, 0.33f), 0.33f, noise);
            carWhite = map.Material("City Faded Ivory Paint", new Color(0.42f, 0.422f, 0.364f), 0.32f, noise);
            smoke = ParticleMaterial(map, "City Soft Haze", particles, false);
            fire = ParticleMaterial(map, "City Fire Glow", particles, true);
        }

        private static Texture2D MakeMicrotexture()
        {
            const int size = 256;
            var random = new System.Random(5227);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float aggregate = Mathf.PerlinNoise(x * 0.12f + 19.2f, y * 0.12f + 7.4f);
                    float wear = Mathf.PerlinNoise(x * 0.035f + 0.24f, y * 0.035f + 21.7f);
                    float grain = Range(random, -22f, 20f);
                    byte value = (byte)Mathf.Clamp(165f + aggregate * 55f + wear * 24f + grain, 0f, 255f);
                    pixels[y * size + x] = new Color32(value, value, value, 255);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.anisoLevel = 4;
            return texture;
        }

        private static Texture2D MakeMasonryTexture()
        {
            const int size = 256;
            const int brickWidth = 64;
            const int brickHeight = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];
            var random = new System.Random(11701);
            for (int y = 0; y < size; y++)
            {
                int row = y / brickHeight;
                for (int x = 0; x < size; x++)
                {
                    int adjusted = x + row % 2 * (brickWidth / 2);
                    int cell = adjusted / brickWidth;
                    bool mortar = y % brickHeight < 2 || adjusted % brickWidth < 2;
                    int variation = (cell * 11 + row * 17) % 33;
                    byte value = (byte)Mathf.Clamp((mortar ? 130 : 172 + variation) + Range(random, -14f, 14f), 0f, 255f);
                    pixels[y * size + x] = new Color32(value, value, value, 255);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            texture.wrapMode = TextureWrapMode.Repeat;
            return texture;
        }

        private static Texture2D MakeParticleTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 point = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
                    float falloff = Mathf.Clamp01(1f - point.magnitude);
                    float noise = Mathf.PerlinNoise(x * 0.12f + 8.4f, y * 0.12f + 2.6f);
                    float alpha = Mathf.Pow(falloff, 1.7f) * Mathf.Lerp(0.57f, 1f, noise);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true);
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private static Material ParticleMaterial(ArenaMapBuilder map, string name, Texture2D texture, bool additive)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
            material.SetTexture("_BaseMap", texture);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return map.Save(material, name + ".mat");
        }
    }

    private sealed class CityGeometry
    {
        private readonly Dictionary<Material, MaterialMesh> m_parts = new();

        internal void Top(Material material, Vector3 center, float width, float depth, float yaw = 0f)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            float x = width * 0.5f;
            float z = depth * 0.5f;
            Quad(material, center + rotation * new Vector3(-x, 0f, -z), center + rotation * new Vector3(-x, 0f, z),
                center + rotation * new Vector3(x, 0f, z), center + rotation * new Vector3(x, 0f, -z));
        }

        internal void Patch(Material material, Vector3 center, float radiusX, float radiusZ, System.Random random)
        {
            var rim = new Vector3[9];
            for (int i = 0; i < rim.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / rim.Length;
                float scale = Range(random, 0.68f, 1.12f);
                rim[i] = center + new Vector3(Mathf.Cos(angle) * radiusX, 0f, Mathf.Sin(angle) * radiusZ) * scale;
            }
            for (int i = 0; i < rim.Length; i++)
                Part(material).Triangle(center, rim[(i + 1) % rim.Length], rim[i]);
        }

        internal void Stroke(Material material, Vector3 a, Vector3 b, float width)
        {
            Vector3 offset = Vector3.Cross(Vector3.up, b - a).normalized * (width * 0.5f);
            Quad(material, a - offset, b - offset, b + offset, a + offset);
        }

        internal void Beam(Material material, Vector3 a, Vector3 b, float width)
        {
            Vector3 direction = b - a;
            Box(material, (a + b) * 0.5f, new Vector3(width, direction.magnitude, width),
                Quaternion.FromToRotation(Vector3.up, direction));
        }

        internal void Box(Material material, Vector3 center, Vector3 size)
        {
            Box(material, center, size, Quaternion.identity);
        }

        internal void Box(Material material, Vector3 center, Vector3 size, Quaternion rotation)
        {
            float x = size.x * 0.5f;
            float y = size.y * 0.5f;
            float z = size.z * 0.5f;
            Vector3 a = center + rotation * new Vector3(-x, -y, -z);
            Vector3 b = center + rotation * new Vector3(x, -y, -z);
            Vector3 c = center + rotation * new Vector3(x, -y, z);
            Vector3 d = center + rotation * new Vector3(-x, -y, z);
            Vector3 e = center + rotation * new Vector3(-x, y, -z);
            Vector3 f = center + rotation * new Vector3(x, y, -z);
            Vector3 g = center + rotation * new Vector3(x, y, z);
            Vector3 h = center + rotation * new Vector3(-x, y, z);
            Quad(material, a, b, c, d);
            Quad(material, e, h, g, f);
            Quad(material, a, e, f, b);
            Quad(material, b, f, g, c);
            Quad(material, c, g, h, d);
            Quad(material, d, h, e, a);
        }

        internal void Tube(Material material, Vector3 a, Vector3 b, float radius, int sides)
        {
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, b - a);
            MaterialMesh mesh = Part(material);
            for (int side = 0; side < sides; side++)
            {
                float firstAngle = side * Mathf.PI * 2f / sides;
                float nextAngle = (side + 1) * Mathf.PI * 2f / sides;
                Vector3 first = rotation * new Vector3(Mathf.Cos(firstAngle), 0f, Mathf.Sin(firstAngle)) * radius;
                Vector3 next = rotation * new Vector3(Mathf.Cos(nextAngle), 0f, Mathf.Sin(nextAngle)) * radius;
                mesh.Quad(a + first, b + first, b + next, a + next);
                mesh.Triangle(a, a + first, a + next);
                mesh.Triangle(b, b + next, b + first);
            }
        }

        internal void Hull(Material sideMaterial, Material deckMaterial, float lowerY, float lowerWidth, float lowerLength,
            float offsetZ, float upperWidth, float upperLength, float upperY, float chamfer)
        {
            Vector3[] lower = HullLoop(lowerY, lowerWidth, lowerLength, offsetZ, chamfer);
            Vector3[] upper = HullLoop(upperY, upperWidth, upperLength, offsetZ, chamfer);
            Vector3 center = new Vector3(0f, upperY, offsetZ);
            for (int i = 0; i < lower.Length; i++)
            {
                int next = (i + 1) % lower.Length;
                Quad(sideMaterial, lower[i], upper[i], upper[next], lower[next]);
                Part(deckMaterial).Triangle(center, upper[next], upper[i]);
            }
        }

        private static Vector3[] HullLoop(float y, float width, float length, float z, float cut)
        {
            return new[]
            {
                new Vector3(width, y, z - length + cut), new Vector3(width, y, z + length - cut),
                new Vector3(width - cut, y, z + length), new Vector3(-width + cut, y, z + length),
                new Vector3(-width, y, z + length - cut), new Vector3(-width, y, z - length + cut),
                new Vector3(-width + cut, y, z - length), new Vector3(width - cut, y, z - length)
            };
        }

        internal void Save(ArenaMapBuilder map, Transform parent, string name, bool castShadows)
        {
            // Keep each block within its own culling bounds while sharing a renderer across matching surfaces.
            var combined = new Mesh { name = name };
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int[]>();
            var materials = new List<Material>();
            foreach (KeyValuePair<Material, MaterialMesh> pair in m_parts)
            {
                int offset = vertices.Count;
                vertices.AddRange(pair.Value.vertices);
                uvs.AddRange(pair.Value.uvs);
                int[] indices = pair.Value.triangles.ToArray();
                for (int i = 0; i < indices.Length; i++)
                    indices[i] += offset;
                triangles.Add(indices);
                materials.Add(pair.Key);
            }
            if (vertices.Count > 65535)
                combined.indexFormat = IndexFormat.UInt32;
            combined.SetVertices(vertices);
            combined.SetUVs(0, uvs);
            combined.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++)
                combined.SetTriangles(triangles[i], i, false);
            combined.RecalculateNormals();
            combined.RecalculateBounds();
            Transform group = map.Group(name + " Detail", parent);
            group.gameObject.AddComponent<MeshFilter>().sharedMesh = map.Save(combined, name + ".asset");
            MeshRenderer renderer = group.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials.ToArray();
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        private MaterialMesh Part(Material material)
        {
            if (!m_parts.TryGetValue(material, out MaterialMesh mesh))
            {
                mesh = new MaterialMesh();
                m_parts.Add(material, mesh);
            }
            return mesh;
        }

        private void Quad(Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Part(material).Quad(a, b, c, d);
        }

        private sealed class MaterialMesh
        {
            internal readonly List<Vector3> vertices = new();
            internal readonly List<Vector2> uvs = new();
            internal readonly List<int> triangles = new();

            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int index = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                Vector3 u = (d - a).normalized;
                Vector3 v = (b - a).normalized;
                uvs.Add(Uv(a, u, v));
                uvs.Add(Uv(b, u, v));
                uvs.Add(Uv(c, u, v));
                uvs.Add(Uv(d, u, v));
                triangles.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
            }

            internal void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                int index = vertices.Count;
                vertices.AddRange(new[] { a, b, c });
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                Vector3 u = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.85f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(normal, u).normalized;
                uvs.Add(Uv(a, u, v));
                uvs.Add(Uv(b, u, v));
                uvs.Add(Uv(c, u, v));
                triangles.AddRange(new[] { index, index + 1, index + 2 });
            }

            private static Vector2 Uv(Vector3 point, Vector3 u, Vector3 v)
            {
                return new Vector2(Vector3.Dot(point, u), Vector3.Dot(point, v)) / 2.45f;
            }
        }
    }
}
