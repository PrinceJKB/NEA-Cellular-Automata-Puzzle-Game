using System;
using System.Collections.Generic;
using UnityEngine;

public class NewWorldGen : MonoBehaviour
{
    public static NewWorldGen Instance;


    [SerializeField] private int Width;
    [SerializeField] private int Height;

    private ParticleType selectedPixel = ParticleType.STONE;
    private List<ParticleType> allowedDrawParticles = new List<ParticleType> { ParticleType.STONE };

    CellSpace cellSpace;


    private void Awake()
    {
        // By assigning this instance of the class as soon as
        // it is created, external scripts can access non-static
        // properties of this class using NewWorldGen.Instance.
        Instance = this;
    }

    // This function creates the stone border of each level.
    private void CreateWorldOutline()
    {
        for (int x = 0; x <= Width; x++)
        {
            for (int y = 0; y <= Height; y++)
            {
                if (x == 0 || y == 0 || x == Width || y == Height)
                {
                    cellSpace.SpawnNewParticle(x, y, new Stone(x, y), true);
                }
            }
        }
    }


    public void SetCellSpace()
    {
        cellSpace = CellSpace.Instance;
    }
    public void CreateTestingArea()
    {        
        if (CellularAutomaton.Instance.IsMenuSimulationMode())
        {
            return;
        }
        CreateWorldOutline();
    }

    public int GetHeight()
    {
        return Height;
    }
    public int GetWidth()
    { 
        return Width;
    }
    public ParticleType GetSelectedPixel()
    {
        return selectedPixel;
    }
    public IReadOnlyList<ParticleType> GetAllowedDrawParticles()
    {
        return allowedDrawParticles;
    }
    public bool IsParticleAllowedForDrawing(ParticleType particleType)
    {
        return allowedDrawParticles.Contains(particleType);
    }

    public void SetSelectedParticle(string type)
    {
        if (!Enum.TryParse(type, true, out ParticleType parsedType))
        {
            return;
        }
        SetSelectedParticle(parsedType);
    }
    public void SetSelectedParticle(ParticleType particleType)
    {
        CellularAutomaton cellularAutomaton = CellularAutomaton.Instance;
        bool lockToLevelRoster = cellularAutomaton != null &&
                                 cellularAutomaton.IsPlayingGame() &&
                                 !cellularAutomaton.IsLevelEditorMode();
        if (lockToLevelRoster && !IsParticleAllowedForDrawing(particleType))
        {
            return;
        }
        selectedPixel = particleType;
        if (cellularAutomaton != null && cellularAutomaton.IsLevelEditorMode())
        {
            LevelEditor.Instance.ChangeCurrentlySelectedImage();
        }
        if (cellularAutomaton != null && !cellularAutomaton.IsLevelEditorMode())
        {
            cellularAutomaton.RebuildDrawRosterUI();
        }
    }
    public void SetAllowedDrawParticles(IEnumerable<ParticleType> particles)
    {
        allowedDrawParticles.Clear();
        if (particles != null)
        {
            foreach (ParticleType particleType in particles)
            {
                if (particleType == ParticleType.NULL) continue;
                if (!ParticleColors.HasColor(particleType)) continue;
                if (allowedDrawParticles.Contains(particleType)) continue;
                allowedDrawParticles.Add(particleType);
            }
        }
        if (allowedDrawParticles.Count == 0)
        {
            allowedDrawParticles.Add(ParticleType.STONE);
        }
        if (!allowedDrawParticles.Contains(selectedPixel))
        {
            selectedPixel = allowedDrawParticles[0];
        }
    }

    public static List<ParticleType> ParseParticleTypeList(string serializedParticleList)
    {
        List<ParticleType> parsedParticleTypes = new List<ParticleType>();
        if (string.IsNullOrWhiteSpace(serializedParticleList))
        {
            parsedParticleTypes.Add(ParticleType.STONE);
            return parsedParticleTypes;
        }

        string[] tokens = serializedParticleList.Split(new char[] { ',', ';', '|', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < tokens.Length; i++)
        {
            if (!Enum.TryParse(tokens[i], true, out ParticleType parsedType)) continue;
            if (parsedType == ParticleType.NULL) continue;
            if (!ParticleColors.HasColor(parsedType)) continue;
            if (parsedParticleTypes.Contains(parsedType)) continue;
            parsedParticleTypes.Add(parsedType);
        }
        if (parsedParticleTypes.Count == 0)
        {
            parsedParticleTypes.Add(ParticleType.STONE);
        }
        return parsedParticleTypes;
    }

    public static string SerializeParticleTypeList(IEnumerable<ParticleType> particles)
    {
        List<string> particleNames = new List<string>();
        if (particles != null)
        {
            foreach (ParticleType particleType in particles)
            {
                if (particleType == ParticleType.NULL) continue;
                if (particleNames.Contains(particleType.ToString())) continue;
                particleNames.Add(particleType.ToString());
            }
        }
        if (particleNames.Count == 0)
        {
            particleNames.Add(ParticleType.STONE.ToString());
        }
        return string.Join(";", particleNames);
    }

    /// <summary>
    /// Only use this function when loading from the main menu.
    /// </summary>
    /// <param name="width"></param>
    public void SetWorldWidth(int width)
    {
        Width = width;
    }
    /// <summary>
    /// Only use this function when loading from the main menu.
    /// </summary>
    /// <param name="height"></param>
    public void SetWorldHeight(int height)
    {
        Height = height;
    }
}

#region OLD FUNCTIONS
/*    public void GenerateNoise(int Xstart, int Xend, int Ystart, int Yend, float WallProb = 0.472f)
    {
        //int count = 0;

        for (int x = Xstart; x < Xend; x++)
        {
            for (int y = Ystart; y < Yend; y++)
            {
                if (UnityEngine.Random.value >= WallProb) continue;

                //Debug.Log($"Iteration: {count} X: {x} Y: {y} newX: {worldX} newY: {worldY}");
                cellSpace.SpawnParticleByType(ParticleType.STONE, x, y);
                //count++;
            }
        }
    }*/
/*    private void Automaton(int Xstart, int Ystart, int Xend, int Yend, int refinementFactor = 6)
    {
        for (int i = 0; i < refinementFactor; i++)
        {
            for (int x = Xstart; x < Xend; x++)
            {
                for (int y = Ystart; y < Yend; y++)
                {
                    int liveCount = 0;

                    for (int c = -1; c <= 1; c++)
                    {
                        for (int r = -1; r <= 1; r++)
                        {
                            // This is the actual particle it self, so we wont inlude it in our calculations
                            if (c == 0 && r == 0) continue;

                            int XandR = x + r;
                            int YandC = y + c;

                            if (cellSpace.GetParticleAt(XandR, YandC) is not EmptySpace)
                            {
                                liveCount++;
                            }
                        }
                    }

                    if (cellSpace.GetParticleAt(x, y) is not EmptySpace && liveCount < 4)
                    {
                        cellSpace.DeleteParticle(x, y);
                    }
                    // if a passage has 5 or more wall neighbors, then it becomes a wall
                    else if (cellSpace.GetParticleAt(x, y) is EmptySpace && liveCount >= 5)
                    {
                        cellSpace.SpawnParticleByType(ParticleType.STONE, x, y);
                    }
                    // otherwise no changes
                }
            }
        }
    }*/
#endregion
