using UnityEngine;

public sealed class VentHatch : MonoBehaviour
{
    [SerializeField] private Transform hinge;
    [SerializeField] private float openAngle = -108f;
    [SerializeField, Min(0f)] private float travelTime = 0.45f;

    private Quaternion closedRotation;
    private float currentAngle;
    private bool initialized;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        Initialize();
    }

    private void Update()
    {
        if (!initialized)
            return;

        float target = IsOpen ? openAngle : 0f;
        if (Mathf.Approximately(currentAngle, target))
            return;

        float step = travelTime > 0f ? Mathf.Abs(openAngle) / travelTime * Time.deltaTime : Mathf.Infinity;
        ApplyAngle(Mathf.MoveTowards(currentAngle, target, step));
    }

    public void Open() => SetOpen(true);

    public void Close() => SetOpen(false);

    public void Toggle() => SetOpen(!IsOpen);

    public void SetOpen(bool open)
    {
        if (!Initialize())
            return;

        IsOpen = open;
        if (travelTime <= 0f)
            ApplyAngle(open ? openAngle : 0f);
    }

    public void SetOpenImmediate(bool open)
    {
        if (!Initialize())
            return;

        IsOpen = open;
        ApplyAngle(open ? openAngle : 0f);
    }

    private bool Initialize()
    {
        if (initialized)
            return true;
        if (hinge == null)
            return false;

        closedRotation = hinge.localRotation;
        initialized = true;
        return true;
    }

    private void ApplyAngle(float angle)
    {
        currentAngle = angle;
        hinge.localRotation = closedRotation * Quaternion.AngleAxis(angle, Vector3.up);
    }
}

