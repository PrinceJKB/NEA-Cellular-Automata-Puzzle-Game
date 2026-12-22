using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class BucketRequirementTextUpdate : MonoBehaviour
{
    public static BucketRequirementTextUpdate Instance;

    [SerializeField] private Sprite AlchemicSymbol_Sand;
    [SerializeField] private Sprite AlchemicSymbol_Water;
    [SerializeField] private Sprite AlchemicSymbol_Acid;
    [SerializeField] private Sprite AlchemicSymbol_Oil;

    private TMP_FontAsset worldTextFontAsset;

    private class BucketLabel
    {
        public Bucket Bucket;
        public GameObject Root;
        public TextMeshPro FillText;
    }

    private readonly List<BucketLabel> activeBucketLabels = new List<BucketLabel>();
    private Transform labelRoot;

    private void Awake()
    {
        Instance = this;
        worldTextFontAsset = Resources.Load<TMP_FontAsset>("WorldFont SDF");
        if (worldTextFontAsset == null)
        {
            worldTextFontAsset = TMP_Settings.defaultFontAsset;
        }
        labelRoot = new GameObject("BucketRequirementLabels").transform;
    }

    private void OnDestroy()
    {
        DestroyAllLabels();
        if (labelRoot != null)
        {
            Destroy(labelRoot.gameObject);
        }
    }

    private void Update()
    {
        if (NewLevelManager.Instance == null || CellSpace.Instance == null) return;
        if (NewLevelManager.Instance.GetHasReachedFinalLevel()) return;

        List<Bucket> buckets = CellSpace.Instance.GetAllBuckets();
        EnsureBucketLabels(buckets);

        for (int i = 0; i < activeBucketLabels.Count; i++)
        {
            BucketLabel label = activeBucketLabels[i];
            if (label.Bucket == null || label.Root == null) continue;

            float centerX = label.Bucket.TopRightX - (label.Bucket.Width * 0.5f);
            float worldY = label.Bucket.TopRightY + 5f;
            label.Root.transform.position = new Vector3(centerX, worldY, 2f);
            label.FillText.text = $"{label.Bucket.FillCount}/{label.Bucket.MinRequired + 1}";

            bool shouldShow = label.Bucket.FillCount != 0;
            if (label.Root.activeSelf != shouldShow)
            {
                label.Root.SetActive(shouldShow);
            }
        }
    }

    public void ResetTexts()
    {
        if (CellSpace.Instance == null) return;
        EnsureBucketLabels(CellSpace.Instance.GetAllBuckets(), true);
    }

    private void EnsureBucketLabels(List<Bucket> buckets, bool forceRebuild = false)
    {
        if (labelRoot == null)
        {
            labelRoot = new GameObject("BucketRequirementLabels").transform;
        }

        bool shouldRebuild = forceRebuild || activeBucketLabels.Count != buckets.Count;
        if (!shouldRebuild)
        {
            for (int i = 0; i < buckets.Count; i++)
            {
                if (activeBucketLabels[i].Bucket != buckets[i])
                {
                    shouldRebuild = true;
                    break;
                }
            }
        }

        if (!shouldRebuild) return;
        DestroyAllLabels();

        for (int i = 0; i < buckets.Count; i++)
        {
            Bucket bucket = buckets[i];
            GameObject root = new GameObject($"BucketRequirement_{i + 1}");
            root.transform.SetParent(labelRoot, false);

            GameObject iconObject = new GameObject("Icon");
            iconObject.transform.SetParent(root.transform, false);
            iconObject.transform.localPosition = new Vector3(-1.2f, 0f, 0f);
            iconObject.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            SpriteRenderer iconRenderer = iconObject.AddComponent<SpriteRenderer>();
            iconRenderer.sprite = GetSymbolSprite(bucket.GetRequiredParticleType());
            iconRenderer.sortingOrder = 50;

            GameObject textObject = new GameObject("FillText", typeof(RectTransform));
            textObject.transform.SetParent(root.transform, false);
            textObject.transform.localPosition = new Vector3(0.2f, 0f, 0f);
            TextMeshPro fillText = textObject.AddComponent<TextMeshPro>();
            fillText.text = string.Empty;
            fillText.alignment = TextAlignmentOptions.Left;
            fillText.fontSize = 35f;
            fillText.enableWordWrapping = false;
            fillText.color = Color.white;
            if (worldTextFontAsset != null)
            {
                fillText.font = worldTextFontAsset;
            }
            fillText.rectTransform.sizeDelta = new Vector2(20f, 5f);
            MeshRenderer textRenderer = textObject.GetComponent<MeshRenderer>();
            if (textRenderer != null)
            {
                textRenderer.sortingOrder = 50;
            }

            BucketLabel label = new BucketLabel
            {
                Bucket = bucket,
                Root = root,
                FillText = fillText
            };

            root.SetActive(false);
            activeBucketLabels.Add(label);
        }
    }

    private Sprite GetSymbolSprite(ParticleType particleType)
    {
        switch (particleType)
        {
            case ParticleType.SAND: return AlchemicSymbol_Sand;
            case ParticleType.ACID: return AlchemicSymbol_Acid;
            case ParticleType.WATER: return AlchemicSymbol_Water;
            case ParticleType.OIL: return AlchemicSymbol_Oil;
            default: return AlchemicSymbol_Sand;
        }
    }

    private void DestroyAllLabels()
    {
        for (int i = 0; i < activeBucketLabels.Count; i++)
        {
            if (activeBucketLabels[i].Root != null)
            {
                Destroy(activeBucketLabels[i].Root);
            }
        }
        activeBucketLabels.Clear();
    }
}
