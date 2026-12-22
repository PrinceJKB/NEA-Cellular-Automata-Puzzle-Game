public class Sawdust : PowderSolid
{
    public Sawdust(int x, int y) : base(x, y)
    {
        Name = "Sawdust";
        frictionFactor = 0.003f;
        OGfrictionFactor = frictionFactor;
        inertialResistance = 0.1f;
        fireResistance = 20;
        fireDamage = 2;
        spreadHeatDamage = 2;
        Health = 200;
    }
}
