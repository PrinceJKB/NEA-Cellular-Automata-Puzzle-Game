using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoveringOverFirstUnlock : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject FirstUnlockDescription;

    private bool mouseOver = false;

    public void OnPointerEnter(PointerEventData eventData)
    {
        StartCoroutine(FadeDescriptionBoxUp());
        mouseOver = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        StartCoroutine(FadeDescriptionBoxDown());
        mouseOver = false;
    }

    private IEnumerator FadeDescriptionBoxUp()
    {
        if (mouseOver) yield break;
        FirstUnlockDescription.SetActive(true);
        FirstUnlockDescription.transform.localScale = Vector3.one;
        yield return null;
    }

    private IEnumerator FadeDescriptionBoxDown()
    {
        if (!mouseOver) yield break;
        FirstUnlockDescription.transform.localScale = Vector3.zero;
        yield return null;
    }
}
