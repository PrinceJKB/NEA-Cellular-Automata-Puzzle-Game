using System.Collections.Generic;
using UnityEngine;
using static ParticleType;


// This enum is a list of all particles that exsist.
public enum ParticleType
{
    NULL,
    SAND,
    WATER,
    STONE,
    VOID,
    DIRT,
    STEAM,
    SPARK,
    SMOKE,
    COAL,
    EMBER,
    ETERNALEMBER,
    ACID,
    FLAMMABLEGAS,
    OIL,
    WOOD,
    SAWDUST
}
public static class ParticleColors
{
    private static Dictionary<ParticleType, List<Color32>> ParticleColorMap = new Dictionary<ParticleType, List<Color32>>();

    // I cannot simply have a base color for each particle and alter it's r, g and b values
    // as some of the color's for the same particle are completely 
    // different and less/more common than others.

    // Powder Solids
    private static Color32 SAND_1 = new Color32(190, 172, 119, 255);
    private static Color32 SAND_2 = new Color32(196, 189, 162, 255);
    private static Color32 SAND_3 = new Color32(179, 151, 60, 255);
    private static Color32 SAND_4 = new Color32(181, 157, 80, 255);

    private static Color32 DIRT_1 = new Color32(92, 64, 51, 255);
    private static Color32 DIRT_2 = new Color32(72, 60, 50, 255);
    private static Color32 DIRT_3 = new Color32(36, 36, 28, 255);
    private static Color32 DIRT_4 = new Color32(40, 36, 40, 255);

    private static Color32 COAL_1 = new Color32(52, 52, 52, 255);
    private static Color32 COAL_2 = new Color32(44, 44, 44, 255);
    private static Color32 COAL_3 = new Color32(36, 36, 36, 255);
    private static Color32 COAL_4 = new Color32(40, 36, 48, 255);

    private static Color32 SAWDUST_1 = new Color32(194, 151, 115, 255);
    private static Color32 SAWDUST_2 = new Color32(156, 104, 64, 255);
    private static Color32 SAWDUST_3 = new Color32(243, 227, 209, 255);
    private static Color32 SAWDUST_4 = new Color32(214, 173, 140, 255);

    private static Color32 EMBER_1 = new Color32(252, 92, 4, 160);

    // Immovable Solids
    private static Color32 STONE_1 = new Color32(50, 50, 50, 255);
    private static Color32 VOID_1 = new Color32(8, 8, 8, 255);
    //private static Color32 STONE_2 = new Color32(70, 70, 70, 255);
    //private static Color32 STONE_3 = new Color32(40, 40, 40, 255);

    private static Color32 WOOD_1 = new Color32(68, 60, 36, 255);
    private static Color32 WOOD_2 = new Color32(84, 76, 52, 255);
    private static Color32 WOOD_3 = new Color32(55, 47, 28, 255);

    // Liquids
    private static Color32 WATER_1 = new Color32(56, 100, 92, 100);

    private static Color32 ACID_1 = new Color32(0, 255, 60, 100);

    private static Color32 OIL_1 = new Color32(61, 55, 40, 100);

    // Gasses
    private static Color32 SMOKE_1 = new Color32(49, 49, 49, 59);
    private static Color32 SMOKE_2 = new Color32(49, 49, 49, 59);
    private static Color32 SMOKE_3 = new Color32(49, 49, 49, 59);
    private static Color32 SMOKE_4 = new Color32(61, 61, 61, 90);

    private static Color32 SPARK_1 = new Color32(252, 92, 4, 160);

    private static Color32 STEAM_1 = new Color32(97, 97, 125, 63);
    private static Color32 STEAM_2 = new Color32(97, 97, 125, 63);
    private static Color32 STEAM_3 = new Color32(97, 97, 125, 63);
    private static Color32 STEAM_4 = new Color32(71, 71, 98, 47);

    private static Color32 FLAMMABLEGAS_1 = new Color32(53, 125, 36, 120);
    private static Color32 FLAMMABLEGAS_2 = new Color32(53, 125, 36, 120);
    private static Color32 FLAMMABLEGAS_3 = new Color32(53, 125, 36, 120);
    private static Color32 FLAMMABLEGAS_4 = new Color32(53, 125, 36, 160);

    public static void UnInitializeColors()
    {
        ParticleColorMap.Clear();
    }

