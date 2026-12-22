using System.Collections.Generic;
using UnityEngine;
using System;
using System.IO;
using System.Globalization;
using System.Text;

public class NewLevelManager
{
    public static NewLevelManager Instance;


    private int CurrentLevel = 1;
    private string NEALevelPath = Application.streamingAssetsPath + "/NEA Levels/";

    private bool menuSimMode = false;
    private bool hasReachedFinalLevel = false;


    public NewLevelManager(int level, bool menuSimMode = false)
    {
        // By assigning this instance of the class as soon as
        // it is created, external scripts can access non-static
        // properties of this class using NewLevelManager.Instance.
        Instance = this;

        CurrentLevel = level;
        this.menuSimMode = menuSimMode;
    }

    public int GetCurrentLevel()
    {
        return CurrentLevel;
    }

    public void InitiateCurrentLevel(CellSpace cellSpace)
    {
        NewWorldGen.Instance.SetAllowedDrawParticles(new List<ParticleType> { ParticleType.STONE });
        bool hasParsedWorldWidth = false;
        bool hasParsedWorldHeight = false;
        int maxReferencedX = 0;
        int maxReferencedY = 0;

        ParticleType[,] particles = new ParticleType[NewWorldGen.Instance.GetHeight(), NewWorldGen.Instance.GetWidth()];
        bool[,] noDrawZone = new bool[NewWorldGen.Instance.GetHeight(), NewWorldGen.Instance.GetWidth()];
        List<Spout> spouts = new List<Spout>();
        List<Bucket> buckets = new List<Bucket>();
        List<LevelTextData> levelTexts = new List<LevelTextData>();

        string currentLevelPath = NEALevelPath + $"Level{CurrentLevel}.txt";
        if (menuSimMode)
        {
            currentLevelPath = NEALevelPath + $"LiquidMenuLevel.txt";
        }

        // If the level we are trying to load does not exsist, it must mean
        // that we are on the final level.
        if (!File.Exists(currentLevelPath))
        {
            hasReachedFinalLevel = true;
            return;
        }

        StreamReader reader = new StreamReader(currentLevelPath);

        string line;
        string currentTagline = "";
        // We loop our StreamReader for as long as we have not reached the
        // final line in our text file.
        while ((line = reader.ReadLine()) != null)
        {
            line = line.Trim();
            if (string.IsNullOrWhiteSpace(line)) continue;

            // Here we check for the tag lines in the text file which
            // tell us what the data that has been stored means.
            if (line == "LevelSettings")
            {
                currentTagline = "LevelSettings";
                continue;
            }
            if (line == "Particles")
            {
                currentTagline = "Particles";
                continue;
            }
            if (line == "NoDrawZones")
            {
                currentTagline = "NoDrawZones";
                continue;
            }
            if (line == "Spouts")
            {
                currentTagline = "Spouts";
                continue;
            }
            if (line == "Buckets")
            {
                currentTagline = "Buckets";
                continue;
            }
            if (line == "LevelTexts")
            {
                currentTagline = "LevelTexts";
                continue;
            }
            switch (currentTagline)
            {
                case "LevelSettings":
                    if (line == "EndLevelSettings")
                    {
                        continue;
                    }
                    string[] settingParts = line.Split(new char[] { ',' }, 2);
                    if (settingParts.Length < 2) break;
                    string settingKey = settingParts[0].Trim();
                    string settingValue = settingParts[1].Trim();
                    switch (settingKey)
                    {
                        case "WorldWidth":
                            int worldWidth = Convert.ToInt32(settingValue);
                            NewWorldGen.Instance.SetWorldWidth(worldWidth);
                            particles = new ParticleType[NewWorldGen.Instance.GetHeight(), worldWidth];
                            noDrawZone = new bool[NewWorldGen.Instance.GetHeight(), worldWidth];
                            hasParsedWorldWidth = true;
                            break;
                        case "WorldHeight":
                            int worldHeight = Convert.ToInt32(settingValue);
                            NewWorldGen.Instance.SetWorldHeight(worldHeight);
                            particles = new ParticleType[worldHeight, NewWorldGen.Instance.GetWidth()];
                            noDrawZone = new bool[worldHeight, NewWorldGen.Instance.GetWidth()];
                            hasParsedWorldHeight = true;
                            break;
                        case "SpoutDelay":
                            float spoutDelay = float.Parse(settingValue, NumberStyles.Float, CultureInfo.InvariantCulture);
                            CellularAutomaton.Instance.SetSpoutDelay(spoutDelay);
                            break;
                        case "SpoutDuration":
                            float spoutDuration = float.Parse(settingValue, NumberStyles.Float, CultureInfo.InvariantCulture);
                            CellularAutomaton.Instance.SetSpoutDuration(spoutDuration);
                            break;
                        case "AllowedDrawParticles":
                            NewWorldGen.Instance.SetAllowedDrawParticles(NewWorldGen.ParseParticleTypeList(settingValue));
                            break;
                    }
                    break;
                case "Particles":
                    if (line == "EndParticles")
                    {
                        continue;
                    }
                    // We split our particle data into a list of strings.
                    // The first and second items in this array tell us the
                    // coordinates of the particle and the third item tells us
                    // the type of particle it is.
                    string[] particleValues = line.Split(new char[] { ',' });
                    int x = Convert.ToInt32(particleValues[0]);
                    int y = Convert.ToInt32(particleValues[1]);
                    if (CellularAutomaton.Instance.IsMenuSimulationMode())
                    {
                        if (y == 0) break;
                    }
                    else if (x == 0 || y == 0) break;
                    ParticleType type = (ParticleType)Enum.Parse(typeof(ParticleType), particleValues[2]);
                    particles[y, x] = type;
                    if (x > maxReferencedX) maxReferencedX = x;
                    if (y > maxReferencedY) maxReferencedY = y;
                    break;
                case "NoDrawZones":
                    if (line == "EndNoDrawZones")
                    {
                        continue;
                    }
                    // We split our no draw zone data into a list of strings.
                    // The first and second items in this array tell us the
                    // coordinates of the no draw zone.
                    string[] XandY = line.Split(new char[] { ',' });
                    int noDrawX = Convert.ToInt32(XandY[0]);
                    int noDrawY = Convert.ToInt32(XandY[1]);
                    noDrawZone[noDrawY, noDrawX] = true;
                    if (noDrawX > maxReferencedX) maxReferencedX = noDrawX;
                    if (noDrawY > maxReferencedY) maxReferencedY = noDrawY;
                    break;
                case "Spouts":
                    if (line == "EndSpouts")
                    {
                        continue;
                    }
                    // We split our spout data into a list of strings.
                    // The first and second items in this array tell us the
                    // coordinates of the spout and the third item tells us
                    // the type of particle the spout will produce.
                    // Extended format also supports: SpawnRate, Delay, Duration, VelocityX, VelocityY
                    string[] spoutValues = line.Split(new char[] { ',' });
                    int spoutX = Convert.ToInt32(spoutValues[0]);
                    int spoutY = Convert.ToInt32(spoutValues[1]);
                    ParticleType spoutType = (ParticleType)Enum.Parse(typeof(ParticleType), spoutValues[2]);
                    int sSpawnRate = 1;
                    float sDelay = 0f;
                    float sDuration = -1f;
                    int sVelX = -1;
                    int sVelY = -1;
                    if (spoutValues.Length > 3) sSpawnRate = Convert.ToInt32(spoutValues[3]);
                    if (spoutValues.Length > 4) sDelay = float.Parse(spoutValues[4], NumberStyles.Float, CultureInfo.InvariantCulture);
                    if (spoutValues.Length > 5) sDuration = float.Parse(spoutValues[5], NumberStyles.Float, CultureInfo.InvariantCulture);
                    if (spoutValues.Length > 6) sVelX = Convert.ToInt32(spoutValues[6]);
                    if (spoutValues.Length > 7) sVelY = Convert.ToInt32(spoutValues[7]);
                    spouts.Add(new Spout(spoutX, spoutY, spoutType, sVelX, sVelY, sSpawnRate, sDelay, sDuration));
                    if (spoutX > maxReferencedX) maxReferencedX = spoutX;
                    if (spoutY > maxReferencedY) maxReferencedY = spoutY;
                    break;
                case "Buckets":
                    if (line == "EndBuckets")
                    {
                        continue;
                    }
                    // We split our bucket data into a list of strings.
                    // The first and second items in this array tell us the
                    // coordinates of the bottom left position of the bucket.
                    // The thrid and fourth items tell us the coordinates of the
                    // top right position of the bucket. And the final item tells
                    // us the type of particle the bucket requires to be filled with.
                    string[] bucketValues = line.Split(new char[] { ',' });
                    int botLeftX = Convert.ToInt32(bucketValues[0]);
                    int botLeftY = Convert.ToInt32(bucketValues[1]);
                    int topRightX = Convert.ToInt32(bucketValues[2]);
                    int topRightY = Convert.ToInt32(bucketValues[3]);
                    ParticleType bucketType = (ParticleType)Enum.Parse(typeof(ParticleType), bucketValues[4]);
                    buckets.Add(new Bucket((botLeftX, botLeftY), (topRightX, topRightY), bucketType));
                    if (topRightX > maxReferencedX) maxReferencedX = topRightX;
                    if (topRightY > maxReferencedY) maxReferencedY = topRightY;
                    break;
                case "LevelTexts":
                    if (line == "EndLevelTexts")
                    {
                        continue;
                    }
                    if (LevelTextData.TryParse(line, out LevelTextData levelTextData))
                    {
                        levelTexts.Add(levelTextData);
                        int halfTextWidth = levelTextData.Width / 2;
                        int halfTextHeight = levelTextData.Height / 2;
                        int maxTextX = levelTextData.PositionX + halfTextWidth;
                        int maxTextY = levelTextData.PositionY + halfTextHeight;
                        if (maxTextX > maxReferencedX) maxReferencedX = maxTextX;
                        if (maxTextY > maxReferencedY) maxReferencedY = maxTextY;
                    }
                    break;
            }
        }

        reader.Close();

        // Backward compatibility: infer world size from content if the level file did not
        // include explicit world size settings (or they failed to parse).
        if (!hasParsedWorldWidth)
        {
            int inferredWidth = Math.Max(50, maxReferencedX + 1);
            NewWorldGen.Instance.SetWorldWidth(inferredWidth);
        }
        if (!hasParsedWorldHeight)
        {
            int inferredHeight = Math.Max(50, maxReferencedY + 1);
            NewWorldGen.Instance.SetWorldHeight(inferredHeight);
        }

        // Apply the parsed world size to the live simulation grid before spawning level objects.
        // Use non-loading reset to avoid recursively calling this method again.
        cellSpace.ResetLists(false);

        if (CellularAutomaton.Instance.IsPlayingGame() && !CellularAutomaton.Instance.IsMenuSimulationMode())
        {
            CellularAutomaton.Instance.CenterCameraOnCurrentWorld();
        }


        // Initiate particles
        for (int y = 0; y < NewWorldGen.Instance.GetHeight(); y++)
        {
            for (int x = 0; x < NewWorldGen.Instance.GetWidth(); x++)
            {
                if (particles[y, x] == ParticleType.NULL) continue;
                Particle particle = cellSpace.GetParticleAt(x, y);
                if (particle == null) continue;
                if (particle is not EmptySpace)
                {
                    cellSpace.DeleteParticle(x, y);
                }
                if (CellularAutomaton.Instance.IsPlayingGame())
                {
                    switch (particles[y, x])
                    {
                        case ParticleType.ETERNALEMBER:
                            PlayerPrefs.SetInt("UnlockedFire", 1);
                            break;
                        case ParticleType.ACID:
                            PlayerPrefs.SetInt("UnlockedWood", 1);
                            break;
                        case ParticleType.WOOD:
                            PlayerPrefs.SetInt("UnlockedWood", 1);
                            break;
                    }
                }
                cellSpace.SpawnParticleByType(particles[y, x], x, y);
            }
        }

        // Initiate no draw zones
        for (int y = 0; y < NewWorldGen.Instance.GetHeight(); y++)
        {
            for (int x = 0; x < NewWorldGen.Instance.GetWidth(); x++)
            {
                if (noDrawZone[y, x] == true)
                {
                    cellSpace.AddCoordinateToNoDrawZone(x, y);
                }
            }
        }

        // Initiate spouts
        foreach (Spout spout in spouts)
        {
            if (CellularAutomaton.Instance.IsPlayingGame())
            {
                switch (spout.ParticleType)
                {
                    case ParticleType.SAND:
                        PlayerPrefs.SetInt("UnlockedSand", 1);
                        break;
                    case ParticleType.ACID:
                        PlayerPrefs.SetInt("UnlockedAcid", 1);
                        break;
                    case ParticleType.WATER:
                        PlayerPrefs.SetInt("UnlockedWater", 1);
                        break;
                    case ParticleType.OIL:
                        PlayerPrefs.SetInt("UnlockedOil", 1);
                        break;
                    case ParticleType.COAL:
                        PlayerPrefs.SetInt("UnlockedCoal", 1);
                        break;
                }
            }
            cellSpace.CreateSpout(spout.PositionX, spout.PositionY, spout.ParticleType, spout.VelocityX, spout.VelocityY, spout.SpawnRate, spout.Delay, spout.Duration);
        }

        // Initiate buckets
        foreach (Bucket bucket in buckets)
        {
            cellSpace.CreateBucket(bucket);
        }

        if (CellularAutomaton.Instance.IsPlayingGame() && !CellularAutomaton.Instance.IsMenuSimulationMode())
        {
            CellularAutomaton.Instance.RebuildDrawRosterUI();
            CellularAutomaton.Instance.SpawnLevelTexts(levelTexts);
        }
    }
    
