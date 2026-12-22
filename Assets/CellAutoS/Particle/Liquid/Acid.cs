using UnityEngine;

public class Acid : Liquid
{
    int corrosionCount = 15;
    public Acid(int x, int y) : base(x, y)
    {
        Name = "Acid";
        DispersionRate = 3;
        Density = 1;
        inertialResistance = 0;
    }

    public override bool ActOnOtherParticles(CellSpace cellSpace, Particle neighbour)
    {
        if (neighbour == null) return false;
        if (neighbour is not EmptySpace)
        {
            bool success = neighbour.Corrode(cellSpace);
            if (success)
            {
                corrosionCount--;
                Particle upNeighbor = cellSpace.GetParticleAt(GetPositionX(), GetPositionY() + 1);
                if (upNeighbor != null && upNeighbor is EmptySpace)
                {
                    if (Random.value > 0.5)
                    {
                        cellSpace.SpawnParticleByType(ParticleType.FLAMMABLEGAS, GetPositionX(), GetPositionY() + 1);
                    }
                }
                else
                {
                    Particle leftNeigbor = cellSpace.GetParticleAt(GetPositionX() - 1, GetPositionY());
                    Particle rightNeigbor = cellSpace.GetParticleAt(GetPositionX() + 1, GetPositionY());
                    if (leftNeigbor != null && leftNeigbor is EmptySpace)
                    {
                        if (Random.value > 0.5)
                        {
                            cellSpace.SpawnParticleByType(ParticleType.FLAMMABLEGAS, GetPositionX() - 1, GetPositionY());
                        }
                    }
                    if (rightNeigbor != null && rightNeigbor is EmptySpace)
                    {
                        if (Random.value > 0.5)
                        {
                            cellSpace.SpawnParticleByType(ParticleType.FLAMMABLEGAS, GetPositionX() + 1, GetPositionY());
                        }
                    }
                }
            }
            if (corrosionCount <= 0)
            {
                DieAndReplace(cellSpace, ParticleType.FLAMMABLEGAS);
                return true;
            }
            return false;
        }
/*        else if (neighbour is EmptySpace)
        {
            if (Random.value > 0.95)
            {
                AParticle neighbor = cellSpace.GetParticleAt(GetPositionX(), GetPositionY() + 1);
                if (neighbor != null && neighbor is EmptySpace)
                {
                    cellSpace.SpawnParticleByType(AParticleType.FLAMMABLEGAS, GetPositionX(), GetPositionY() + 1);
                    return true;
                }
            }
        }*/
        return false;
    }
    public override bool Corrode(CellSpace cellSpace)
    {
        return false;
    }
    public override bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        return false;
    }
}