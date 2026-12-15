using UnityEngine;

public class ElevatorObserver : MonoBehaviour
{
    [SerializeField] private Elevator elevator;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponentInChildren<Player>() != null)
            elevator.OnObserved();
    }
}
