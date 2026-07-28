using System.Collections.Generic;
using UnityEngine;

public static class FloorBuilder
{
    public static GameObject Create(
        ArchElement floor,
        SceneCoordinate coordinate,
        bool debugObjectSize
    )
    {
        if (floor == null)
        {
            Debug.LogWarning("Floor が null です");
            return null;
        }

        if (floor.points == null || floor.points.Length < 3)
        {
            Debug.LogWarning("Floor points が不足しています: " + floor.id);
            return null;
        }

        GameObject floorObj = new GameObject(
            string.IsNullOrEmpty(floor.id) ? "AutoFloor" : floor.id + "_Floor"
        );

        MeshFilter meshFilter = floorObj.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = floorObj.AddComponent<MeshRenderer>();
        MeshCollider meshCollider = floorObj.AddComponent<MeshCollider>();

        Mesh floorMesh = CreateFloorMeshFromJsonPoints(
            floor.points,
            coordinate
        );

        if (floorMesh == null)
        {
            Debug.LogError("床Mesh生成に失敗しました: " + floor.id);
            Object.Destroy(floorObj);
            return null;
        }

        meshFilter.sharedMesh = floorMesh;
        meshCollider.sharedMesh = floorMesh;

        meshRenderer.sharedMaterial = CreateFloorMaterial();

        if (debugObjectSize)
        {
            Debug.Log(
                "Floor = " + floorObj.name +
                " / vertex count = " + floorMesh.vertexCount +
                " / bounds = " + floorMesh.bounds.size
            );
        }

        return floorObj;
    }

    static Mesh CreateFloorMeshFromJsonPoints(
        float[][] jsonPoints,
        SceneCoordinate coordinate
    )
    {
        const float EPS = 0.0001f;

        List<Vector2> polygon = new List<Vector2>();

        float bottomY = 0f;
        int validPointCount = 0;

        for (int i = 0; i < jsonPoints.Length; i++)
        {
            if (jsonPoints[i] == null || jsonPoints[i].Length < 3)
            {
                continue;
            }

            Vector3 unityPoint = coordinate.ToUnityPosition(
                jsonPoints[i][0],
                jsonPoints[i][1],
                jsonPoints[i][2]
            );

            Vector2 floorPoint = new Vector2(
                unityPoint.x,
                unityPoint.z
            );

            if (polygon.Count == 0 ||
                Vector2.Distance(polygon[polygon.Count - 1], floorPoint) > EPS)
            {
                polygon.Add(floorPoint);
            }

            bottomY += unityPoint.y;
            validPointCount++;
        }

        if (validPointCount < 3)
        {
            Debug.LogError("有効なFloor pointsが3点未満です");
            return null;
        }

        bottomY /= validPointCount;

        // 最初と最後が同じ点なら削除
        if (polygon.Count >= 2 &&
            Vector2.Distance(polygon[0], polygon[polygon.Count - 1]) < EPS)
        {
            polygon.RemoveAt(polygon.Count - 1);
        }

        RemoveCollinearPoints(polygon);

        if (polygon.Count < 3)
        {
            Debug.LogError("床ポリゴンが3点未満になりました");
            return null;
        }

        // Ear clipping用に反時計回りへ統一
        if (SignedArea(polygon) < 0f)
        {
            polygon.Reverse();
        }

        List<int> topTriangles = TriangulatePolygon(polygon);

        if (topTriangles == null || topTriangles.Count < 3)
        {
            Debug.LogError("床ポリゴンの三角形分割に失敗しました");
            return null;
        }

        int n = polygon.Count;

        List<Vector3> vertices = new List<Vector3>();

        // 上面：床面はUnity上で Y=0 に固定
        // 壁底面・家具底面の基準面にする
        for (int i = 0; i < n; i++)
        {
            vertices.Add(new Vector3(
                polygon[i].x,
                0f,
                polygon[i].y
            ));
        }

        // 下面：JSONのFloor.pointsのz値をUnity Yとして使う
        for (int i = 0; i < n; i++)
        {
            vertices.Add(new Vector3(
                polygon[i].x,
                bottomY,
                polygon[i].y
            ));
        }

        List<int> triangles = new List<int>();

        // 上面
        for (int i = 0; i < topTriangles.Count; i += 3)
        {
            triangles.Add(topTriangles[i]);
            triangles.Add(topTriangles[i + 2]);
            triangles.Add(topTriangles[i + 1]);
        }

        // 下面
        for (int i = 0; i < topTriangles.Count; i += 3)
        {
            triangles.Add(topTriangles[i] + n);
            triangles.Add(topTriangles[i + 1] + n);
            triangles.Add(topTriangles[i + 2] + n);
        }

        // 側面
        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;

            int topA = i;
            int topB = next;
            int bottomA = i + n;
            int bottomB = next + n;

            triangles.Add(topA);
            triangles.Add(topB);
            triangles.Add(bottomB);

            triangles.Add(topA);
            triangles.Add(bottomB);
            triangles.Add(bottomA);
        }

