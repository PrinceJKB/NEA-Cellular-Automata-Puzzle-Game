public class Sand : PowderSolid
{
    public Sand(int x, int y) : base(x, y)
    {
        Name = "Sand";
        frictionFactor = 0.003f;
        OGfrictionFactor = frictionFactor;
        inertialResistance = 0.1f;
    }

    public override bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        return false;
    }
}