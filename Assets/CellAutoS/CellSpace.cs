using MidniteOilSoftware;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CellSpace
{
    public static CellSpace Instance;

    private GameObject pixelPrefab;
    private GameObject noDrawZonePrefab;
    private GameObject previewPixelPrefab;


    private Particle[,] ParticlesList;
    private Chunk[,] Chunks;
    private List<Spout> SpoutList;
    private List<Bucket> BucketList;
    private bool[,] NoDrawZone;
    private GameObject[,] NoDrawZoneGameObjectMap;


    private Transform parent;
    private Transform chunkParent;
    private Transform noDrawZoneParent;

    private  bool game = true;
    private bool levelEditorMode = false;
    private bool menuSimulationMode = false;
    private bool drawChunks = false;

    private int width, height;
    private int listWidth, listHeight;

    private bool delayedObjectDespawns = false;

    NewLevelManager levelManager;


    public CellSpace(GameObject pixelPrefab, GameObject noDrawZonePrefab, GameObject previewPixelPrefab, bool gameMode, bool levelEditorMode, bool menuSimMode, int currentLevel = 1)
    {
        this.pixelPrefab = pixelPrefab;
        this.noDrawZonePrefab = noDrawZonePrefab;
        this.previewPixelPrefab = previewPixelPrefab;
        this.game = gameMode;
        this.levelEditorMode = levelEditorMode;
        this.menuSimulationMode = menuSimMode;

        levelManager = new NewLevelManager(currentLevel, menuSimMode);
    }

    // This function makes sure that particles are only stepped once
    // per frame as to not create a 'teleporting' effect from particles
    // moving more than once (per frame)
    private void ResetParticleFrameSteps()
    {
        for (int y = 0; y < ParticlesList.GetLength(0); y++)
        {
            for (int x = 0; x < ParticlesList.GetLength(1); x++)
            {
                Particle aParticle = ParticlesList[y, x];
                if (aParticle != null)
                {
                    aParticle.SetHasSteppedThisFrame(false);
                }
            }
        }
    }

    // This function is only called if you set 'drawChunks' to true and it
    // displays all the active chunks in real time.
    private void DrawChunks()
    {
        for (int y = 0; y < Chunks.GetLength(0); y++)
        {
            for (int x = 0; x < Chunks.GetLength(1); x++)
            {
                Chunk chunk = Chunks[y, x];
                if (chunk.ShouldStep)
                {
                    GameObject go = UnityEngine.Object.Instantiate(pixelPrefab,
                        new Vector3((chunk.TopLeft.Item1 + chunk.BottomRight.Item1) / 2, (chunk.TopLeft.Item2 + chunk.BottomRight.Item2) / 2),
                        Quaternion.identity, chunkParent);
                    go.name = $"Active Chunk [{x}, {y}";
                    go.transform.localScale = new Vector3(Chunk.Size, Chunk.Size, 1);
                    go.GetComponent<SpriteRenderer>().color = new Color32(40, 40, 40, 50);
                }
            }
        }
    }
    private void DeleteChunkDrawings()
    {
        for (int i = 0; i < chunkParent.childCount; i++)
        {
            if (chunkParent.GetChild(i) != null)
            {
                UnityEngine.Object.DestroyImmediate(chunkParent.GetChild(i).gameObject);
            }
        }
    }
    private bool CheckIfAllBucketsAreFilled()
    {
        bool allTrue = true;
        foreach(Bucket bucket in BucketList)
        {
            if (!bucket.CheckIfFilled(this))
            {
                allTrue = false;
            }
        }
        return allTrue;
    }
    private Chunk[,] GenerateChunks()
    {
        int rows = (int)Mathf.Ceil(height / Chunk.Size);
        int columns = (int)Mathf.Ceil(width / Chunk.Size);

        Chunk[,] chunks = new Chunk[rows, columns];

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                int xPos = c * Chunk.Size;
                int yPos = r * Chunk.Size;
                Chunk newChunk = new Chunk(
                    (Mathf.Min(xPos, width), Mathf.Min(yPos, height)),
                    (Mathf.Min(xPos + Chunk.Size, width), Mathf.Min(yPos + Chunk.Size, height)));
                chunks[r, c] = newChunk;
            }
        }
        return chunks;
    }
    
    // This function checks to see which chunk this coordinate belongs to
    // and return it.
    private Chunk GetChunkByCoordinates(int x, int y)
    {
        int chunkX = x / Chunk.Size;
        int chunkY = y / Chunk.Size;
        return Chunks[chunkY, chunkX];
    }

    public void ResetLists(bool loadCurrentLevel = true)
    {
        width = NewWorldGen.Instance.GetWidth() + Chunk.Size;
        height = NewWorldGen.Instance.GetHeight() + Chunk.Size;
        listWidth = (width - Chunk.Size) + 1;
        listHeight = (height - Chunk.Size) + 1;
        if (delayedObjectDespawns)
        {
            for (int i = 0; i < ParticlesList.GetLength(0); i++)
            {
                for (int j = 0; j < ParticlesList.GetLength(1); j++)
                {
                    if (ParticlesList[i, j] == null) continue;
                    ObjectPoolManager.DespawnGameObject(ParticlesList[i, j].GameObject);
                }
            }
        }
        delayedObjectDespawns = true;
        ObjectPoolManager.EmptyPool();

        Chunks = GenerateChunks();
        ParticlesList = new Particle[listHeight, listWidth];
        SpoutList = new List<Spout>();
        BucketList = new List<Bucket>();
        NoDrawZone = new bool[listHeight, listWidth];
        NoDrawZoneGameObjectMap = new GameObject[listHeight, listWidth];

        DestroyAllSceneObjectsByName("Particles");
        DestroyAllSceneObjectsByName("Chunks");
        DestroyAllSceneObjectsByName("NoDrawZones");
        Transform parent = new GameObject().transform;
        parent.name = "Particles";
        this.parent = parent;

        Transform chunkParent = new GameObject().transform;
        chunkParent.name = "Chunks";
        this.chunkParent = chunkParent;

        Transform noDrawParent = new GameObject().transform;
        noDrawParent.name = "NoDrawZones";
        this.noDrawZoneParent = noDrawParent;

        if (levelEditorMode)
        {
            LevelEditor.Instance.ResetLevelEditor();
        }

        if (loadCurrentLevel && ((game && !levelEditorMode) || menuSimulationMode)) levelManager.InitiateCurrentLevel(this);
    }

    private void DestroyAllSceneObjectsByName(string objectName)
    {
        GameObject[] allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>(true);
        for (int i = 0; i < allObjects.Length; i++)
        {
            if (allObjects[i] == null) continue;
            if (allObjects[i].name != objectName) continue;
            UnityEngine.Object.Destroy(allObjects[i]);
        }
    }
    public void StepAll()
    {
        for (int y = 0; y < ParticlesList.GetLength(0); y++)
        {
            for (int x = 0; x < ParticlesList.GetLength(1); x++)
            {
                Particle aParticle = ParticlesList[y, x];
                if (aParticle != null)
                {
                    if (aParticle.hasSteppedThisFrame) continue;
                    aParticle.Step(this);
                    aParticle.SetHasSteppedThisFrame(true);
                }
            }
        }
        ResetParticleFrameSteps();
        if (drawChunks) DrawChunks();
    }

    // This function spawns a certain type of particle at the location
    // of a spout for all spouts on the level.
    public void ExecuteSpouts(float spoutElapsedTime)
    {
        foreach(Spout spout in SpoutList)
        {
            spout.Execute(this, spoutElapsedTime);
        }
    }
    public void ResetChunks()
    {
        for (int r = 0; r < Chunks.GetLength(0); r++)
        {
            for (int c = 0; c < Chunks.GetLength(1); c++)
            {
                Chunk chunk = Chunks[r, c];
                chunk.ProcessChunkAndReset();
            }
        }
        if (drawChunks) DeleteChunkDrawings();
    }
    public void AddCoordinateToNoDrawZone(int x, int y)
    {
        if (!InBounds(x, y)) return;
        if (NoDrawZone[y, x] == true) return;
        GameObject obj = ObjectPoolManager.Instantiate(noDrawZonePrefab, new Vector2(x, y), Quaternion.identity, noDrawZoneParent);
        NoDrawZoneGameObjectMap[y, x] = obj;
        obj.name = $"NoDrawZone: ({x} , {y}";
        NoDrawZone[y, x] = true;
    }
    public void TryRemoveNoDrawZone(int x, int y)
    {
        if (IsCoordinateInBoundsOfANoDrawZone(x, y))
        {
            NoDrawZone[y, x] = false;
            ObjectPoolManager.Destroy(NoDrawZoneGameObjectMap[y, x]);
        }
    }
    public void CreateSpout(int x, int y, ParticleType particleType, int velocityX = -1, int velocityY = -1, int spawnRate = 1, float delay = 0f, float duration = -1f)
    {
        bool shouldShowSpoutPopup = game && !levelEditorMode && !menuSimulationMode;
        if (shouldShowSpoutPopup && PopupImageController.Instance != null)
        {
            PopupImageController.Instance.SpawnTrackedPopupAtPoint(particleType, x, y);
        }
        SpoutList.Add(new Spout(x, y, particleType, velocityX, velocityY, spawnRate, delay, duration));
    }
    public void CreateBucket(Bucket bucket)
    {
        BucketList.Add(bucket);
        bucket.SpawnBucket(this);
    }

    // This function draws a line of your currently selected partcle
    // from one point to another
    public void IterateBetweenTwoPointsAndDrawSelected(int x, int y, int desiredX, int desiredY, ParticleType selectedType, bool noDrawZone = false, bool deleting = false)
    {
        int diffX = x - desiredX;
        int diffY = y - desiredY;

        int xModifier = diffX < 0 ? 1 : -1;
        int yModifier = diffY < 0 ? 1 : -1;
        bool xDiffIsLarger = Math.Abs(diffX) > Math.Abs(diffY);

        // If you picture a right angle triangle, the longest side would be 
        // the longest of the two sides adjacent to the right angle,
        // same with the shortest side and the gradient would be the 
        // gradient of the hypotenuse. 
        int longestSideXorY = Math.Max(Math.Abs(diffX), Math.Abs(diffY));
        int shortestSideXorY = Math.Min(Math.Abs(diffX), Math.Abs(diffY));
        float gradient = (longestSideXorY == 0 || shortestSideXorY == 0) ? 0 : ((float)(shortestSideXorY + 1) / (longestSideXorY + 1));

        int shorterSideIncrease;

        // We iterate over the longest side and increment the shorter
        // side increase when the gradient goes past the next integer.
        for (int i = 1; i <= longestSideXorY; i++)
        {
            shorterSideIncrease = (int)Math.Floor(i * gradient);
            int xIncrease;
            int yIncrease;

            if (xDiffIsLarger)
            {
                xIncrease = i;
                yIncrease = shorterSideIncrease;
            }
            else
            {
                yIncrease = i;
                xIncrease = shorterSideIncrease;
            }
            int newY = y + (yIncrease * yModifier);
            int newX = x + (xIncrease * xModifier);
            if (game)
            {
                foreach (Bucket bucket in GetAllBuckets())
                {
                    if (bucket.IsInBoundsOfBucket(newX, newY))
                    {
                        return;
                    }
                }
            }
            Particle neighbor = GetParticleAt(newX, newY);
            if (neighbor == null) return;
            if (!noDrawZone && !deleting)
            {
                if (neighbor is not EmptySpace) continue;
            }
            CellularAutomaton.Instance.DrawSelectedParticle(NewWorldGen.Instance.GetSelectedPixel(), newX, newY, noDrawZone, deleting);
        }
    }

    // This functions finds which chunk this coordinate belongs to
    // and sets it to active next frame.
    public void ReportActivityToChunk(int x, int y)
    {
        if (!InBounds(x, y)) return;
        if (x % Chunk.Size == 0)
        {
            Chunk chunk = GetChunkByCoordinates(x - 1, y);
            if (chunk != null) chunk.SetShouldStepNextFrame(true);
        }
        if (x % Chunk.Size == Chunk.Size - 1)
        {
            Chunk chunk = GetChunkByCoordinates(x + 1, y);
            if (chunk != null) chunk.SetShouldStepNextFrame(true);
        }
        if (y % Chunk.Size == 0)
        {
            Chunk chunk = GetChunkByCoordinates(x, y - 1);
            if (chunk != null) chunk.SetShouldStepNextFrame(true);
        }
        if (y % Chunk.Size == Chunk.Size - 1)
        {
            Chunk chunk = GetChunkByCoordinates(x, y + 1);
            if (chunk != null) chunk.SetShouldStepNextFrame(true);
        }
        GetChunkByCoordinates(x, y).SetShouldStepNextFrame(true);
    }
    public void MoveParticle(int x, int y, int newX, int newY)
    {
        if (!InBounds(x, y) || !InBounds(newX, newY)) return;
        if (GetParticleAt(x, y) is EmptySpace || GetParticleAt(newX, newY) is not EmptySpace) return;
        ParticlesList[newY, newX] = ParticlesList[y, x];
        Particle particle = GetParticleAt(newX, newY);
        particle.GameObject.transform.position = new Vector2(newX, newY);
        particle.SetPositionX(newX);
        particle.SetPositionY(newY);
        //if (useChunks) ReportActivityToChunk(x, y);
        ParticlesList[y, x] = null;
    }
    public void DeleteParticle(int x, int y)
    {
        if (GetParticleAt(x, y) is not EmptySpace && GetParticleAt(x, y) != null)
        {
            ObjectPoolManager.DespawnGameObject(GetParticleAt(x, y).GameObject);
            ParticlesList[y, x] = null;
            ReportActivityToChunk(x, y);
        }
    }
    
    // This functions checks to see if all level criteria are met
    // (currently just if all buckets are filled) and increments 
    // the level and initiates it.
    public bool AllLevelCriteriaMet()
    {
        if (levelManager.GetHasReachedFinalLevel())
        {
            // Final level reached, display fancy text or something
            PopupImageController.Instance.DeleteAllPopUps();
            SceneManager.LoadScene("main menu");
            return false;
        }
        if (CheckIfAllBucketsAreFilled() /* && other criteria */)
        {
            levelManager.IncrementLevel();
            return true;
        }
        return false;
    }
    public bool IsCoordinateInBoundsOfANoDrawZone(int x, int y)
    {
        if (!InBounds(x, y)) return false;
        return NoDrawZone[y, x];
    }
    public bool ShouldParticleInChunkStep(Particle particle)
    {
        return GetChunkByCoordinates(particle.GetPositionX(), particle.GetPositionY()).ShouldStep;
    }
    public bool[,] GetNoDrawZone()
    {
        return NoDrawZone;
    }
    public Particle GetParticleAt(int x, int y)
    {
        if (!InBounds(x, y)) return null;
        if (ParticlesList[y, x] != null) return ParticlesList[y, x];
        return EmptySpace.emptySpace;
    }
    public Particle SpawnParticleByType(ParticleType type, int x, int y)
    {
        switch (type)
        {
            case ParticleType.SAND:
                return new Sand(x, y);
            case ParticleType.STONE:
                return new Stone(x, y);
            case ParticleType.VOID:
                return new VOID(x, y);
            case ParticleType.DIRT:
                return new Dirt(x, y);
            case ParticleType.WATER:
                return new Water(x, y);
            case ParticleType.STEAM:
                return new Steam(x, y);
            case ParticleType.SPARK:
                return new Spark(x, y);
            case ParticleType.SMOKE:
                return new Smoke(x, y);
            case ParticleType.COAL:
                return new Coal(x, y);
            case ParticleType.EMBER:
                return new Ember(x, y);
            case ParticleType.ETERNALEMBER:
                return new EternalEmber(x, y);
            case ParticleType.ACID:
                return new Acid(x, y);
            case ParticleType.FLAMMABLEGAS:
                return new FlammableGas(x, y);
            case ParticleType.OIL:
                return new Oil(x, y);
            case ParticleType.WOOD:
                return new Wood(x, y);
            case ParticleType.SAWDUST:
                return new Sawdust(x, y);
        }
        return null;
    }
    public Particle SpawnNewParticle(int x, int y, Particle particle, bool isBorder = false)
    {
        if (GetParticleAt(x, y) is not EmptySpace && !isBorder) return null;
        if (!isBorder && !InBounds(x, y)) return null;
        GameObject obj = ObjectPoolManager.SpawnGameObject(pixelPrefab, new Vector2(x, y), Quaternion.identity, parent);
        particle.SetGameObject(obj);
        particle.SetSpriteRenderer(particle.GameObject.GetComponent<SpriteRenderer>());
        particle.SpriteRenderer.color = particle.Color;
        ParticlesList[y, x] = particle;
        ReportActivityToChunk(x, y);
        return particle;
    }
    public List<Spout> GetAllSpouts()
    {
        return SpoutList;
    }
    public List<Bucket> GetAllBuckets()
    {
        return BucketList;
    }
    public GameObject GetPixelPrefab()
    {
        return pixelPrefab;
    }
    public GameObject GetPreviewPixelPrefab()
    {
        return previewPixelPrefab;
    }
    public bool InBounds(int x, int y)
    {
        return x >= 0 && y >= 0 && x < listWidth && y < listHeight;
    }
}
