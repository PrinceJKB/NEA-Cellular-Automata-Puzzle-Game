public class Oil : Liquid
{
    public Oil(int x, int y) : base(x, y)
    {
        Name = "Oil";
        inertialResistance = 0;
        Density = 3;
        DispersionRate = 4;
        fireResistance = 5;
        fireDamage = 8;
        Health = 750;
    }
}