        Mesh mesh = new Mesh();
        mesh.name = "FloorMesh_From_JSON";
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    static Material CreateFloorMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material mat = new Material(shader);
        mat.color = new Color(0.45f, 0.55f, 0.65f, 1f);

        return mat;
    }

    static float SignedArea(List<Vector2> points)
    {
        float area = 0f;

        for (int i = 0; i < points.Count; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[(i + 1) % points.Count];

            area += a.x * b.y - b.x * a.y;
        }

        return area * 0.5f;
    }

    static void RemoveCollinearPoints(List<Vector2> points)
    {
        const float EPS = 0.00001f;

        bool removed = true;

        while (removed && points.Count >= 3)
        {
            removed = false;

            for (int i = 0; i < points.Count; i++)
            {
                Vector2 prev = points[(i - 1 + points.Count) % points.Count];
                Vector2 curr = points[i];
                Vector2 next = points[(i + 1) % points.Count];

                Vector2 a = curr - prev;
                Vector2 b = next - curr;

                float cross = Mathf.Abs(a.x * b.y - a.y * b.x);

                if (cross < EPS)
                {
                    points.RemoveAt(i);
                    removed = true;
                    break;
                }
            }
        }
    }

    static List<int> TriangulatePolygon(List<Vector2> points)
    {
        List<int> triangles = new List<int>();
        List<int> indices = new List<int>();

        for (int i = 0; i < points.Count; i++)
        {
            indices.Add(i);
        }

        int guard = 0;

        while (indices.Count > 3 && guard < 10000)
        {
            guard++;

            bool earFound = false;

            for (int i = 0; i < indices.Count; i++)
            {
                int prevIndex = indices[(i - 1 + indices.Count) % indices.Count];
                int currIndex = indices[i];
                int nextIndex = indices[(i + 1) % indices.Count];

                Vector2 prev = points[prevIndex];
                Vector2 curr = points[currIndex];
                Vector2 next = points[nextIndex];

                if (!IsConvex(prev, curr, next))
                {
                    continue;
                }

                bool containsPoint = false;

                for (int j = 0; j < indices.Count; j++)
                {
                    int testIndex = indices[j];

                    if (testIndex == prevIndex ||
                        testIndex == currIndex ||
                        testIndex == nextIndex)
                    {
                        continue;
                    }

                    if (PointInTriangle(points[testIndex], prev, curr, next))
                    {
                        containsPoint = true;
                        break;
                    }
                }

                if (containsPoint)
                {
                    continue;
                }

                triangles.Add(prevIndex);
                triangles.Add(currIndex);
                triangles.Add(nextIndex);

                indices.RemoveAt(i);
                earFound = true;
                break;
            }

            if (!earFound)
            {
                Debug.LogError("Ear clipping に失敗しました");
                return null;
            }
        }

        if (indices.Count == 3)
        {
            triangles.Add(indices[0]);
            triangles.Add(indices[1]);
            triangles.Add(indices[2]);
        }

        return triangles;
    }

    static bool IsConvex(Vector2 a, Vector2 b, Vector2 c)
    {
        Vector2 ab = b - a;
        Vector2 bc = c - b;

        float cross = ab.x * bc.y - ab.y * bc.x;

        return cross > 0f;
    }

    static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float area = TriangleArea(a, b, c);
        float area1 = TriangleArea(p, b, c);
        float area2 = TriangleArea(a, p, c);
        float area3 = TriangleArea(a, b, p);

        return Mathf.Abs(area - (area1 + area2 + area3)) < 0.0001f;
    }

    static float TriangleArea(Vector2 a, Vector2 b, Vector2 c)
    {
        return Mathf.Abs(
            (
                a.x * (b.y - c.y) +
                b.x * (c.y - a.y) +
                c.x * (a.y - b.y)
            ) * 0.5f
        );
    }
}