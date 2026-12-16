using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Buttons shrink slightly while held. Added to the scene's buttons by GameHud.</summary>
public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private Vector3 rest;
    private bool held;
    private Coroutine routine;

    public void OnPointerDown(PointerEventData e)
    {
        Button b = GetComponent<Button>();
        if (held || (b != null && !b.interactable)) return;
        if (routine == null) rest = transform.localScale;
        held = true;
        Animate(rest * 0.92f);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (!held) return;
        held = false;
        if (isActiveAndEnabled) Animate(rest);
        else transform.localScale = rest;
    }

    private void OnDisable()
    {
        if (held || routine != null) transform.localScale = rest;
        held = false;
        routine = null;
    }

    private void Animate(Vector3 target)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Run(target));
    }

    private IEnumerator Run(Vector3 target)
    {
        Vector3 from = transform.localScale;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.1f)
        {
            transform.localScale = Vector3.Lerp(from, target, FxFactory.OutCubic(t));
            yield return null;
        }
        transform.localScale = target;
        routine = null;
    }
}
