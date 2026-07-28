using UnityEngine;
using UnityEngine.AI;

public static class NavMeshPathLineVisualizer
{
    public static void DrawPath(
        Vector3 start,
        Vector3 goal,
        bool showStartGoalMarkers
    )
    {
        ClearOldPath();

        if (showStartGoalMarkers)
        {
            CreateMarker(start, "Start_Point", Color.green, 0.08f);
            CreateMarker(goal, "Goal_Point", Color.blue, 0.08f);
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
        float size
    )
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = name;

        marker.transform.position = position + Vector3.up * 0.04f;
        marker.transform.localScale = new Vector3(size, size, size);

        Collider collider = marker.GetComponent<Collider>();
        if (collider != null)
        {
            Object.Destroy(collider);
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

    static void ClearOldPath()
    {
        GameObject oldLine = GameObject.Find("Agent_Path_Line");
        if (oldLine != null)
        {
            Object.Destroy(oldLine);
        }

        GameObject oldStart = GameObject.Find("Start_Point");
        if (oldStart != null)
        {
            Object.Destroy(oldStart);
        }

        GameObject oldGoal = GameObject.Find("Goal_Point");
        if (oldGoal != null)
        {
            Object.Destroy(oldGoal);
        }
    }
}