using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;

public class SceneStateBuilder : MonoBehaviour
{
    [Header("Input")]
    public string jsonFileName = "offi_repaint/sample_unified-1_scenestate.json";

    [Header("Debug")]
    public bool debugObjectSize = true;

    // ===== 原因調査用 =====
    // true にすると、家具がどの壁にどの程度めり込んでいるかをConsoleに出す
    public bool debugFurnitureWallOverlap = true;

    [Header("Furniture")]
    public float furnitureColliderMargin = 0f;

    [Header("Wall")]
    public float defaultWallThickness = 0.1f;

    [Header("GLB Visual")]
    public bool loadGlbVisual = false;
    public string glbFileName = "sample_unified-1_scenestate.glb";

    // SSTK/sceneState由来GLBはZ-upの可能性が高いので、まずこれで確認
    public Vector3 glbRotationEuler = new Vector3(-90f, 0f, 0f);

    // 作り直したGLBがJSONと同じスケールなら、まずfalseで確認
    public bool fitGlbToJsonFloor = false;

    // 最初はJSONメッシュも見えるようにする
    public bool hideJsonRenderersAfterGlbLoad = false;

    // GLB側は家具だけ表示
    public bool showGlbFurnitureOnly = true;

    [Header("GLB Axis Flip")]
    public bool flipGlbX = false;
    public bool flipGlbZ = false;

    [Header("Display")]
    public bool hideJsonFurnitureRenderersAfterGlbLoad = true;

    [Header("Furniture Nav Points")]
    public bool createFurnitureNavigationPoints = true;
    public float navPointOffsetFromFurniture = 0.5f;
    public float navMeshSampleRadius = 1.0f;
    public bool showFurnitureNavPointMarkers = true;

    [Header("Path Preview")]
    public bool drawAgentPathPreview = true;
    public int startPointIndex = 8;
    public int goalPointIndex = 30;
    public bool showStartGoalMarkers = true;

    [Header("Manual Bake")]
    public bool buildOnPlay = false;

    private SceneCoordinate coordinate;

    private const string GeneratedSceneRootName =
        "GeneratedSceneRoot";                         // 生成環境の親名

    private GameObject generatedSceneRoot;            // 現在の生成環境
    private Transform navigationDebugRoot;       // Nav表示用の親
    private readonly List<GameObject> floorObjects = new List<GameObject>();
    private readonly List<GameObject> wallObjects = new List<GameObject>();
    private readonly List<GameObject> furnitureObjects = new List<GameObject>();
    async void Start()
    {
        if (!buildOnPlay)
        {
            Debug.Log("buildOnPlay = false のため、自動生成をスキップ");
            return;
        }

        await BuildScene();
    }

     [ContextMenu("Build Scene In Editor")]
    public async void BuildSceneInEditor()
    {
        await BuildScene();
    }

    public async void BuildSceneFromFile(
        string absoluteJsonPath
    )
    {
        if (
            string.IsNullOrWhiteSpace(
                absoluteJsonPath
            )
        )
        {
            Debug.LogError(
                "JSONパスが空です。"
            );

            return;
        }

        await BuildScene(
            absoluteJsonPath
        );
    }

