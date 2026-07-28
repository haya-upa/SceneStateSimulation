using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class FurnitureAgentWalker : MonoBehaviour
{
    private NavMeshAgent agent;
    private List<Vector3> routePoints = new List<Vector3>();
    private int currentTargetIndex = 0;

    public float arrivalDistance = 0.25f;

    public void Initialize(List<Vector3> points)
    {
        routePoints = points;

        agent = GetComponent<NavMeshAgent>();

        if (agent == null)
        {
            agent = gameObject.AddComponent<NavMeshAgent>();
        }

        agent.radius = 0.2f;
        agent.height = 1.6f;
        agent.speed = 1.5f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;

        if (routePoints == null || routePoints.Count < 2)
        {
            Debug.LogWarning("移動点が2個未満なのでAgentを動かせません");
            return;
        }

        transform.position = routePoints[0];
        currentTargetIndex = 1;

        agent.Warp(routePoints[0]);
        agent.SetDestination(routePoints[currentTargetIndex]);

        Debug.Log(
            "Agent開始: start = " +
            routePoints[0] +
            " / goal = " +
            routePoints[currentTargetIndex]
        );
    }

    void Update()
    {
        if (agent == null) return;
        if (routePoints == null || routePoints.Count < 2) return;
        if (agent.pathPending) return;

        if (agent.remainingDistance <= arrivalDistance)
        {
            currentTargetIndex++;

            if (currentTargetIndex >= routePoints.Count)
            {
                Debug.Log("Agent移動完了");
                agent.isStopped = true;
                return;
            }

            agent.SetDestination(routePoints[currentTargetIndex]);

            Debug.Log(
                "次の目的地へ移動: index = " +
                currentTargetIndex +
                " / target = " +
                routePoints[currentTargetIndex]
            );
        }
    }
}