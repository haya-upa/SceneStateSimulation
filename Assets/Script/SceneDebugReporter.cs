using System.Collections.Generic;
using UnityEngine;

public static class SceneDebugReporter
{
    public static void ReportSceneGeometryProblems(
        List<GameObject> furnitureObjects,
        List<GameObject> wallObjects,
        List<GameObject> floorObjects,
        float yTolerance = 0.02f,
        float overlapTolerance = 0.001f
    )
    {
        if (furnitureObjects == null) furnitureObjects = new List<GameObject>();
        if (wallObjects == null) wallObjects = new List<GameObject>();
        if (floorObjects == null) floorObjects = new List<GameObject>();

        int furnitureWallCount = 0;
        int furnitureFurnitureCount = 0;
        int furnitureFloorSinkCount = 0;
        int furnitureFloorFloatCount = 0;
        int wallFloorSinkCount = 0;
        int wallFloorFloatCount = 0;

        HashSet<string> problemFurnitureNames = new HashSet<string>();
        HashSet<string> problemWallNames = new HashSet<string>();

        Debug.Log("=== Scene Geometry Check Start ===");

        furnitureWallCount = ReportFurnitureWallOverlaps(
            furnitureObjects,
            wallObjects,
            problemFurnitureNames,
            problemWallNames,
            overlapTolerance
        );

        furnitureFurnitureCount = ReportFurnitureFurnitureOverlaps(
            furnitureObjects,
            problemFurnitureNames,
            overlapTolerance
        );

        ReportFurnitureFloorContacts(
            furnitureObjects,
            floorObjects,
            problemFurnitureNames,
            yTolerance,
            out furnitureFloorSinkCount,
            out furnitureFloorFloatCount
        );

        ReportWallFloorContacts(
            wallObjects,
            floorObjects,
            problemWallNames,
            yTolerance,
            out wallFloorSinkCount,
            out wallFloorFloatCount
        );

        Debug.Log(
            "=== Scene Geometry Check Result ===\n" +
            "家具-壁 めり込み件数: " + furnitureWallCount + "\n" +
            "家具-家具 めり込み件数: " + furnitureFurnitureCount + "\n" +
            "家具-床 沈み件数: " + furnitureFloorSinkCount + "\n" +
            "家具-床 浮き件数: " + furnitureFloorFloatCount + "\n" +
            "壁-床 沈み件数: " + wallFloorSinkCount + "\n" +
            "壁-床 浮き件数: " + wallFloorFloatCount + "\n" +
            "問題のある家具数: " + problemFurnitureNames.Count + "\n" +
            "問題のある家具名: " + JoinNames(problemFurnitureNames) + "\n" +
            "問題のある壁数: " + problemWallNames.Count + "\n" +
            "問題のある壁名: " + JoinNames(problemWallNames)
        );
    }

    public static int ReportFurnitureWallOverlaps(
        List<GameObject> furnitureObjects,
        List<GameObject> wallObjects,
        HashSet<string> problemFurnitureNames,
        HashSet<string> problemWallNames,
        float overlapTolerance
    )
    {
        int count = 0;

        foreach (GameObject furniture in furnitureObjects)
        {
            if (furniture == null) continue;

            Collider furnitureCollider = furniture.GetComponent<Collider>();
            if (furnitureCollider == null) continue;

            foreach (GameObject wall in wallObjects)
            {
                if (wall == null) continue;

                Collider wallCollider = wall.GetComponent<Collider>();
                if (wallCollider == null) continue;

                if (IsOverlapping(
                    furnitureCollider,
                    wallCollider,
                    overlapTolerance,
                    out float penetrationDistance
                ))
                {
                    count++;
                    problemFurnitureNames.Add(furniture.name);
                    problemWallNames.Add(wall.name);

                    Debug.LogWarning(
                        "[家具-壁めり込み] " +
                        "Furniture = " + furniture.name +
                        " / Wall = " + wall.name +
                        " / penetration = " + penetrationDistance.ToString("F4")
                    );
                }
            }
        }

        return count;
    }

    static int ReportFurnitureFurnitureOverlaps(
        List<GameObject> furnitureObjects,
        HashSet<string> problemFurnitureNames,
        float overlapTolerance
    )
    {
        int count = 0;

        for (int i = 0; i < furnitureObjects.Count; i++)
        {
            GameObject a = furnitureObjects[i];
            if (a == null) continue;

            Collider aCollider = a.GetComponent<Collider>();
            if (aCollider == null) continue;

            for (int j = i + 1; j < furnitureObjects.Count; j++)
            {
                GameObject b = furnitureObjects[j];
                if (b == null) continue;

                Collider bCollider = b.GetComponent<Collider>();
                if (bCollider == null) continue;

                if (IsOverlapping(
                    aCollider,
                    bCollider,
                    overlapTolerance,
                    out float penetrationDistance
                ))
                {
                    count++;
                    problemFurnitureNames.Add(a.name);
                    problemFurnitureNames.Add(b.name);

                    Debug.LogWarning(
                        "[家具-家具めり込み] " +
                        a.name +
                        " <-> " +
                        b.name +
                        " / penetration = " + penetrationDistance.ToString("F4")
                    );
                }
            }
        }

        return count;
    }