   async System.Threading.Tasks.Task BuildScene(
        string absoluteJsonPath = null
    )
    {
        SceneStateRoot root;

        if (
            string.IsNullOrWhiteSpace(
                absoluteJsonPath
            )
        )
        {
            root =
                LoadSceneStateJson();
        }
        else
        {
            root = LoadSceneStateJsonFromPath(
                    absoluteJsonPath
                );
    
        }
        if (root == null)
        {
            Debug.LogError("SceneState JSON の読み込みに失敗しました");
            return;
        }
        PrepareGeneratedSceneRoot();    //前回環境を初期化

        coordinate = new SceneCoordinate(root);

        BuildFloors(root);
        BuildWalls(root);
        BuildFurniture(root);

       // ===== NavMesh生成 =====
       GameObject navMeshRoot =
            NavMeshBuilderHelper.Build(
                floorObjects,                   // 床一覧
                wallObjects,                    // 壁一覧
                furnitureObjects,               // 家具一覧
                true                            // ログ表示
            );                                  // NavMesh生成

        if (navMeshRoot != null)                // 生成結果を確認
        {
            navMeshRoot.transform.SetParent(
                generatedSceneRoot.transform,
                true
            );                                  // 生成Rootの子にする
        }

        // ===== スタート・ゴール候補点を作成して可視化 =====
        List<Vector3> furnitureNavPoints = null;

        if (createFurnitureNavigationPoints)
        {
            furnitureNavPoints =
                FurnitureNavigationPointBuilder.CreateNavigationPoints(
                    furnitureObjects,
                    navPointOffsetFromFurniture,
                    navMeshSampleRadius,
                    showFurnitureNavPointMarkers,
                    navigationDebugRoot     // Nav表示の親
                );

            Debug.Log(
                "スタート・ゴール候補点数 = " +
                furnitureNavPoints.Count
            );
        }

        // ===== Agent経路を線で可視化 =====
        if (drawAgentPathPreview &&
            furnitureNavPoints != null &&
            furnitureNavPoints.Count >= 2)
        {
            startPointIndex = Mathf.Clamp(
                startPointIndex,
                0,
                furnitureNavPoints.Count - 1
            );

            goalPointIndex = Mathf.Clamp(
                goalPointIndex,
                0,
                furnitureNavPoints.Count - 1
            );

            if (startPointIndex == goalPointIndex)
            {
                goalPointIndex = Mathf.Clamp(
                    startPointIndex + 1,
                    0,
                    furnitureNavPoints.Count - 1
                );
            }

            Vector3 start = furnitureNavPoints[startPointIndex];
            Vector3 goal = furnitureNavPoints[goalPointIndex];

            NavMeshPathLineVisualizer.DrawPath(
                start,
                goal,
                showStartGoalMarkers,
                navigationDebugRoot     // Nav表示の親
            );
        }

       // ===== GLB見た目読み込み =====
       if (loadGlbVisual && Application.isPlaying)
        {
            await GlbVisualLoader.LoadAndFitToJsonScene(
                glbFileName,
                floorObjects,
                wallObjects,
                furnitureObjects,
                glbRotationEuler,
                fitGlbToJsonFloor,
                hideJsonRenderersAfterGlbLoad,
                showGlbFurnitureOnly,
                flipGlbX,
                flipGlbZ,
                true
            );
        }
        else if (loadGlbVisual && !Application.isPlaying)
        {
            Debug.LogWarning(
                "Edit ModeではGLB読込をスキップします。GLBは手動でSceneに配置してください。"
            );
        }

        // ===== JSON家具Cubeだけ非表示 =====
        // 床・壁は表示したまま。
        // 家具のCollider/NavMeshObstacleは残す。
        if (hideJsonFurnitureRenderersAfterGlbLoad)
        {
            SetObjectRenderersVisible(furnitureObjects, false);
        }

        if (debugFurnitureWallOverlap)
        {
           SceneDebugReporter.ReportSceneGeometryProblems(
                furnitureObjects,
                wallObjects,
                floorObjects
            );
        }
    }

    void PrepareGeneratedSceneRoot()                  // 新環境の準備
    {
        DeleteOldGeneratedSceneRoot();                // 前回環境を削除

        floorObjects.Clear();                         // 床一覧を初期化
        wallObjects.Clear();                          // 壁一覧を初期化
        furnitureObjects.Clear();                     // 家具一覧を初期化

        generatedSceneRoot =
            new GameObject(
                GeneratedSceneRootName
            );                                        // 新しい親を作成

        GameObject navigationRoot =
            new GameObject(
                "NavigationDebug"
            );                                        // Nav表示の親を作る

        navigationRoot.transform.SetParent(
            generatedSceneRoot.transform,
            false
        );                                          // 生成環境の子にする

        navigationDebugRoot = navigationRoot.transform;                // Transformを保持    

        Debug.Log("新しい生成環境を作成: " + GeneratedSceneRootName);          // 作成をログ表示
    }

