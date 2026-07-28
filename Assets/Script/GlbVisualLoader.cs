using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using GLTFast;

public static class GlbVisualLoader
{
    // この高さ以上にあるGLBメッシュを「天井側の物体」として非表示にする
    // 2.0で残る場合は 1.8 に下げる
    static readonly float ceilingLightMinY = 2.0f;

    public static async Task<GameObject> LoadAndFitToJsonScene(
        string glbFileName,
        List<GameObject> floorObjects,
        List<GameObject> wallObjects,
        List<GameObject> furnitureObjects,
        Vector3 glbRotationEuler,
        bool fitToJsonFloor,
        bool hideJsonRenderers,
        bool showFurnitureOnly,
        bool flipGlbX,
        bool flipGlbZ,
        bool debugLog
    )
    {
        string path = Path.Combine(
            Application.streamingAssetsPath,
            glbFileName
        );

        if (!File.Exists(path))
        {
            Debug.LogError("GLBファイルが見つかりません: " + path);
            return null;
        }

        GameObject old = GameObject.Find("GLB_Visual");
        if (old != null)
        {
            Object.Destroy(old);
        }

        GameObject visualRoot = new GameObject("GLB_Visual");

        GltfImport gltf = new GltfImport();

        bool loaded = await gltf.Load(path);
        if (!loaded)
        {
            Debug.LogError("GLB読み込み失敗: " + path);
            Object.Destroy(visualRoot);
            return null;
        }

        bool instantiated = await gltf.InstantiateMainSceneAsync(
            visualRoot.transform
        );

        if (!instantiated)
        {
            Debug.LogError("GLBインスタンス化失敗: " + path);
            Object.Destroy(visualRoot);
            return null;
        }

        // GLBは見た目専用。ColliderやRigidbodyは使わない。
        RemovePhysicsComponents(visualRoot);

        // GLBの向き補正
        visualRoot.transform.rotation = Quaternion.Euler(glbRotationEuler);
        visualRoot.transform.localScale = Vector3.one;

        await Task.Yield();

        if (fitToJsonFloor)
        {
            FitGlbToJsonFloor(
                visualRoot,
                floorObjects,
                flipGlbX,
                flipGlbZ,
                debugLog
            );
        }

        // GLB側の床・壁を消して、家具だけ表示
        if (showFurnitureOnly)
        {
            HideGlbArchitectureRenderers(
                visualRoot,
                debugLog
            );
        }

        // GLB側の天井照明・高い位置の邪魔な物体を非表示
        HideGlbCeilingLightRenderers(
            visualRoot,
            debugLog
        );

        // JSON側の床・壁・家具Rendererをまとめて消す場合
        // Collider / NavMeshObstacle は残る
        if (hideJsonRenderers)
        {
            SetRenderersVisible(floorObjects, false);
            SetRenderersVisible(wallObjects, false);
            SetRenderersVisible(furnitureObjects, false);
        }

        if (debugLog)
        {
            Bounds glbBounds = CalculateRendererBounds(visualRoot);

            Debug.Log(
                "GLB Visual Loaded" +
                " / file = " + glbFileName +
                " / pos = " + visualRoot.transform.position +
                " / rot = " + visualRoot.transform.rotation.eulerAngles +
                " / scale = " + visualRoot.transform.localScale +
                " / bounds = " + glbBounds.size
            );
        }

        return visualRoot;
    }

    static void FitGlbToJsonFloor(
        GameObject visualRoot,
        List<GameObject> floorObjects,
        bool flipGlbX,
        bool flipGlbZ,
        bool debugLog
    )
    {
        Bounds floorBounds = CalculateBoundsFromObjects(floorObjects);
        Bounds glbBounds = CalculateRendererBounds(visualRoot);

        if (floorBounds.size.x <= 0f ||
            floorBounds.size.z <= 0f ||
            glbBounds.size.x <= 0f ||
            glbBounds.size.z <= 0f)
        {
            Debug.LogWarning("GLB/Floor bounds が不正なためfitをスキップ");
            return;
        }

        float scaleX = floorBounds.size.x / glbBounds.size.x;
        float scaleZ = floorBounds.size.z / glbBounds.size.z;

        // GLBはZ-up想定。
        // -90度回転後、GLB local Z がUnityの高さ方向になる。
        // そのため local Z は1のままにして、高さを拡大しない。
        float finalScaleX = flipGlbX ? -scaleX : scaleX;
        float finalScaleZ = flipGlbZ ? -scaleZ : scaleZ;

        visualRoot.transform.localScale = new Vector3(
            finalScaleX,
            finalScaleZ,
            1f
        );

        Physics.SyncTransforms();

        glbBounds = CalculateRendererBounds(visualRoot);

        Vector3 move = new Vector3(
            floorBounds.center.x - glbBounds.center.x,
            0f - glbBounds.min.y,
            floorBounds.center.z - glbBounds.center.z
        );

        visualRoot.transform.position += move;

        if (debugLog)
        {
            Debug.Log(
                "GLB Fit Preserve Height" +
                " / floorBounds = " + floorBounds +
                " / glbBounds = " + glbBounds +
                " / scaleX = " + scaleX +
                " / scaleZ = " + scaleZ +
                " / localScale = " + visualRoot.transform.localScale +
                " / move = " + move
            );
        }
    }

