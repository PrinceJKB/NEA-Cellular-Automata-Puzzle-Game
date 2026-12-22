using UnityEngine;

public class Water : Liquid
{
    public Water(int x, int y) : base(x, y)
    {
        Name = "Water";
        Density = 5;
        DispersionRate = 5;
        coolingFactor = 30;
        inertialResistance = 0;
    }

    public override bool ActOnOtherParticles(CellSpace cellSpace, Particle neighbour)
    {
        if (neighbour is EmptySpace || neighbour is null) return false;
        neighbour.Clean();
        if (neighbour is Acid)
        {
            if (Random.value > 0.85)
            {
                neighbour.DieAndReplace(cellSpace, ParticleType.WATER);
                return true;
            }
            return false;
        }
        if (neighbour.onFire)
        {
            neighbour.RecieveCooling(cellSpace, coolingFactor);
            coolingFactor--;
            if (coolingFactor <= 0)
            {
                DieAndReplace(cellSpace, ParticleType.STEAM);
                return true;
            }
            return false;
        }
        return false;
    }
    public override bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        if (Random.value > 0.01) return false;
        DieAndReplace(cellSpace, ParticleType.STEAM);
        return true;
    }
}