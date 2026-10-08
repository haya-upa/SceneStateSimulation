using System.Collections.Generic;          // Listを使う
using System.IO;                           // ファイル検索を使う
using UnityEditor;                         // EditorWindowを使う
using UnityEngine;                         // Unity基本機能


public class LayoutBrowserWindow
    : EditorWindow                         // 専用Windowを作る
{
    private readonly List<RoomGroupRecord> roomGroups = new List<RoomGroupRecord>();
    private readonly List<LayoutRecord> layouts = new List<LayoutRecord>();
    private readonly List<LayoutSimilarityRecord> similarLayouts = new List<LayoutSimilarityRecord>();

    private int selectedRoomIndex = -1;
    private int selectedLayoutId = -1;
    private int currentLayoutId = -1;
    private enum DisplayMode
    {
        SimilarityOrder,
        ThresholdRepresentative
    }

    private DisplayMode displayMode = DisplayMode.SimilarityOrder;

    private readonly double[] similarityThresholds =
    {
        0.3, 0.4, 0.5, 0.6, 0.7, 0.8
    };

private const double ThresholdTolerance = 0.05;

private Vector2 scrollPosition;

    [MenuItem("Tools/Layout Browser")]
    public static void OpenWindow()         // Windowを開く処理
    {
        LayoutBrowserWindow window =
            GetWindow<
                LayoutBrowserWindow
            >(
                "Layout Browser"
            );                              // Windowを生成

        window.minSize =
            new Vector2(
                430f,
                350f
            );                              // 最小サイズ設定

        window.RefreshDatabase();    
    }


    private void OnEnable()                 // Window有効時に実行
    {
         RefreshDatabase();                 // JSON一覧を更新
    }


    private void OnGUI()
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("SceneState Layout Browser", EditorStyles.boldLabel);

        if (roomGroups.Count == 0)
        {
            EditorGUILayout.HelpBox("Room Groupがありません。", MessageType.Warning);

            if (GUILayout.Button("DBを再読込"))
                RefreshDatabase();

            return;
        }

        string[] roomNames = new string[roomGroups.Count];

        for (int i = 0; i < roomGroups.Count; i++)
            roomNames[i] = roomGroups[i].roomName;

        int newRoomIndex = EditorGUILayout.Popup(
            "Room Group",
            selectedRoomIndex,
            roomNames
        );

        if (newRoomIndex != selectedRoomIndex)
        {
            selectedRoomIndex = newRoomIndex;
            LoadRoomLayouts();
        }

        EditorGUILayout.Space(5);

        if (currentLayoutId >= 0)
        {
            LayoutRecord current = GetLayoutById(currentLayoutId);

            if (current != null)
                EditorGUILayout.LabelField("現在表示中", current.fileName);
        }
        else
        {
            EditorGUILayout.LabelField("現在表示中", "なし");
        }

        displayMode = (DisplayMode)EditorGUILayout.EnumPopup(
            "表示モード",
            displayMode
        );

        EditorGUILayout.Space(5);

        EditorGUILayout.Space(8);

        DrawLayoutList();

        EditorGUILayout.Space(10);

        GUI.enabled = selectedLayoutId >= 0;

        if (GUILayout.Button("選択したレイアウトを3D表示", GUILayout.Height(35)))
            BuildSelectedLayout();

        GUI.enabled = true;

        if (GUILayout.Button("DBを再読込", GUILayout.Height(28)))
            RefreshDatabase();
    }

    private void DrawLayoutList()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(
            scrollPosition,
            GUILayout.Height(280)
        );

        if (currentLayoutId < 0)
        {
            foreach (LayoutRecord layout in layouts)
                DrawLayoutRow(layout.layoutId, layout.sampleIndex, layout.fileName, null);
        }
        else
        {
            LayoutRecord current = GetLayoutById(currentLayoutId);

            if (current != null)
                DrawLayoutRow(
                    current.layoutId,
                    current.sampleIndex,
                    current.fileName,
                    1.0
                );

            if (displayMode == DisplayMode.SimilarityOrder)
                DrawSimilarityOrder();
            else
                DrawThresholdRepresentatives();
        }
        EditorGUILayout.EndScrollView();
    }

    private void DrawSimilarityOrder()
    {
        foreach (LayoutSimilarityRecord item in similarLayouts)
        {
            DrawLayoutRow(
                item.layoutId,
                item.sampleIndex,
                item.fileName,
                item.similarity
            );
        }
    }

    private void DrawThresholdRepresentatives()
    {
        foreach (double threshold in similarityThresholds)
        {
            LayoutSimilarityRecord nearest = null;
            double nearestDifference = double.MaxValue;

            foreach (LayoutSimilarityRecord item in similarLayouts)
            {
                double difference =
                    System.Math.Abs(item.similarity - threshold);

                if (difference > ThresholdTolerance)
                    continue;

                if (difference < nearestDifference)
                {
                    nearest = item;
                    nearestDifference = difference;
                }
            }

            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(
                "閾値 " + threshold.ToString("F1"),
                GUILayout.Width(70)
            );

            if (nearest != null)
            {
                DrawLayoutRow(
                    nearest.layoutId,
                    nearest.sampleIndex,
                    nearest.fileName,
                    nearest.similarity
                );
            }
            else
            {
                GUILayout.Label("なし");
            }

            EditorGUILayout.EndHorizontal();
        }
    }
    private void DrawLayoutRow(
        int layoutId,
        int sampleIndex,
        string fileName,
        double? similarity
    )
    {
        EditorGUILayout.BeginHorizontal();

        bool selected = selectedLayoutId == layoutId;
        bool newSelected = GUILayout.Toggle(selected, "", GUILayout.Width(22));

        if (newSelected && !selected)
            selectedLayoutId = layoutId;

        GUILayout.Label("sample " + sampleIndex, GUILayout.Width(85));

        string similarityText = similarity.HasValue
            ? similarity.Value.ToString("F6")
            : "-";

        GUILayout.Label(similarityText, GUILayout.Width(80));
        GUILayout.Label(fileName);

        EditorGUILayout.EndHorizontal();
    }


   private void RefreshDatabase()
    {
        try
        {
            roomGroups.Clear();
            roomGroups.AddRange(LayoutDatabaseReader.GetRoomGroups());

            if (roomGroups.Count == 0)
            {
                selectedRoomIndex = -1;
                layouts.Clear();
                similarLayouts.Clear();
                return;
            }

            if (selectedRoomIndex < 0 || selectedRoomIndex >= roomGroups.Count)
                selectedRoomIndex = 0;

            LoadRoomLayouts();
        }
        catch (System.Exception ex)
        {
            Debug.LogError("DB読込失敗\n" + ex);
        }

        Repaint();
    }

    private void LoadRoomLayouts()
    {
        layouts.Clear();
        similarLayouts.Clear();

        selectedLayoutId = -1;
        currentLayoutId = -1;

        if (selectedRoomIndex < 0 || selectedRoomIndex >= roomGroups.Count)
            return;

        int roomGroupId = roomGroups[selectedRoomIndex].roomGroupId;

        layouts.AddRange(
            LayoutDatabaseReader.GetLayouts(roomGroupId)
        );

        Repaint();
    }

    private void BuildSelectedLayout()
    {
        LayoutRecord layout = GetLayoutById(selectedLayoutId);

        if (layout == null)
            return;

        if (!File.Exists(layout.absolutePath))
        {
            EditorUtility.DisplayDialog(
                "Layout Browser",
                "JSONが見つかりません。\n" + layout.absolutePath,
                "OK"
            );
            return;
        }

        SceneStateBuilder builder = FindSceneStateBuilder();

        if (builder == null)
        {
            EditorUtility.DisplayDialog(
                "Layout Browser",
                "SceneStateBuilderが見つかりません。",
                "OK"
            );
            return;
        }

        builder.BuildSceneFromFile(layout.absolutePath);

        currentLayoutId = layout.layoutId;
        selectedLayoutId = layout.layoutId;

        int roomGroupId = roomGroups[selectedRoomIndex].roomGroupId;

        similarLayouts.Clear();
        similarLayouts.AddRange(
            LayoutDatabaseReader.GetSimilarLayouts(
                roomGroupId,
                currentLayoutId
            )
        );

        Selection.activeGameObject = builder.gameObject;
        Repaint();

        Debug.Log(
            "Layout Browser: " +
            layout.fileName +
            " を表示しました"
        );
    }

    private LayoutRecord GetLayoutById(int layoutId)
    {
        foreach (LayoutRecord layout in layouts)
        {
            if (layout.layoutId == layoutId)
                return layout;
        }

        return null;
    }

    private SceneStateBuilder
        FindSceneStateBuilder()             // Builder検索
    {
        SceneStateBuilder[] builders =
            Object.FindObjectsByType<
                SceneStateBuilder
            >(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );                              // 非Active含めて検索

        if (
            builders == null ||
            builders.Length == 0
        )
        {
            return null;                    // 見つからない
        }

        return builders[0];                 // 最初の1個を返す
    }
}