    static void ReportFurnitureFloorContacts(
        List<GameObject> furnitureObjects,
        List<GameObject> floorObjects,
        HashSet<string> problemFurnitureNames,
        float yTolerance,
        out int sinkCount,
        out int floatCount
    )
    {
        sinkCount = 0;
        floatCount = 0;

        foreach (GameObject furniture in furnitureObjects)
        {
            if (furniture == null) continue;

            Collider furnitureCollider = furniture.GetComponent<Collider>();
            if (furnitureCollider == null) continue;

            Bounds bounds = furnitureCollider.bounds;
            float floorY = GetFloorYForObject(bounds.center, floorObjects);
            float bottomY = bounds.min.y;
            float diff = bottomY - floorY;

            if (diff < -yTolerance)
            {
                sinkCount++;
                problemFurnitureNames.Add(furniture.name);

                Debug.LogWarning(
                    "[家具-床沈み] " +
                    furniture.name +
                    " / bottomY = " + bottomY.ToString("F4") +
                    " / floorY = " + floorY.ToString("F4") +
                    " / diff = " + diff.ToString("F4")
                );
            }
            else if (diff > yTolerance)
            {
                floatCount++;
                problemFurnitureNames.Add(furniture.name);

                Debug.LogWarning(
                    "[家具-床浮き] " +
                    furniture.name +
                    " / bottomY = " + bottomY.ToString("F4") +
                    " / floorY = " + floorY.ToString("F4") +
                    " / diff = " + diff.ToString("F4")
                );
            }
        }
    }

    static void ReportWallFloorContacts(
        List<GameObject> wallObjects,
        List<GameObject> floorObjects,
        HashSet<string> problemWallNames,
        float yTolerance,
        out int sinkCount,
        out int floatCount
    )
    {
        sinkCount = 0;
        floatCount = 0;

        foreach (GameObject wall in wallObjects)
        {
            if (wall == null) continue;

            Collider wallCollider = wall.GetComponent<Collider>();
            if (wallCollider == null) continue;

            Bounds bounds = wallCollider.bounds;
            float floorY = GetFloorYForObject(bounds.center, floorObjects);
            float bottomY = bounds.min.y;
            float diff = bottomY - floorY;

            if (diff < -yTolerance)
            {
                sinkCount++;
                problemWallNames.Add(wall.name);

                Debug.LogWarning(
                    "[壁-床沈み] " +
                    wall.name +
                    " / bottomY = " + bottomY.ToString("F4") +
                    " / floorY = " + floorY.ToString("F4") +
                    " / diff = " + diff.ToString("F4")
                );
            }
            else if (diff > yTolerance)
            {
                floatCount++;
                problemWallNames.Add(wall.name);

                Debug.LogWarning(
                    "[壁-床浮き] " +
                    wall.name +
                    " / bottomY = " + bottomY.ToString("F4") +
                    " / floorY = " + floorY.ToString("F4") +
                    " / diff = " + diff.ToString("F4")
                );
            }
        }
    }

    static bool IsOverlapping(
        Collider a,
        Collider b,
        float overlapTolerance,
        out float penetrationDistance
    )
    {
        penetrationDistance = 0f;

        if (a == null || b == null)
        {
            return false;
        }

        bool computePenetrationResult = Physics.ComputePenetration(
            a,
            a.transform.position,
            a.transform.rotation,
            b,
            b.transform.position,
            b.transform.rotation,
            out Vector3 direction,
            out float distance
        );

        if (computePenetrationResult)
        {
            penetrationDistance = distance;
            return distance > overlapTolerance;
        }

        if (a.bounds.Intersects(b.bounds))
        {
            penetrationDistance = EstimateBoundsOverlap(a.bounds, b.bounds);
            return penetrationDistance > overlapTolerance;
        }

        return false;
    }

    static float EstimateBoundsOverlap(Bounds a, Bounds b)
    {
        float overlapX = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
        float overlapY = Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y);
        float overlapZ = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);

        if (overlapX <= 0f || overlapY <= 0f || overlapZ <= 0f)
        {
            return 0f;
        }

        return Mathf.Min(overlapX, Mathf.Min(overlapY, overlapZ));
    }

    static float GetFloorYForObject(
        Vector3 objectCenter,
        List<GameObject> floorObjects
    )
    {
        float fallbackFloorY = 0f;
        bool foundAnyFloor = false;

        foreach (GameObject floor in floorObjects)
        {
            if (floor == null) continue;

            Collider floorCollider = floor.GetComponent<Collider>();
            if (floorCollider == null) continue;

            Bounds floorBounds = floorCollider.bounds;

            if (!foundAnyFloor)
            {
                fallbackFloorY = floorBounds.max.y;
                foundAnyFloor = true;
            }
            else
            {
                fallbackFloorY = Mathf.Max(fallbackFloorY, floorBounds.max.y);
            }

            bool containsXZ =
                objectCenter.x >= floorBounds.min.x &&
                objectCenter.x <= floorBounds.max.x &&
                objectCenter.z >= floorBounds.min.z &&
                objectCenter.z <= floorBounds.max.z;

            if (containsXZ)
            {
                return floorBounds.max.y;
            }
        }

        return fallbackFloorY;
    }

    static string JoinNames(HashSet<string> names)
    {
        if (names == null || names.Count == 0)
        {
            return "なし";
        }

        return string.Join(", ", names);
    }
}