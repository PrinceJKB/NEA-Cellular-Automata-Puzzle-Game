using TMPro;
using UnityEngine;

public class DetectParticleUnderMouse : MonoBehaviour
{ 
    [SerializeField] private TextMeshProUGUI particleText;

    CellSpace cellSpace;


    private void Start()
    {
        cellSpace = CellSpace.Instance;
    }
    private void Update()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        int mouseX = Mathf.RoundToInt(mousePos.x);
        int mouseY = Mathf.RoundToInt(mousePos.y);
        Particle particle = cellSpace.GetParticleAt(mouseX, mouseY);
        if (particle != null)
        {
            if (particle is not EmptySpace)
            {
                if (particle.Name != "noname")
                {
                    if (particleText.text == particle.Name) return;
                    StartCoroutine(HelperFunctions.FadeTextToFullAlpha(0.5f, particleText));
                    particleText.text = particle.Name;
                    return;
                }
            }
        }
        //StartCoroutine(HelperFunctions.FadeTextToZeroAlpha(0.5f, particleText));
        particleText.text = "";
    }
}