using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BackgroundParallaxEffect : MonoBehaviour
{
    private Transform player;
    public Transform[] backgroundLayers; // Assign all background layers in order (back to front)
    public float[] parallaxScales; // Bias for each layer movement

    private float lastPlayerX;

    void Start()
    {
        if (player == null)
        {
            return;
        }

        lastPlayerX = player.position.x;
    }

    void Update()
    {
        if (player == null)
        {
            if (GameObject.FindWithTag("PlayerHolder"))
            {
                player = GameObject.FindWithTag("PlayerHolder").transform;
            }
            return;
        }

        float playerX = player.position.x;

        for (int i = 0; i < backgroundLayers.Length; i++)
        {
            float bias = parallaxScales[i]; // Bias per layer
            Vector3 targetPosition = backgroundLayers[i].position;

            // Determine the target X position based on the player's range
            if (playerX >= 2)
                targetPosition.x = 2 * bias;
            else if (playerX <= -2)
                targetPosition.x = -2 * bias;
            else
                targetPosition.x = 0; // Reset to default when player moves back to 0

            // Smooth transition
            backgroundLayers[i].position = Vector3.Lerp(
                backgroundLayers[i].position,
                targetPosition,
                Time.deltaTime * 2f // Smooth movement
            );
        }
    }
}
