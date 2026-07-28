using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;

public class SceneStateBuilder : MonoBehaviour
{
    [Header("Input")]
    public string jsonFileName = "sample_unified-1_scenestate.json";

    [Header("Debug")]
    public bool debugObjectSize = true;

    // ===== 原因調査用 =====
    // true にすると、家具がどの壁にどの程度めり込んでいるかをConsoleに出す
    public bool debugFurnitureWallOverlap = true;

    [Header("Furniture")]
    public float furnitureColliderMargin = 0f;

    [Header("Wall")]
    public float defaultWallThickness = 0.1f;

    [Header("Furniture Wall Resolve")]
    public bool resolveFurnitureWallOverlap = true;
    public float furnitureWallPadding = 0.02f;
    public float maxFurnitureCorrection = 0.10f;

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
    async System.Threading.Tasks.Task BuildScene()
    {
        SceneStateRoot root = LoadSceneStateJson();

        if (root == null)
        {
            Debug.LogError("SceneState JSON の読み込みに失敗しました");
            return;
        }

        coordinate = new SceneCoordinate(root);

        BuildFloors(root);
        BuildWalls(root);
        BuildFurniture(root);

        if (resolveFurnitureWallOverlap)
        {
            FurnitureWallResolver.Resolve(
                furnitureObjects,
                wallObjects,
                furnitureWallPadding,
                maxFurnitureCorrection,
                true
            );
        }

       // ===== NavMesh生成 =====
        NavMeshBuilderHelper.Build(
            floorObjects,
            wallObjects,
            furnitureObjects,
            true
        );

        // ===== スタート・ゴール候補点を作成して可視化 =====
        List<Vector3> furnitureNavPoints = null;

        if (createFurnitureNavigationPoints)
        {
            furnitureNavPoints =
                FurnitureNavigationPointBuilder.CreateNavigationPoints(
                    furnitureObjects,
                    navPointOffsetFromFurniture,
                    navMeshSampleRadius,
                    showFurnitureNavPointMarkers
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
                showStartGoalMarkers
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

        // ==========================================================
        // まだ呼ばない処理
        // 床・壁・家具の形状確認が終わってから戻す
        // ==========================================================

        // NavMeshBuilderHelper.Build(floorObjects, wallObjects, furnitureObjects);

        // GlbVisualLoader.Load(...);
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

    void BuildFloors(SceneStateRoot root)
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
            if (element.type != "Floor") continue;

            GameObject floor = FloorBuilder.Create(
                element,
                coordinate,
                debugObjectSize
            );

            if (floor != null)
            {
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
}