using UnityEngine;

public class Smoke : Gas
{
    public Smoke(int x, int y) : base(x, y)
    {
        Name = "Smoke";
        DispersionRate = 4;
        Density = 7;
        lifeTime = Random.Range(0, 250) + 200;
    }

    public override bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        return false;
    }
}