using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public sealed class CalculateNavMesh : MonoBehaviour
{
    [Header("Calculation")]
    [SerializeField] private bool calculateOnStart = true;
    [SerializeField] private bool logResult = true;

    [Header("Result")]
    [SerializeField] private double totalArea;
    [SerializeField] private int triangleCount;

    public double TotalArea => totalArea;
    public int TriangleCount => triangleCount;

    IEnumerator Start()
    {
        if (!calculateOnStart)
        {
            yield break;
        }

        // 他のStartでランタイム生成されるNavMeshの反映を待つ
        yield return null;

        Recalculate();
    }

    [ContextMenu("Calculate NavMesh Total Area")]
    public void Recalculate()
    {
        totalArea = CalculateTotalArea(out triangleCount);

        if (!logResult)
        {
            return;
        }

        if (triangleCount == 0)
        {
            Debug.LogWarning(
                "NavMeshの面積を計算できませんでした。" +
                "NavMeshが生成・ロード済みか確認してください。",
                this
            );

            return;
        }

        Debug.Log(
            "NavMeshの総面積 = " + totalArea.ToString("F3") +
            " 平方ユニット / triangle count = " + triangleCount,
            this
        );
    }

    public static double CalculateTotalArea()
    {
        return CalculateTotalArea(out _);
    }

    public static double CalculateTotalArea(out int calculatedTriangleCount)
    {
        NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();

        Vector3[] vertices = triangulation.vertices;
        int[] indices = triangulation.indices;

        calculatedTriangleCount = 0;

        if (vertices == null ||
            indices == null ||
            vertices.Length == 0 ||
            indices.Length < 3)
        {
            return 0d;
        }

        double area = 0d;

        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            int indexA = indices[i];
            int indexB = indices[i + 1];
            int indexC = indices[i + 2];

            if (!IsValidIndex(indexA, vertices.Length) ||
                !IsValidIndex(indexB, vertices.Length) ||
                !IsValidIndex(indexC, vertices.Length))
            {
                continue;
            }

            area += CalculateTriangleArea(
                vertices[indexA],
                vertices[indexB],
                vertices[indexC]
            );

            calculatedTriangleCount++;
        }

        return area;
    }

    static bool IsValidIndex(int index, int vertexCount)
    {
        return index >= 0 && index < vertexCount;
    }

    static double CalculateTriangleArea(
        Vector3 a,
        Vector3 b,
        Vector3 c
    )
    {
        double abX = (double)b.x - a.x;
        double abY = (double)b.y - a.y;
        double abZ = (double)b.z - a.z;

        double acX = (double)c.x - a.x;
        double acY = (double)c.y - a.y;
        double acZ = (double)c.z - a.z;

        double crossX = abY * acZ - abZ * acY;
        double crossY = abZ * acX - abX * acZ;
        double crossZ = abX * acY - abY * acX;

        return Math.Sqrt(
            crossX * crossX +
            crossY * crossY +
            crossZ * crossZ
        ) * 0.5d;
    }

    [ContextMenu("Count NavMesh Surfaces")]
    public void CountNavMeshSurfaces()
    {
        NavMeshSurface[] surfaces =
        UnityEngine.Object.FindObjectsByType<NavMeshSurface>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        Debug.Log(
            "=== NavMeshSurface Count ===\n" +
            "NavMeshSurface数 = " + surfaces.Length
        );

        for (int i = 0; i < surfaces.Length; i++)
        {
            NavMeshSurface surface = surfaces[i];

            if (surface == null) continue;

            string dataInfo = "null";

            if (surface.navMeshData != null)
            {
                dataInfo =
                    surface.navMeshData.name +
                    " / InstanceID = " +
                    surface.navMeshData.GetInstanceID();
            }

            Debug.Log(
                "[" + i + "] " +
                "GameObject = " + surface.gameObject.name +
                " / Surface InstanceID = " +
                surface.GetInstanceID() +
                " / NavMeshData = " +
                dataInfo
            );
        }
    }    
}
