using System.Collections.Generic;
using UnityEngine;

public class MovingObject : MonoBehaviour
{
    [SerializeField] private List<Vector3> waypoints;
    [SerializeField] private float speed;

    private int targetIndex;
    private int direction = 1;

    private void Start()
    {
        if (waypoints == null || waypoints.Count == 0) return;

        transform.position = waypoints[0];
        targetIndex = waypoints.Count > 1 ? 1 : 0;
    }

    private void Update()
    {
        if (waypoints == null || waypoints.Count < 2) return;

        float remaining = speed * Time.deltaTime;
        int maxSteps = waypoints.Count * 2;

        for (int i = 0; i < maxSteps && remaining > 0f; i++)
        {
            Vector3 target = waypoints[targetIndex];
            float distance = Vector3.Distance(transform.position, target);

            if (distance > remaining)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, remaining);
                return;
            }

            transform.position = target;
            remaining -= distance;

            if (targetIndex == waypoints.Count - 1) direction = -1;
            else if (targetIndex == 0) direction = 1;

            targetIndex += direction;
        }
    }
}
