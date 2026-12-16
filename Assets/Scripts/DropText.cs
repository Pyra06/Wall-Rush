using System.Collections;
using UnityEngine;

public class DropText : MonoBehaviour
{
    public float dropYPosition = -1.35f; // Target Y position
    public float lerpSpeed = 3f;        // Speed of lerping

    private GameObject player;
    private bool hasDropped = false; // To check if it has already dropped

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("PlayerHolder");
    }

    void Update()
    {
        if (player == null || hasDropped) return;

        float distance = transform.position.z - player.transform.position.z;

        if (distance <= 55f)
        {
            StartCoroutine(DropAnimation());
            hasDropped = true;
        }
    }

    IEnumerator DropAnimation()
    {
        float elapsedTime = 0f;

        Vector3 startPosition;
        Vector3 targetPosition;

        while (elapsedTime < lerpSpeed * 3)
        {
            startPosition = transform.localPosition;
            targetPosition = new Vector3(startPosition.x, dropYPosition, startPosition.z);

            transform.localPosition = Vector3.Lerp(startPosition, targetPosition, elapsedTime);
            elapsedTime += Time.deltaTime * lerpSpeed;
            yield return null;
        }

        startPosition = transform.localPosition;
        targetPosition = new Vector3(startPosition.x, dropYPosition, startPosition.z);

        transform.localPosition = targetPosition;
    }
}
