using System.Collections.Generic;
using UnityEngine;

public static class FurnitureWallResolver
{
    public static void Resolve(
        List<GameObject> furnitureObjects,
        List<GameObject> wallObjects,
        float padding,
        float maxCorrection,
        bool debugLog
    )
    {
        if (furnitureObjects == null || wallObjects == null)
        {
            Debug.LogWarning("FurnitureWallResolver: objects list is null");
            return;
        }

        Physics.SyncTransforms();

        int correctedCount = 0;

        // 1回で別の壁に少し当たる可能性があるので複数回回す
        for (int pass = 0; pass < 5; pass++)
        {
            bool movedAny = false;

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

                    Vector3 direction;
                    float distance;

                    bool overlapped = Physics.ComputePenetration(
                        furnitureCollider,
                        furniture.transform.position,
                        furniture.transform.rotation,
                        wallCollider,
                        wall.transform.position,
                        wall.transform.rotation,
                        out direction,
                        out distance
                    );

                    if (!overlapped) continue;

                    // 大きすぎるめり込みは自動補正しない
                    // 位置やサイズが根本的におかしい可能性があるため
                    if (distance > maxCorrection)
                    {
                        Debug.LogWarning(
                            "めり込みが大きすぎるため自動補正をスキップ: " +
                            furniture.name +
                            " / wall = " + wall.name +
                            " / penetration = " + distance
                        );

                        continue;
                    }

                    Vector3 move = direction * (distance + padding);

                    // 家具を上下には動かさない
                    move.y = 0f;

                    if (move.sqrMagnitude < 0.0000001f)
                    {
                        continue;
                    }

                    furniture.transform.position += move;

                    Physics.SyncTransforms();

                    movedAny = true;
                    correctedCount++;

                    if (debugLog)
                    {
                        Debug.Log(
                            "家具めり込み補正: " +
                            furniture.name +
                            " / wall = " + wall.name +
                            " / penetration = " + distance +
                            " / move = " + move
                        );
                    }
                }
            }

            if (!movedAny) break;
        }

        if (debugLog)
        {
            Debug.Log("家具めり込み補正数: " + correctedCount);
        }
    }
}