    // When we increment a level, we store that level to the user's
    // save area. This can then be read to figure out what level the
    // game should load when the user clicks 'Continue Game'.
    public void IncrementLevel()
    {
        CurrentLevel++;
        PlayerPrefs.SetInt("CurrentLevel", CurrentLevel);
    }

    public bool GetHasReachedFinalLevel()
    {
        return hasReachedFinalLevel;
    }
}

public class LevelTextData
{
    public int PositionX { get; private set; }
    public int PositionY { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public float DurationSeconds { get; private set; }
    public string Message { get; private set; }

    public LevelTextData(int positionX, int positionY, int width, int height, float durationSeconds, string message)
    {
        PositionX = positionX;
        PositionY = positionY;
        Width = Math.Max(1, width);
        Height = Math.Max(1, height);
        DurationSeconds = Mathf.Max(0f, durationSeconds);
        Message = message ?? string.Empty;
    }

    public string ToLevelFileLine()
    {
        string encodedMessage = Convert.ToBase64String(Encoding.UTF8.GetBytes(Message));
        return $"{PositionX},{PositionY},{Width},{Height},{DurationSeconds.ToString(CultureInfo.InvariantCulture)},{encodedMessage}";
    }

    public static bool TryParse(string line, out LevelTextData levelTextData)
    {
        levelTextData = null;
        if (string.IsNullOrWhiteSpace(line)) return false;

        string[] values = line.Split(new char[] { ',' });
        if (values.Length < 6) return false;
        if (!int.TryParse(values[0], out int positionX)) return false;
        if (!int.TryParse(values[1], out int positionY)) return false;
        if (!int.TryParse(values[2], out int width)) return false;
        if (!int.TryParse(values[3], out int height)) return false;
        if (!float.TryParse(values[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float durationSeconds)) return false;

        try
        {
            string message = Encoding.UTF8.GetString(Convert.FromBase64String(values[5]));
            levelTextData = new LevelTextData(positionX, positionY, width, height, durationSeconds, message);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