    static Bounds CalculateBoundsFromObjects(
        List<GameObject> objects
    )
    {
        bool hasBounds = false;
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);

        if (objects == null)
        {
            return bounds;
        }

        foreach (GameObject obj in objects)
        {
            if (obj == null) continue;

            Collider col = obj.GetComponent<Collider>();

            if (col == null) continue;

            if (!hasBounds)
            {
                bounds = col.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(col.bounds);
            }
        }

        return bounds;
    }

    static Bounds CalculateRendererBounds(
        GameObject root
    )
    {
        Renderer[] renderers =
            root.GetComponentsInChildren<Renderer>(true);

        bool hasBounds = false;
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return bounds;
    }

    static void RemovePhysicsComponents(GameObject root)
    {
        Collider[] colliders =
            root.GetComponentsInChildren<Collider>(true);

        foreach (Collider col in colliders)
        {
            Object.Destroy(col);
        }

        Rigidbody[] rigidbodies =
            root.GetComponentsInChildren<Rigidbody>(true);

        foreach (Rigidbody rb in rigidbodies)
        {
            Object.Destroy(rb);
        }
    }

    static void SetRenderersVisible(
        List<GameObject> objects,
        bool visible
    )
    {
        if (objects == null) return;

        foreach (GameObject obj in objects)
        {
            if (obj == null) continue;

            Renderer[] renderers =
                obj.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer renderer in renderers)
            {
                renderer.enabled = visible;
            }
        }
    }

    static void HideGlbArchitectureRenderers(
        GameObject visualRoot,
        bool debugLog
    )
    {
        Renderer[] renderers =
            visualRoot.GetComponentsInChildren<Renderer>(true);

        int hiddenCount = 0;
        int visibleCount = 0;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;

            string path = GetHierarchyPath(renderer.transform);

            bool isArchitecture = IsArchitecturePath(path);

            if (isArchitecture)
            {
                renderer.enabled = false;
                hiddenCount++;

                if (debugLog)
                {
                    Debug.Log(
                        "GLB建築メッシュ非表示: " +
                        path +
                        " / bounds = " +
                        renderer.bounds.size
                    );
                }
            }
            else
            {
                renderer.enabled = true;
                visibleCount++;

                if (debugLog)
                {
                    Debug.Log(
                        "GLB家具メッシュ表示: " +
                        path +
                        " / bounds = " +
                        renderer.bounds.size
                    );
                }
            }
        }

        if (debugLog)
        {
            Debug.Log(
                "GLB Furniture Only Result: visible = " +
                visibleCount +
                " / hidden = " +
                hiddenCount
            );
        }
    }

    static void HideGlbCeilingLightRenderers(
        GameObject visualRoot,
        bool debugLog
    )
    {
        if (visualRoot == null) return;

        Renderer[] renderers =
            visualRoot.GetComponentsInChildren<Renderer>(true);

        int hiddenCount = 0;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;

            string path = GetHierarchyPath(renderer.transform);
            string lower = path.ToLower();

            bool nameMatch =
                lower.Contains("pendant_lamp") ||
                lower.Contains("ceiling_lamp") ||
                lower.Contains("chandelier") ||
                lower.Contains("lamp") ||
                lower.Contains("light");

            bool highObject =
                renderer.bounds.min.y >= ceilingLightMinY;

            if (nameMatch || highObject)
            {
                renderer.enabled = false;
                hiddenCount++;

                if (debugLog)
                {
                    Debug.Log(
                        "GLB天井照明/高所物体を非表示: " +
                        path +
                        " / minY = " + renderer.bounds.min.y +
                        " / centerY = " + renderer.bounds.center.y +
                        " / size = " + renderer.bounds.size +
                        " / nameMatch = " + nameMatch +
                        " / highObject = " + highObject
                    );
                }
            }
        }

        if (debugLog)
        {
            Debug.Log("GLB天井照明 非表示数 = " + hiddenCount);
        }
    }

    static string GetHierarchyPath(Transform t)
    {
        string path = t.name;

        Transform current = t.parent;

        while (current != null)
        {
            path = current.name + "/" + path;
            current = current.parent;
        }

        return path;
    }

    static bool IsArchitecturePath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        string lower = path.ToLower();

        // SSTK / sceneState GLB系の建築ノード
        if (lower.Contains("/floor#")) return true;
        if (lower.Contains("/wall#")) return true;
        if (lower.Contains("/wallinside#")) return true;
        if (lower.Contains("/ceiling#")) return true;

        if (lower.StartsWith("floor#")) return true;
        if (lower.StartsWith("wall#")) return true;
        if (lower.StartsWith("wallinside#")) return true;
        if (lower.StartsWith("ceiling#")) return true;

        return false;
    }
}