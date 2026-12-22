using UnityEngine;

public class FlammableGas : Gas
{
    public FlammableGas(int x, int y) : base(x, y)
    {
        Name = "Flammable Gas";
        Health = 100;
        inertialResistance = 0;
        Density = 1;
        DispersionRate = 4;
        lifeTime = Random.Range(0, 500) + 3000;
        fireResistance = 4;
        spreadHeatDamage = 3;
    }

    public override bool ApplyHeatToNeighbors(CellSpace cellSpace)
    {
        if (onFire)
        {
            for (int x = GetPositionX() - 1; x <= GetPositionX() + 1; x++)
            {
                for (int y = GetPositionY() - 1; y <= GetPositionY() + 1; y++)
                {
                    if (x == 0 && y == 0) continue;
                    Particle particle = cellSpace.GetParticleAt(x, y);
                    if (particle != null && particle is not EmptySpace && particle != this)
                    {
                        particle.RecieveHeat(cellSpace, spreadHeatDamage);
                    }
                }
            }
        }
        else
        {
            return false;
        }
        return true;
    }
}
