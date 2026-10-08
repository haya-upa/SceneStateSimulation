using UnityEngine;
using UnityEngine.AI;

public static class NavMeshPathLineVisualizer
{
    public static void DrawPath(
        Vector3 start,
        Vector3 goal,
        bool showStartGoalMarkers,
        Transform parent = null
    )
    {
        ClearOldPath(parent);

        if (showStartGoalMarkers)
        {
            CreateMarker(start, "Start_Point", Color.green, 0.08f, parent);
            CreateMarker(goal, "Goal_Point", Color.blue, 0.08f, parent);
        }

        NavMeshPath path = new NavMeshPath();

        bool success = NavMesh.CalculatePath(
            start,
            goal,
            NavMesh.AllAreas,
            path
        );

        if (!success ||
            path.corners == null ||
            path.corners.Length < 2)
        {
            Debug.LogWarning(
                "NavMesh経路を計算できません。start = " +
                start +
                " / goal = " +
                goal
            );

            return;
        }

        GameObject lineObj = new GameObject("Agent_Path_Line");
        
        if (parent != null)
        {
            lineObj.transform.SetParent(
                parent,
                true
            );
        }

        LineRenderer line = lineObj.AddComponent<LineRenderer>();

        line.positionCount = path.corners.Length;
        line.widthMultiplier = 0.06f;

        line.useWorldSpace = true;

        line.material = CreateLineMaterial();
        line.startColor = Color.yellow;
        line.endColor = Color.yellow;

        for (int i = 0; i < path.corners.Length; i++)
        {
            line.SetPosition(
                i,
                path.corners[i] + Vector3.up * 0.08f
            );
        }

        Debug.Log(
            "NavMesh経路を表示しました" +
            " / start = " + start +
            " / goal = " + goal +
            " / corner count = " + path.corners.Length
        );
    }

    static void CreateMarker(
        Vector3 position,
        string name,
        Color color,
        float size,
        Transform parent
    )
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = name;

        if (parent != null)
        {
            marker.transform.SetParent(
                parent,
                true
            );
        }

        marker.transform.position = position + Vector3.up * 0.04f;
        marker.transform.localScale = new Vector3(size, size, size);

        Collider collider = marker.GetComponent<Collider>();
        if (collider != null)
        {
            SafeDestroy(collider);
        }

        Renderer renderer = marker.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material.color = color;
        }
    }

    static Material CreateLineMaterial()
    {
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.color = Color.yellow;

        return material;
    }

    static void ClearOldPath(Transform parent)
    {
        if (parent == null)                      // 親がなければ
        {
            return;                              // 何もしない
        }

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);              // 子を取得
            if (
                child.name != "Agent_Path_Line" &&
                child.name != "Start_Point" &&
                child.name != "Goal_Point"
            )continue;                        // 関係ない子は無視

            SafeDestroy(
                child.gameObject
            );                                   // 古い表示を削除
        }
    }

    static void SafeDestroy(Object obj)// 削除対象
    {
    if (obj == null) return;           // null確認 nullなら終了

        if (Application.isPlaying)               // Play Modeなら
        {
            Object.Destroy(
                obj
            );                                   // 遅延削除
        }
        else                                     // Edit Modeなら
        {
            Object.DestroyImmediate(
                obj
            );                                   // 即時削除
        }
    }
}