using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class PopupImageController : MonoBehaviour
{
    public static PopupImageController Instance { get; private set; }

    // Inspector labels make it easier to navigate in the Unity Inspector
    [InspectorLabel("Powders")]
    [SerializeField]
    private GameObject Sand;

    [SerializeField]
    private GameObject Dirt;

    [SerializeField]
    private GameObject Coal;

    [SerializeField]
    private GameObject Sawdust;

    [InspectorLabel("Liquids")]
    [SerializeField]
    private GameObject Water;

    [SerializeField]
    private GameObject Oil;

    [SerializeField]
    private GameObject Acid;

    private List<GameObject> InstantiatedPopups;


    private void Awake()
    {
        // By assigning this instance of the class as soon as
        // it is created, external scripts can access non-static
        // properties of this class using PopupImageController.Instance.
        Instance = this;
        InstantiatedPopups = new List<GameObject>();
    }

    public void DeleteAllPopUps()
    {
        for (int i = 0; i < InstantiatedPopups.Count; i++)
        {
            if (InstantiatedPopups[i] == null) continue;
            DestroyImmediate(InstantiatedPopups[i]);
        }
        InstantiatedPopups.Clear();
    }

    public void SpawnPopUpsAtBuckets(CellSpace cellSpace)
    {
        if (cellSpace == null) return;

        foreach (Bucket bucket in cellSpace.GetAllBuckets())
        {
            int x = bucket.TopRightX - (bucket.Width / 2);
            int y = bucket.TopRightY + 5;
            SpawnTrackedPopupAtPoint(bucket.GetRequiredParticleType(), x, y);
        }
    }

    public GameObject SpawnTrackedPopupAtPoint(ParticleType type, int x, int y)
    {
        GameObject popup = SpawnPopupAtPoint(type, x, y);
        if (popup != null)
        {
            InstantiatedPopups.Add(popup);
        }
        return popup;
    }

    public GameObject SpawnPopupAtPoint(ParticleType type, int x, int y)
    {
        switch (type)
        {
            case ParticleType.SAND:
                return Instantiate(Sand, new Vector3(x, y, 10), Quaternion.identity);
            case ParticleType.DIRT:
                return Instantiate(Dirt, new Vector3(x, y, 10), Quaternion.identity);
            case ParticleType.COAL:
                return Instantiate(Coal, new Vector3(x, y, 10), Quaternion.identity);
            case ParticleType.WATER:
                return Instantiate(Water, new Vector3(x, y, 10), Quaternion.identity);
            case ParticleType.OIL:
                return Instantiate(Oil, new Vector3(x, y, 10), Quaternion.identity);
            case ParticleType.ACID:
                return Instantiate(Acid, new Vector3(x, y, 10), Quaternion.identity);
        }
        return null;
    }
}
