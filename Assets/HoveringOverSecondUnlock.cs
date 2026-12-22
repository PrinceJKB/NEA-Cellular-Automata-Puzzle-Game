using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoveringOverSecondUnlock : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject SecondUnlockDescription;

    private bool currentlyAnimating = false;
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
        if (mouseOver) yield return null;
        SecondUnlockDescription.SetActive(true);
        SecondUnlockDescription.transform.localScale = Vector3.one;
        yield return null;
    }

    private IEnumerator FadeDescriptionBoxDown()
    {
        if (!mouseOver) yield return null;
        SecondUnlockDescription.transform.localScale = Vector3.zero;
        yield return null;
    }
}
