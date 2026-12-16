using UnityEngine;

public class StarRotation : MonoBehaviour
{
    public float rotationSpeed = 50f;  // Speed of rotation
    public float floatSpeed = 1f;      // Speed of up and down movement
    public float floatAmplitude = 0.2f; // How much it moves up and down

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        // Rotate continuously around the Z-axis
        transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);

        // Move up and down using a sine wave
        float newY = startPosition.y + Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }
}