    void DeleteOldGeneratedSceneRoot()                // 前回環境を削除
    {
        GameObject[] sceneObjects =
            UnityEngine.Object
            .FindObjectsByType<GameObject>(
                FindObjectsInactive.Include,          // 非表示も検索
                FindObjectsSortMode.None              // 並べ替えなし
            );                                        // 全GameObject取得

        foreach (GameObject sceneObject in sceneObjects)                     // 1個ずつ確認
        {
            if (sceneObject == null) continue;                             // nullなら無視

            if (sceneObject.name != GeneratedSceneRootName) continue;                             // 他の物は削除しない

            Unity.AI.Navigation.NavMeshSurface[]
                surfaces = sceneObject.GetComponentsInChildren<Unity.AI.Navigation.NavMeshSurface>(true);                                    // NavMesh取得
            
            foreach (Unity.AI.Navigation.NavMeshSurface surface in surfaces)
            {
                if (surface == null) continue;                         // nullなら無視
                surface.RemoveData();                 // NavMesh登録解除
            }

            sceneObject.SetActive(false);             // 即座に無効化
            if (Application.isPlaying)                // Play Modeか判定
            {
                UnityEngine.Object.Destroy(
                    sceneObject
                );                                    // Play時の削除
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(
                    sceneObject
                );                                    // Editor時の削除
            }
        }
        generatedSceneRoot = null;                    // 古い参照を破棄
        navigationDebugRoot = null;                  // Nav親の参照も解除
    }

    SceneStateRoot LoadSceneStateJson()
    {
        string path = Path.Combine(
            Application.streamingAssetsPath,
            jsonFileName
        );

        if (!File.Exists(path))
        {
            Debug.LogError("JSONファイルが見つかりません: " + path);
            return null;
        }

        string json = File.ReadAllText(path);

        SceneStateRoot root =
            JsonConvert.DeserializeObject<SceneStateRoot>(json);

        return root;
    }

    SceneStateRoot LoadSceneStateJsonFromPath(
        string path
    )
    {
        if (
            string.IsNullOrWhiteSpace(
                path
            )
        )
        {
            Debug.LogError(
                "JSONファイルパスが空です。"
            );

            return null;
        }

        if (!File.Exists(path))
        {
            Debug.LogError(
                "JSONファイルが見つかりません: " +
                path
            );

            return null;
        }

        try
        {
            string json =
                File.ReadAllText(
                    path
                );

            SceneStateRoot root =
                JsonConvert
                .DeserializeObject<
                    SceneStateRoot
                >(
                    json
                );

            Debug.Log(
                "SceneState JSON読込: " +
                path
            );

            return root;
        }
        catch (
            System.Exception ex
        )
        {
            Debug.LogError(
                "SceneState JSON読込失敗\n" +
                path +
                "\n" +
                ex
            );

            return null;
        }
    }

    void BuildFloors(SceneStateRoot root)
    {
        if (root.scene == null || root.scene.arch == null || root.scene.arch.elements == null)
        {
            Debug.LogError("arch.elements が存在しません");
            return;
        }

        foreach (var element in root.scene.arch.elements)
        {
            if (element == null) continue;
            if (element.type != "Floor") continue;

            GameObject floor = FloorBuilder.Create(
                element,
                coordinate,
                debugObjectSize
            );

            if (floor != null)
            {
                floor.transform.SetParent(generatedSceneRoot.transform, true);     //親要素を設定
                floorObjects.Add(floor);
            }
        }

        Debug.Log("生成した床数: " + floorObjects.Count);
    }

