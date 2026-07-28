using UnityEngine;

public class SceneCoordinate
{
    public Vector3 SceneOffset { get; private set; }

    public SceneCoordinate(SceneStateRoot root)
    {
        SceneOffset = CalculateSceneOffset(root);

        Debug.Log("SceneOffset = " + SceneOffset);
    }

    // JSON座標をUnity座標へ変換する
    // JSON:  x, y, z
    // Unity: x, z, y
    public Vector3 ToUnityPosition(float x, float y, float z)
    {
        Vector3 unityPosition = new Vector3(
            x,
            z,
            y
        );

        return unityPosition - SceneOffset;
    }

    // float[] 形式の座標用
    public Vector3 ToUnityPosition(float[] jsonPosition)
    {
        if (jsonPosition == null || jsonPosition.Length < 3)
        {
            Debug.LogWarning("jsonPosition が不正です");
            return Vector3.zero;
        }

        return ToUnityPosition(
            jsonPosition[0],
            jsonPosition[1],
            jsonPosition[2]
        );
    }

    // sceneOffsetを引かない、生のUnity座標変換
    // オフセット計算やデバッグで使う
    public Vector3 ToUnityPositionRaw(float x, float y, float z)
    {
        return new Vector3(
            x,
            z,
            y
        );
    }

    public Vector3 ToUnityPositionRaw(float[] jsonPosition)
    {
        if (jsonPosition == null || jsonPosition.Length < 3)
        {
            Debug.LogWarning("jsonPosition が不正です");
            return Vector3.zero;
        }

        return ToUnityPositionRaw(
            jsonPosition[0],
            jsonPosition[1],
            jsonPosition[2]
        );
    }

    Vector3 CalculateSceneOffset(SceneStateRoot root)
    {
        if (root == null ||
            root.scene == null ||
            root.scene.arch == null ||
            root.scene.arch.elements == null)
        {
            Debug.LogWarning("arch.elements が存在しないため SceneOffset は zero");
            return Vector3.zero;
        }

        bool foundPoint = false;

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minZ = float.MaxValue;
        float maxZ = float.MinValue;

        // まずFloorのpointsを優先して部屋中心を計算する
        foreach (var element in root.scene.arch.elements)
        {
            if (element == null) continue;
            if (element.type != "Floor") continue;
            if (element.points == null) continue;

            foreach (var p in element.points)
            {
                if (p == null || p.Length < 3) continue;

                Vector3 u = ToUnityPositionRaw(
                    p[0],
                    p[1],
                    p[2]
                );

                minX = Mathf.Min(minX, u.x);
                maxX = Mathf.Max(maxX, u.x);
                minZ = Mathf.Min(minZ, u.z);
                maxZ = Mathf.Max(maxZ, u.z);

                foundPoint = true;
            }
        }

        // FloorがないJSONの場合は、Wallなど全arch要素から中心を計算する
        if (!foundPoint)
        {
            foreach (var element in root.scene.arch.elements)
            {
                if (element == null) continue;
                if (element.points == null) continue;

                foreach (var p in element.points)
                {
                    if (p == null || p.Length < 3) continue;

                    Vector3 u = ToUnityPositionRaw(
                        p[0],
                        p[1],
                        p[2]
                    );

                    minX = Mathf.Min(minX, u.x);
                    maxX = Mathf.Max(maxX, u.x);
                    minZ = Mathf.Min(minZ, u.z);
                    maxZ = Mathf.Max(maxZ, u.z);

                    foundPoint = true;
                }
            }
        }

        if (!foundPoint)
        {
            Debug.LogWarning("SceneOffset計算に使えるpointsがありません");
            return Vector3.zero;
        }

        // Y方向はずらさない
        // 床上面Y=0、壁底面Y=0、家具底面Y=0を保つため
        return new Vector3(
            (minX + maxX) / 2f,
            0f,
            (minZ + maxZ) / 2f
        );
    }
}