using UnityEngine;

public static class WallBuilder
{
    public static GameObject Create(
        ArchElement wall,
        SceneCoordinate coordinate,
        float defaultWallThickness,
        bool debugObjectSize
    )
    {
        if (wall == null)
        {
            Debug.LogWarning("Wall が null です");
            return null;
        }

        if (wall.points == null || wall.points.Length < 2)
        {
            Debug.LogWarning("Wall points が不足しています: " + wall.id);
            return null;
        }

        Vector3 p1 = coordinate.ToUnityPosition(
            wall.points[0][0],
            wall.points[0][1],
            wall.points[0][2]
        );

        Vector3 p2 = coordinate.ToUnityPosition(
            wall.points[1][0],
            wall.points[1][1],
            wall.points[1][2]
        );

        Vector3 wallVector = p2 - p1;
        wallVector.y = 0f;

        float length = wallVector.magnitude;

        if (length <= 0.0001f)
        {
            Debug.LogWarning("Wall length が短すぎます: " + wall.id);
            return null;
        }

        float height = wall.height > 0f ? wall.height : 3f;
        float thickness = wall.depth > 0f ? wall.depth : defaultWallThickness;

        Vector3 direction = wallVector.normalized;

        Vector3 boundaryCenter = new Vector3(
            (p1.x + p2.x) / 2f,
            height / 2f,
            (p1.z + p2.z) / 2f
        );

        // ==========================================================
        // 壁位置補正
        // JSONのWall.pointsは床の境界線として扱う。
        // そのため、壁の中心を境界線上に置くのではなく、
        // 壁の「内側面」が境界線に一致するように、
        // 壁中心を外側へ thickness / 2 だけ移動する。
        // ==========================================================
        Vector3 outward = CalculateOutwardDirection(direction, boundaryCenter);

        Vector3 wallCenter = boundaryCenter + outward * (thickness / 2f);

        GameObject wallObj = GameObject.CreatePrimitive(PrimitiveType.Cube);

        wallObj.name = string.IsNullOrEmpty(wall.id)
            ? "AutoWall"
            : wall.id + "_Wall";

        wallObj.transform.position = wallCenter;

        // Cubeのlocal X方向を壁の長さ方向に合わせる
        wallObj.transform.rotation = Quaternion.FromToRotation(
            Vector3.right,
            direction
        );

        // localScale:
        // X = 壁の長さ
        // Y = 壁の高さ
        // Z = 壁の厚み
        wallObj.transform.localScale = new Vector3(
            length,
            height,
            thickness
        );

        wallObj.GetComponent<Renderer>().sharedMaterial = CreateWallMaterial();

        if (debugObjectSize)
        {
            Debug.Log(
                "Wall = " + wallObj.name +
                " / p1 = " + p1 +
                " / p2 = " + p2 +
                " / center = " + wallObj.transform.position +
                " / length = " + length +
                " / height = " + height +
                " / thickness = " + thickness +
                " / outward = " + outward +
                " / scale = " + wallObj.transform.localScale
            );
        }

        return wallObj;
    }

    static Vector3 CalculateOutwardDirection(
        Vector3 wallDirection,
        Vector3 boundaryCenter
    )
    {
        // 壁方向に対する左右の法線
        Vector3 normalA = new Vector3(
            -wallDirection.z,
            0f,
            wallDirection.x
        ).normalized;

        Vector3 normalB = -normalA;

        // SceneCoordinateで部屋中心を原点付近に移動しているため、
        // 原点から遠ざかる方向を外側とみなす。
        float scoreA = Vector3.Dot(normalA, boundaryCenter);
        float scoreB = Vector3.Dot(normalB, boundaryCenter);

        return scoreA > scoreB ? normalA : normalB;
    }

    static Material CreateWallMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material mat = new Material(shader);
        mat.color = new Color(0.85f, 0.85f, 0.85f, 1f);

        return mat;
    }
}