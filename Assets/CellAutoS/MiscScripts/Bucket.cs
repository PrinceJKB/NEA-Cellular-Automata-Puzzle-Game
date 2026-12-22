using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Bucket
{
    // This value determines how many pixels of a bucket
    // can be empty space or other particles that aren't
    // the Required Particle to be classed as full.
    private static int RequirementVariability = 12;

    private static List<GameObject> PreviewParticlesGameObjects = new List<GameObject>();
    private static List<GameObject> PreviewBucketMap = new List<GameObject>();

    
    private (int, int) BottomLeft;
    private (int, int) TopRight;
    private ParticleType RequiredParticle;

    public int BotLeftX { get; private set; }
    public int BotLeftY { get; private set; }
    public int TopRightX { get; private set; }
    public int TopRightY { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public int MaxReqiured { get; private set; }
    public int MinRequired { get; private set; }
    public int FillCount { get; private set; } = 0;



    public Bucket((int, int) bottomLeft, (int, int) topRight, ParticleType requiredParticle)
    {
        this.BottomLeft = bottomLeft;
        this.TopRight = topRight;
        this.RequiredParticle = requiredParticle;
        BotLeftX = bottomLeft.Item1;
        BotLeftY = bottomLeft.Item2;
        TopRightX = topRight.Item1;
        TopRightY = topRight.Item2;
        Width = System.Math.Abs(BotLeftX - TopRightX);
        Height = System.Math.Abs(BotLeftY - TopRightY);
        MaxReqiured = (Width * Height) - Width - Height - Width;
        MinRequired = MaxReqiured - RequirementVariability;

    }

    public static void DestroyAllPreviewImages(bool levelReset = false)
    {
        for (int i = 0; i < PreviewParticlesGameObjects.Count; i++)
        {
            Object.DestroyImmediate(PreviewParticlesGameObjects.ElementAt(i));
        }
        PreviewParticlesGameObjects.Clear();

        if (levelReset)
        {
            for (int i = 0; i < PreviewBucketMap.Count; i++)
            {
                Object.DestroyImmediate(PreviewBucketMap[i]);
            }
            PreviewBucketMap.Clear();
        }
    }
    public static bool SpawnBucketPreview(CellSpace cellSpace, int posX, int posY, int Width, int Height, bool permanent = false)
    {
        int botLeftX = posX;
        int botLeftY = posY;
        int topRightX = botLeftX + Width;
        int topRightY = botLeftY + Height;

        DestroyAllPreviewImages();

        if (permanent)
        {
            for (int x = botLeftX; x <= topRightX; x++)
            {
                Particle particle = cellSpace.GetParticleAt(x, botLeftY);
                if (particle == null) return false;
                PreviewBucketMap.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(x, botLeftY), Quaternion.identity));

                Particle particle2 = cellSpace.GetParticleAt(x, botLeftY + 1);
                if (particle2 == null) return false;
                PreviewBucketMap.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(x, botLeftY + 1), Quaternion.identity));
            }


            for (int y = topRightY; y >= botLeftY; y--)
            {
                Particle particle = cellSpace.GetParticleAt(topRightX, y);
                if (particle == null) return false;
                PreviewBucketMap.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(topRightX, y), Quaternion.identity));

                Particle particle2 = cellSpace.GetParticleAt(topRightX + 1, y);
                if (particle2 == null) return false;
                PreviewBucketMap.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(topRightX + 1, y), Quaternion.identity));

            }

            for (int y = botLeftY; y <= topRightY; y++)
            {
                Particle particle = cellSpace.GetParticleAt(botLeftX, y);
                if (particle == null) return false;
                PreviewBucketMap.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(botLeftX, y), Quaternion.identity));

                Particle particle2 = cellSpace.GetParticleAt(botLeftX - 1, y);
                if (particle2 == null) return false;
                PreviewBucketMap.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(botLeftX - 1, y), Quaternion.identity));

            }
        }
        else
        {
            for (int x = botLeftX; x <= topRightX; x++)
            {
                Particle particle = cellSpace.GetParticleAt(x, botLeftY);
                if (particle == null) return false;
                PreviewParticlesGameObjects.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(x, botLeftY), Quaternion.identity)); 

                Particle particle2 = cellSpace.GetParticleAt(x, botLeftY + 1);
                if (particle2 == null) return false;
                PreviewParticlesGameObjects.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(x, botLeftY + 1), Quaternion.identity));
            }

            for (int y = botLeftY; y <= topRightY; y++)
            {
                Particle particle = cellSpace.GetParticleAt(botLeftX, y);
                if (particle == null) return false;
                PreviewParticlesGameObjects.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(botLeftX, y), Quaternion.identity));

                Particle particle2 = cellSpace.GetParticleAt(botLeftX - 1, y);
                if (particle2 == null) return false;
                PreviewParticlesGameObjects.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(botLeftX - 1, y), Quaternion.identity));

            }

            for (int y = topRightY; y >= botLeftY; y--)
            {
                Particle particle = cellSpace.GetParticleAt(topRightX, y);
                if (particle == null) return false;
                PreviewParticlesGameObjects.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(topRightX, y), Quaternion.identity));

                Particle particle2 = cellSpace.GetParticleAt(topRightX + 1, y);
                if (particle2 == null) return false;
                PreviewParticlesGameObjects.Add(Object.Instantiate(cellSpace.GetPreviewPixelPrefab(), new Vector2(topRightX + 1, y), Quaternion.identity));

            }
        }
        return true;
    }

    public void SpawnBucket(CellSpace cellSpace, ParticleType material = ParticleType.STONE)
    {
        for (int x = BotLeftX; x <= TopRightX; x++)
        {
            Particle particle = cellSpace.GetParticleAt(x, BotLeftY);
            if (particle == null) break;
            cellSpace.SpawnParticleByType(material, x, BotLeftY);
            Particle particle2 = cellSpace.GetParticleAt(x, BotLeftY + 1);
            if (particle2 == null) break;
            cellSpace.SpawnParticleByType(material, x, BotLeftY + 1);
        }

        for (int y = BotLeftY; y <= TopRightY; y++)
        {
            Particle particle = cellSpace.GetParticleAt(BotLeftX, y);
            if (particle == null) break;
            cellSpace.SpawnParticleByType(material, BotLeftX, y);
            Particle particle2 = cellSpace.GetParticleAt(BotLeftX - 1, y);
            if (particle2 == null) break;
            cellSpace.SpawnParticleByType(material, BotLeftX - 1, y);
        }

        for (int y = TopRightY; y >= BotLeftY; y--)
        {
            Particle particle = cellSpace.GetParticleAt(TopRightX, y);
            if (particle == null) break;
            cellSpace.SpawnParticleByType(material, TopRightX, y);
            Particle particle2 = cellSpace.GetParticleAt(TopRightX + 1, y);
            if (particle2 == null) break;
            cellSpace.SpawnParticleByType(material, TopRightX + 1, y);
        }
    }


    public bool CheckIfFilled(CellSpace cellSpace)
    {
        int requiredCount = 0;

        for (int x = BotLeftX; x < TopRightX; x++)
        {
            for (int y = BotLeftY; y < TopRightY; y++)
            {
                Particle particle = cellSpace.GetParticleAt(x, y);
                if (particle == null) break;
                if (particle is EmptySpace) continue;
                
                if (particle.ParticleType == RequiredParticle)
                {
                    requiredCount++;
                }

                FillCount = requiredCount;

                if (requiredCount > MinRequired)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // This function checks if a coordinate is within the 
    // area of a bucket in this level.
    public bool IsInBoundsOfBucket(int xPos, int yPos)
    {
        int botLeftX = BottomLeft.Item1;
        int botLeftY = BottomLeft.Item2;
        int topRightX = TopRight.Item1;
        int topRightY = TopRight.Item2;

        for (int x = botLeftX; x < topRightX; x++)
        {
            for (int y = botLeftY; y < topRightY; y++)
            {
                if (x == xPos && y == yPos)
                {
                    return true;
                }
            }
        }
        return false;
    }
    public ParticleType GetRequiredParticleType()
    {
        return RequiredParticle;
    }
}