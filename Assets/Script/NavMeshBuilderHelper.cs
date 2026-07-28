using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public static class NavMeshBuilderHelper
{
    public static GameObject Build(
        List<GameObject> floorObjects,
        List<GameObject> wallObjects,
        List<GameObject> furnitureObjects,
        bool debugLog
    )
    {
        if (floorObjects == null || floorObjects.Count == 0)
        {
            Debug.LogWarning("NavMesh生成失敗: floorObjects が空です");
            return null;
        }

        // 既存のNavMeshSurfaceが残っていると二重生成になるため削除
        RemoveOldNavMeshObjects();

        // 壁・家具を障害物化
        AddObstacles(wallObjects, "Wall", debugLog);
        AddObstacles(furnitureObjects, "Furniture", debugLog);

        // 床だけをNavMeshSurfaceの子にする
        GameObject navRoot = new GameObject("AutoNavMeshRoot");

        foreach (GameObject floor in floorObjects)
        {
            if (floor == null) continue;

            // worldPositionStays = true なので見た目位置は変わらない
            floor.transform.SetParent(navRoot.transform, true);
        }

        NavMeshSurface surface = navRoot.AddComponent<NavMeshSurface>();

        // ==========================================================
        // 重要:
        // CollectObjects.Children にすることで、
        // navRoot配下の床だけをNavMesh生成対象にする。
        // 壁・家具は子にしないので、壁上・家具上にはNavMeshが出にくい。
        // ==========================================================
        surface.collectObjects = CollectObjects.Children;

        // 床MeshColliderを使ってNavMeshを作る
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

        // Agent設定
        // 必要に応じて後で調整
        surface.defaultArea = NavMesh.GetAreaFromName("Walkable");

        // 細かい床形状に対応しやすくする
        surface.overrideVoxelSize = true;
        surface.voxelSize = 0.03f;

        surface.overrideTileSize = true;
        surface.tileSize = 64;

        surface.BuildNavMesh();

        if (debugLog)
        {
            Debug.Log("NavMesh生成完了: 床数 = " + floorObjects.Count);
        }

        return navRoot;
    }

    static void AddObstacles(
        List<GameObject> objects,
        string objectType,
        bool debugLog
    )
    {
        if (objects == null) return;

        foreach (GameObject obj in objects)
        {
            if (obj == null) continue;

            NavMeshObstacle obstacle = obj.GetComponent<NavMeshObstacle>();

            if (obstacle == null)
            {
                obstacle = obj.AddComponent<NavMeshObstacle>();
            }

            obstacle.shape = NavMeshObstacleShape.Box;

            // Cubeの見た目・Colliderと同じ範囲をObstacleにする
            obstacle.center = Vector3.zero;
            obstacle.size = Vector3.one;

            // NavMeshをくり抜く
            obstacle.carving = true;

            // 静的な家具・壁なので即時反映寄りにする
            obstacle.carveOnlyStationary = false;
            obstacle.carvingMoveThreshold = 0.01f;
            obstacle.carvingTimeToStationary = 0.1f;

            if (debugLog)
            {
                Debug.Log(
                    "NavMeshObstacle追加: " +
                    objectType +
                    " / " +
                    obj.name +
                    " / pos = " +
                    obj.transform.position +
                    " / scale = " +
                    obj.transform.localScale
                );
            }
        }
    }

    static void RemoveOldNavMeshObjects()
    {
        GameObject oldRoot = GameObject.Find("AutoNavMeshRoot");

        if (oldRoot != null)
        {
            Object.Destroy(oldRoot);
        }

        GameObject oldSurface = GameObject.Find("AutoNavMeshSurface");

        if (oldSurface != null)
        {
            Object.Destroy(oldSurface);
        }
    }
}