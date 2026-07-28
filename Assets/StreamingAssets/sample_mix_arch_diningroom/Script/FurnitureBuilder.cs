using UnityEngine;

public static class FurnitureBuilder
{
    static readonly float ceilingObjectMinZ = 2.0f;
    public static GameObject Create(
        ObjectData obj,
        SceneCoordinate coordinate,
        float furnitureColliderMargin,
        bool debugObjectSize
    )
    {
        if (obj == null)
        {
            Debug.LogWarning("ObjectData が null です");
            return null;
        }

        if (obj.bbox == null)
        {
            Debug.LogWarning("bbox がありません: " + obj.id);
            return null;
        }

        if (obj.bbox.position == null || obj.bbox.position.Length < 3)
        {
            Debug.LogWarning("bbox.position が不正です: " + obj.id);
            return null;
        }

        // ===== 天井オブジェクトは生成しない =====
        if (IsCeilingObject(obj))
        {
            Debug.Log(
                "天井オブジェクトを除外: " +
                obj.class_label +
                " / id = " + obj.id +
                " / z = " + obj.bbox.position[2]
            );

            return null;
        }

        if (obj.bbox.size == null || obj.bbox.size.Length < 3)
        {
            Debug.LogWarning("bbox.size が不正です: " + obj.id);
            return null;
        }

        Vector3 pos = coordinate.ToUnityPosition(
            obj.bbox.position[0],
            obj.bbox.position[1],
            obj.bbox.position[2]
        );
        
        pos.x = -pos.x;

        // いったん元の動作に合わせる
        // bbox.size = [width, height, depth] として扱う
        float width = obj.bbox.size[0];
        float height = obj.bbox.size[1];
        float depth = obj.bbox.size[2];

        if (width <= 0f || height <= 0f || depth <= 0f)
        {
            Debug.LogWarning(
                "bbox.size が不正です: " +
                obj.id +
                " / size = [" + width + ", " + height + ", " + depth + "]"
            );
            return null;
        }

        string label = string.IsNullOrEmpty(obj.class_label)
            ? "Furniture"
            : obj.class_label;

        string id = string.IsNullOrEmpty(obj.id)
            ? "no_id"
            : obj.id;

        GameObject furnitureObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        furnitureObj.name = label + "_" + id;

        // 家具は床面 Y=0 に接地させる
        furnitureObj.transform.position = new Vector3(
            pos.x,
            height / 2f,
            pos.z
        );

        furnitureObj.transform.localScale = new Vector3(
            width,
            height,
            depth
        );

        // 回転はまだ使わない
        furnitureObj.transform.rotation = Quaternion.identity;

        /*BoxCollider collider = furnitureObj.GetComponent<BoxCollider>();

        collider.size = new Vector3(
            1f + (furnitureColliderMargin * 2f / width),
            1f,
            1f + (furnitureColliderMargin * 2f / depth)
        );

        collider.center = Vector3.zero;*/
        BoxCollider collider = furnitureObj.GetComponent<BoxCollider>();

        // ==========================================================
        // 原因調査中は、見た目のCubeとColliderを完全一致させる。
        // CubeのデフォルトColliderは size = (1,1,1), center = (0,0,0)。
        // transform.localScale がそのままColliderにも反映される。
        // ==========================================================
        collider.size = Vector3.one;
        collider.center = Vector3.zero;

        Renderer renderer = furnitureObj.GetComponent<Renderer>();
        renderer.sharedMaterial = CreateFurnitureMaterial(label);

        if (debugObjectSize)
        {
            Debug.Log(
                "Furniture = " + furnitureObj.name +
                " / pos = " + furnitureObj.transform.position +
                " / scale = " + furnitureObj.transform.localScale +
                " / bbox.position = [" +
                obj.bbox.position[0] + ", " +
                obj.bbox.position[1] + ", " +
                obj.bbox.position[2] + "]" +
                " / bbox.size = [" +
                width + ", " +
                height + ", " +
                depth + "]"
            );
        }

        // これがないと CS0161 になる
        return furnitureObj;
    }

    static Material CreateFurnitureMaterial(string label)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material mat = new Material(shader);

        switch (label.ToLower())
        {
            case "chair":
                mat.color = new Color(0.75f, 0.75f, 0.75f, 1f);
                break;

            case "table":
                mat.color = new Color(0.65f, 0.65f, 0.60f, 1f);
                break;

            case "sofa":
                mat.color = new Color(0.55f, 0.60f, 0.70f, 1f);
                break;

            case "bed":
                mat.color = new Color(0.70f, 0.70f, 0.80f, 1f);
                break;

            case "cabinet":
            case "shelf":
                mat.color = new Color(0.55f, 0.50f, 0.45f, 1f);
                break;

            default:
                mat.color = new Color(0.70f, 0.70f, 0.70f, 1f);
                break;
        }

        return mat;
    }

    static bool IsCeilingObject(ObjectData obj)
    {
        if (obj == null) return false;
        if (obj.bbox == null) return false;
        if (obj.bbox.position == null || obj.bbox.position.Length < 3) return false;

        string label = string.IsNullOrEmpty(obj.class_label)
            ? ""
            : obj.class_label.ToLower();

        // ラベルで除外
        if (label == "pendant_lamp") return true;
        if (label == "ceiling_lamp") return true;
        if (label == "chandelier") return true;

        // 高さで除外
        float jsonZ = obj.bbox.position[2];

        if (jsonZ >= ceilingObjectMinZ)
        {
            return true;
        }

        return false;
    }
}