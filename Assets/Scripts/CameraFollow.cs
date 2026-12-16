using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float followSpeed = 7.5f;  
    public float rotationSpeed = 2.5f;  

    public bool NormalFollow = false;

    /// <summary>Added on top of the follow position by GameJuice (camera shake).</summary>
    public Vector3 ShakeOffset { get; set; }

    private Vector3 followPosition; // position without shake, so shake never drifts the camera
    private Vector3 initialOffset;
    private float fixedXRotation;

    void Start()
    {
        followPosition = transform.position;
        if (target == null)
        {
            Debug.LogError("CameraFollow: No target assigned!");
            return;
        }

        initialOffset = transform.position - target.position;

        if (!NormalFollow)
        {
            fixedXRotation = transform.eulerAngles.x;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 targetPosition = target.position + initialOffset;
        followPosition = Vector3.Lerp(followPosition, targetPosition, followSpeed * Time.deltaTime);
        transform.position = followPosition + ShakeOffset;


        if (!NormalFollow)
        {
            Quaternion targetRotation = Quaternion.LookRotation(target.position - transform.position);
            Vector3 eulerAngles = targetRotation.eulerAngles;
            eulerAngles.x = fixedXRotation;

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(eulerAngles), rotationSpeed * Time.deltaTime);
        }
    }
}
