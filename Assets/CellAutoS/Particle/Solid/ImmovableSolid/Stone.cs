public class Stone : ImmovableSolid
{
    public Stone(int x, int y) : base(x, y)
    {
        Name = "Stone";
        SetVelocity(0, 0);
    }

    public override bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        return false;
    }
    public override bool Corrode(CellSpace cellSpace)
    {
        return false;
    }
}

public class VOID : ImmovableSolid
{
    public VOID(int x, int y) : base(x, y)
    {
        Name = "Void";
        SetVelocity(0, 0);
    }

    public override void Step(CellSpace cellSpace)
    {
        int posX = GetPositionX();
        int posY = GetPositionY();

        for (int y = posY - 1; y <= posY + 1; y++)
        {
            for (int x = posX - 1; x <= posX + 1; x++)
            {
                if (x == posX && y == posY) continue;
                Particle neighbour = cellSpace.GetParticleAt(x, y);
                if (neighbour == null || neighbour is EmptySpace || neighbour is VOID) continue;
                cellSpace.DeleteParticle(x, y);
            }
        }
    }

    public override bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        return false;
    }

    public override bool Corrode(CellSpace cellSpace)
    {
        return false;
    }
}
