public abstract class ImmovableSolid : Solid
{
    public ImmovableSolid(int x, int y) : base(x, y)
    {
        isFreeFalling = false;
    }

    public override void Step(CellSpace cellSpace)
    {
        if (!onFire)
        {
            return;
        }
        ApplyHeatToNeighbors(cellSpace);
        ModifyColor();
        SpawnSparkIfOnFire(cellSpace);
        TakeEffectsDamage(cellSpace);
    }
    protected override bool PerformOnNeighbouringParticle(CellSpace cellSpace, Particle neighbour, int previousX, int previousY, int newX, int newY, bool isFinal, bool recursive)
    {
        return true;
    }
}