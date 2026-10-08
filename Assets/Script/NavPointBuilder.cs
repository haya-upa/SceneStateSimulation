using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class FurnitureNavigationPointBuilder
{
    public static List<Vector3> CreateNavigationPoints(
        List<GameObject> furnitureObjects,
        float offsetFromFurniture,
        float navMeshSampleRadius,
        bool createDebugMarkers,
        Transform markerParent = null        // マーカーの親
    )
    {
        List<Vector3> points = new List<Vector3>();

        if (furnitureObjects == null)
        {
            Debug.LogWarning("furnitureObjects が null です");
            return points;
        }

        foreach (GameObject furniture in furnitureObjects)
        {
            if (furniture == null) continue;

            Collider collider = furniture.GetComponent<Collider>();

            if (collider == null)
            {
                Debug.LogWarning("Collider がない家具: " + furniture.name);
                continue;
            }

            Bounds bounds = collider.bounds;

            Vector3 center = bounds.center;
            float x = bounds.extents.x + offsetFromFurniture;
            float z = bounds.extents.z + offsetFromFurniture;

            Vector3[] candidates =
            {
                new Vector3(center.x + x, 0f, center.z),
                new Vector3(center.x - x, 0f, center.z),
                new Vector3(center.x, 0f, center.z + z),
                new Vector3(center.x, 0f, center.z - z)
            };

            foreach (Vector3 candidate in candidates)
            {
                if (NavMesh.SamplePosition(
                    candidate,
                    out NavMeshHit hit,
                    navMeshSampleRadius,
                    NavMesh.AllAreas
                ))
                {
                    Vector3 navPoint = hit.position;
                    points.Add(navPoint);

                    if (createDebugMarkers)
                    {
                        CreateMarker(
                            navPoint,
                            furniture.name,
                            markerParent
                        );
                    }

                    Debug.Log(
                        "家具周辺NavPoint作成: " +
                        furniture.name +
                        " / point = " + navPoint
                    );
                }
            }
        }

        Debug.Log("作成した家具周辺NavPoint数: " + points.Count);

        return points;
    }

    static void CreateMarker(Vector3 position, string furnitureName, Transform markerParent)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "NavPoint_" + furnitureName;
        marker.transform.position = position + Vector3.up * 0.04f;
        marker.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);

        if (markerParent != null)                // 親が指定済みか
        {
            marker.transform.SetParent(
                markerParent,
                true
            );                                   // 親の子にする
        }

        Collider collider = marker.GetComponent<Collider>();
        if (collider != null)
        {
            SafeDestroy(collider);
        }

        Renderer renderer = marker.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material.color = Color.red;
        }
    }

    static void SafeDestroy(Object obj)
    {
        if (obj == null) return;

        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }
}