using UnityEngine.UI;
using UnityEngine;
using System;

public class ParticleCollectionController : MonoBehaviour
{
    public static ParticleCollectionController Instance;


    [SerializeField] private Text ParticleUnlockText;

    [SerializeField] private GameObject FirstUnlockImage;
    [SerializeField] private GameObject SecondUnlockImage;
    [SerializeField] private GameObject ThirdUnlockImage;
    [SerializeField] private GameObject FourthUnlockImage;
    [SerializeField] private GameObject FifthUnlockImage;
    [SerializeField] private GameObject SixthUnlockImage;
    [SerializeField] private GameObject SeventhUnlockImage;

    [SerializeField] private GameObject FirstDescriptionBox;
    [SerializeField] private GameObject SecondDescriptionBox;
    [SerializeField] private GameObject ThirdDescriptionBox;
    [SerializeField] private GameObject FourthDescriptionBox;
    [SerializeField] private GameObject FifthDescriptionBox;
    [SerializeField] private GameObject SixthDescriptionBox;
    [SerializeField] private GameObject SeventhDescriptionBox;

    public static bool anyDescriptionBoxActive = false;

    private string FirstDescriptionText;
    private string SecondDescriptionText;
    private string ThirdDescriptionText;
    private string FourthDescriptionText;
    private string FifthDescriptionText;
    private string SixthDescriptionText;
    private string SeventhDescriptionText;
    
    private void Awake()
    {
        // By assigning this instance of the class as soon as
        // it is created, external scripts can access non-static
        // properties of this class using ParticleCollectionController.Instance.
        Instance = this;
    }
    private void Start()
    {
        anyDescriptionBoxActive = true;
        FirstDescriptionText = FirstDescriptionBox.transform.GetChild(0).GetComponent<Text>().text;
        SecondDescriptionText = SecondDescriptionBox.transform.GetChild(0).GetComponent<Text>().text;
        ThirdDescriptionText = ThirdDescriptionBox.transform.GetChild(0).GetComponent<Text>().text;
        FourthDescriptionText = FourthDescriptionBox.transform.GetChild(0).GetComponent<Text>().text;
        FifthDescriptionText = FifthDescriptionBox.transform.GetChild(0).GetComponent<Text>().text;
        SixthDescriptionText = SixthDescriptionBox.transform.GetChild(0).GetComponent<Text>().text;
        SeventhDescriptionText = SeventhDescriptionBox.transform.GetChild(0).GetComponent<Text>().text;
        SetUnlockImages();
    }

    private void Update()
    {
        CheckIfMouseIsHoveringOverACollectable();   
    }

    private void CheckIfMouseIsHoveringOverACollectable()
    {

    }

    public void SetUnlockImages()
    {
        if (PlayerPrefs.GetInt("UnlockedSand", 0) == 0)
        {
            FirstUnlockImage.SetActive(false);
            FirstDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = "       ???";
        }
        else
        {
            FirstUnlockImage.SetActive(true);
            FirstDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = FirstDescriptionText;

            ParticleUnlockText.text = "Particles - 1/7";

        }
        if (PlayerPrefs.GetInt("UnlockedFire", 0) == 0)
        {
            SecondUnlockImage.SetActive(false);
            SecondDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = "       ???";

        }
        else
        {
            SecondUnlockImage.SetActive(true);
            SecondDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = SecondDescriptionText;

            ParticleUnlockText.text = "Particles - 2/7";

        }
        if (PlayerPrefs.GetInt("UnlockedCoal", 0) == 0)
        {
            ThirdUnlockImage.SetActive(false);
            ThirdDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = "       ???";

        }
        else
        {
            ThirdUnlockImage.SetActive(true);
            ThirdDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = ThirdDescriptionText;

            ParticleUnlockText.text = "Particles - 3/7";

        }
        if (PlayerPrefs.GetInt("UnlockedWood", 0) == 0)
        {
            FourthUnlockImage.SetActive(false);
            FourthDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = "       ???";

        }
        else
        {
            FourthUnlockImage.SetActive(true);
            FourthDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = FourthDescriptionText;
                
            ParticleUnlockText.text = "Particles - 4/7";

        }
        if (PlayerPrefs.GetInt("UnlockedAcid", 0) == 0)
        {
            FifthUnlockImage.SetActive(false);
            FifthDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = "       ???";

        }
        else
        {
            FifthUnlockImage.SetActive(true);
            FifthDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = FifthDescriptionText;

            ParticleUnlockText.text = "Particles - 5/7";

        }
        if (PlayerPrefs.GetInt("UnlockedWater", 0) == 0)
        {
            SixthUnlockImage.SetActive(false);
            SixthDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = "       ???";

        }
        else
        {
            SixthUnlockImage.SetActive(true);
            SixthDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = SixthDescriptionText;

            ParticleUnlockText.text = "Particles - 6/7";

        }
        if (PlayerPrefs.GetInt("UnlockedOil", 0) == 0)
        {
            SeventhUnlockImage.SetActive(false);
            SeventhDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = "       ???";

        }
        else
        {
            SeventhUnlockImage.SetActive(true);
            SeventhDescriptionBox.transform.GetChild(0).GetComponent<Text>().text = SeventhDescriptionText;

            ParticleUnlockText.text = "Particles - 7/7";

        }
    }

    public void ResetAllProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }
}
