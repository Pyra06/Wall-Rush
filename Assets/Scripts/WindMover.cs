using System.Collections;
using UnityEngine;

public class WindMover : MonoBehaviour
{
    private Vector3 moveDirection;
    private float moveSpeed;
    private Vector3 targetPosition;
    public Transform CameraTranform;

    private void Awake()
    {
        CameraTranform = Camera.main.transform;
    }

    public void SetDirection(Vector3 spawnPosition, float bias)
    {
        Vector3 outwardDirection = (spawnPosition - new Vector3(0, 0, spawnPosition.z)).normalized;

        targetPosition = outwardDirection * bias;

        // Move direction is outward + backward
        moveDirection = new Vector3(targetPosition.x, targetPosition.y, -1).normalized;

        StartCoroutine(MoveWind());
    }

    IEnumerator MoveWind()
    {
        while (transform.position.z > -20)
        {
            moveSpeed = GameManager.Instance.wallSpeed * 1f; // Adjust speed
            transform.position += moveDirection * moveSpeed * Time.deltaTime;

            yield return null;
        }

        Destroy(gameObject);
    }
}
