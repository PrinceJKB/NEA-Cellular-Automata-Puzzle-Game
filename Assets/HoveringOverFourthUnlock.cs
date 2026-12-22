using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoveringOverFourthUnlock : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject FourthUnlockDescription;

    private bool mouseOver = false;
    private bool currentlyAnimating = false;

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
        FourthUnlockDescription.SetActive(true);
        FourthUnlockDescription.transform.localScale = Vector3.one;
        yield return null;
    }

    private IEnumerator FadeDescriptionBoxDown()
    {
        if (!mouseOver) yield return null;
        FourthUnlockDescription.transform.localScale = Vector3.zero;
        yield return null;
    }
}
