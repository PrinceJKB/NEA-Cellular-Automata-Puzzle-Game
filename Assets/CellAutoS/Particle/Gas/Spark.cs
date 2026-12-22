public class Spark : Gas
{
    public Spark(int x, int y) : base(x, y)
    {
        Name = "noname";
        onFire = true;
        fireResistance = 0;
        lifeTime = UnityEngine.Random.Range(0, 10);
        DispersionRate = 4;
        Density = 9;
    }

    protected override bool PerformOnNeighbouringParticle(CellSpace cellSpace, Particle neighbour, int previousX, int previousY, int newX, int newY, bool isFinal, bool recursive)
    {
        bool actedOnOther = ActOnOtherParticles(cellSpace, neighbour);
        if (actedOnOther) return true;
        
        if (neighbour is EmptySpace)
        {
            if (isFinal)
            {
                MoveTo(cellSpace, newX, newY);
            }
            return false;
        }
        else if (neighbour is Spark)
        {
            return false;
        }
        else if (neighbour is Smoke)
        {
            Die(cellSpace);
            return true;
        }
        else if (neighbour is Solid || neighbour is Gas)
        {
            neighbour.RecieveHeat(cellSpace, spreadHeatDamage);
            Die(cellSpace);
            return true;
        }
        return false;
    }
    public override bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        return false;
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
                    if (particle != null && particle is not EmptySpace)
                    {
                        if (particle is Liquid) return false;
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