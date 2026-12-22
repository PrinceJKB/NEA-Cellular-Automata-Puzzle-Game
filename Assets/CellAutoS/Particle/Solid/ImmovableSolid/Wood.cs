public class Wood : ImmovableSolid
{
    public Wood(int x, int y) : base(x, y)
    {
        Name = "Wood";
        SetVelocity(0, 0);
        fireResistance = 50;
        Health = 400;
        spreadHeatDamage = 15;
        fireDamage = 6;
    }
}