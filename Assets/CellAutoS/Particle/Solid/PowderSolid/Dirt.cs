public class Dirt : PowderSolid
{
    public Dirt(int x, int y) : base(x, y)
    {
        Name = "Dirt";
        frictionFactor = 0.05f;
        OGfrictionFactor = frictionFactor;
        inertialResistance = 0.8f;
    }

    public override bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        return false;
    }
}