    public static void InitialiseColors()
    {
        // Static data survives scene changes, so clear any colors left over from the last scene.
        ParticleColorMap.Clear();

        ParticleColorMap.Add(SAND, new List<Color32>());
        ParticleColorMap.Add(WATER, new List<Color32>());
        ParticleColorMap.Add(STONE, new List<Color32>());
        ParticleColorMap.Add(ParticleType.VOID, new List<Color32>());
        ParticleColorMap.Add(DIRT, new List<Color32>());
        ParticleColorMap.Add(STEAM, new List<Color32>());
        ParticleColorMap.Add(SMOKE, new List<Color32>());
        ParticleColorMap.Add(SPARK, new List<Color32>());
        ParticleColorMap.Add(COAL, new List<Color32>());
        ParticleColorMap.Add(EMBER, new List<Color32>());
        ParticleColorMap.Add(ACID, new List<Color32>());
        ParticleColorMap.Add(FLAMMABLEGAS, new List<Color32>());
        ParticleColorMap.Add(OIL, new List<Color32>());
        ParticleColorMap.Add(WOOD, new List<Color32>());
        ParticleColorMap.Add(SAWDUST, new List<Color32>());
        ParticleColorMap.Add(ETERNALEMBER, new List<Color32>());


        ParticleColorMap[SAND].Add(SAND_1);
        ParticleColorMap[SAND].Add(SAND_2);
        ParticleColorMap[SAND].Add(SAND_3);
        ParticleColorMap[SAND].Add(SAND_4);

        ParticleColorMap[DIRT].Add(DIRT_1);
        ParticleColorMap[DIRT].Add(DIRT_2);
        ParticleColorMap[DIRT].Add(DIRT_3);
        ParticleColorMap[DIRT].Add(DIRT_4);

        ParticleColorMap[COAL].Add(COAL_1);
        ParticleColorMap[COAL].Add(COAL_2);
        ParticleColorMap[COAL].Add(COAL_3);
        ParticleColorMap[COAL].Add(COAL_4);

        ParticleColorMap[SAWDUST].Add(SAWDUST_1);
        ParticleColorMap[SAWDUST].Add(SAWDUST_2);
        ParticleColorMap[SAWDUST].Add(SAWDUST_3);
        ParticleColorMap[SAWDUST].Add(SAWDUST_4);

        ParticleColorMap[EMBER].Add(EMBER_1);

        ParticleColorMap[ETERNALEMBER].Add(EMBER_1);

        ParticleColorMap[STONE].Add(STONE_1);
        //ParticleColorMap[STONE].Add(STONE_2);
        //ParticleColorMap[STONE].Add(STONE_3);
        ParticleColorMap[ParticleType.VOID].Add(VOID_1);

        ParticleColorMap[WOOD].Add(WOOD_1);
        ParticleColorMap[WOOD].Add(WOOD_2);
        ParticleColorMap[WOOD].Add(WOOD_3);

        ParticleColorMap[WATER].Add(WATER_1);

        ParticleColorMap[ACID].Add(ACID_1);

        ParticleColorMap[OIL].Add(OIL_1);

        ParticleColorMap[STEAM].Add(STEAM_1);
        ParticleColorMap[STEAM].Add(STEAM_2);
        ParticleColorMap[STEAM].Add(STEAM_3);
        ParticleColorMap[STEAM].Add(STEAM_4);

        ParticleColorMap[SMOKE].Add(SMOKE_1);
        ParticleColorMap[SMOKE].Add(SMOKE_2);
        ParticleColorMap[SMOKE].Add(SMOKE_3);
        ParticleColorMap[SMOKE].Add(SMOKE_4);

        ParticleColorMap[FLAMMABLEGAS].Add(FLAMMABLEGAS_1);
        ParticleColorMap[FLAMMABLEGAS].Add(FLAMMABLEGAS_2);
        ParticleColorMap[FLAMMABLEGAS].Add(FLAMMABLEGAS_3);
        ParticleColorMap[FLAMMABLEGAS].Add(FLAMMABLEGAS_4);

        ParticleColorMap[SPARK].Add(SPARK_1);
    }

    public static Color32 GetColorForParticle(ParticleType particleType)
    {
        List<Color32> listOfColors = ParticleColorMap[particleType];
        if (listOfColors.Count == 1) return listOfColors[0];
        return listOfColors[UnityEngine.Random.Range(0, listOfColors.Count)];
    }

    // Returns the first color for a particle type with full alpha.
    // Used by the level editor UI for button colors.
    public static Color32 GetPrimaryColor(ParticleType particleType)
    {
        if (!ParticleColorMap.ContainsKey(particleType)) return new Color32(128, 128, 128, 255);
        List<Color32> listOfColors = ParticleColorMap[particleType];
        if (listOfColors.Count == 0) return new Color32(128, 128, 128, 255);
        Color32 c = listOfColors[0];
        return new Color32(c.r, c.g, c.b, 255);
    }

    public static bool HasColor(ParticleType particleType)
    {
        return ParticleColorMap.ContainsKey(particleType) && ParticleColorMap[particleType].Count > 0;
    }
}

public static class EffectColors
{
    // In this case, i can simply alter the green value of the base
    // fire color when GetRandomFireColor() is called.

    private static Color32 FIRE_1 = new Color32(252, 100, 4, 160);   

    public static Color32 GetRandomFireColor()
    {
        return new Color32(FIRE_1.r, (byte)(FIRE_1.g + (UnityEngine.Random.value * 155)), 4, 160);
    }
}