    void BuildWalls(SceneStateRoot root)
    {
        if (root.scene == null ||
            root.scene.arch == null ||
            root.scene.arch.elements == null)
        {
            Debug.LogError("arch.elements が存在しません");
            return;
        }

        foreach (var element in root.scene.arch.elements)
        {
            if (element == null) continue;
            if (element.type != "Wall") continue;

            GameObject wall = WallBuilder.Create(
                element,
                coordinate,
                defaultWallThickness,
                debugObjectSize
            );

            if (wall != null)
            {
                wall.transform.SetParent(generatedSceneRoot.transform, true);     //親要素を設定
                wallObjects.Add(wall);
            }
        }

        Debug.Log("生成した壁数: " + wallObjects.Count);
    }

    void BuildFurniture(SceneStateRoot root)
    {
        if (root.scene == null ||
            root.scene.@object == null)
        {
            Debug.LogWarning("scene.object が存在しません");
            return;
        }

        foreach (var obj in root.scene.@object)
        {
            if (obj == null) continue;

            GameObject furniture = FurnitureBuilder.Create(
                obj,
                coordinate,
                furnitureColliderMargin,
                debugObjectSize
            );

            if (furniture != null)
            {
                furniture.transform.SetParent(generatedSceneRoot.transform, true);     //親要素を設定
                furnitureObjects.Add(furniture);
            }
        }

        Debug.Log("生成した家具数: " + furnitureObjects.Count);
        
        
    }
    void SetObjectRenderersVisible(
        List<GameObject> objects,
        bool visible
    )
    {
        if (objects == null) return;

        foreach (GameObject obj in objects)
        {
            if (obj == null) continue;

            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer renderer in renderers)
            {
                    renderer.enabled = visible;
            }
        }
    }

    [ContextMenu("Check JSON To Unity Scale")]
    public void CheckJsonToUnityScale()
    {
        // JSONを読み込む
        SceneStateRoot root = LoadSceneStateJson();

        if (root == null)
        {
            Debug.LogError("SceneState JSON の読み込みに失敗しました");
            return;
        }

        // JSON → Unity座標変換器を作る
        SceneCoordinate checkCoordinate = new SceneCoordinate(root);

        // =====================================================
        // JSON上の同じ床辺の2点をここに入力する
        // =====================================================

        Vector3 jsonPointA = new Vector3(
            -58.5f,
            -56.9f,
            0.0f
        );

        Vector3 jsonPointB = new Vector3(
            -50.3f,
            -56.9f,
            0.0f
        );

        // JSON上での2点間距離
        float jsonDistance = Vector3.Distance(
            jsonPointA,
            jsonPointB
        );

        // JSON座標をUnity座標へ変換
        Vector3 unityPointA = checkCoordinate.ToUnityPosition(
            jsonPointA.x,
            jsonPointA.y,
            jsonPointA.z
        );

        Vector3 unityPointB = checkCoordinate.ToUnityPosition(
            jsonPointB.x,
            jsonPointB.y,
            jsonPointB.z
        );

        // Unity上での2点間距離
        float unityDistance = Vector3.Distance(
            unityPointA,
            unityPointB
        );

        // JSON値に対してUnity上で何倍になっているか
        float scaleRatio = unityDistance / jsonDistance;

        Debug.Log(
            "=== JSON → Unity Scale Check ===\n" +
            "JSON Point A = " + jsonPointA + "\n" +
            "JSON Point B = " + jsonPointB + "\n" +
            "JSON距離 = " + jsonDistance.ToString("F4") + "\n" +
            "Unity Point A = " + unityPointA + "\n" +
            "Unity Point B = " + unityPointB + "\n" +
            "Unity距離 = " + unityDistance.ToString("F4") + "\n" +
            "Unity / JSON = " + scaleRatio.ToString("F4")
        );
    }
}