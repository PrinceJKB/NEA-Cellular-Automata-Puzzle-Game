using UnityEngine;

public class Steam : Gas
{
    public Steam(int x, int y) : base(x, y)
    {
        Name = "Steam";
        DispersionRate = 4;
        Density = 5;
        inertialResistance = 0;
        frictionFactor = 1;
        lifeTime = Random.Range(0, 1000) + 1000;
    }

    public override void CheckLifeTime(CellSpace cellSpace)
    {
        if (lifeTime != null)
        {
            lifeTime--;
            if (lifeTime <= 0)
            {
                if (UnityEngine.Random.value > 0.5)
                {
                    Die(cellSpace);
                }
                else
                {
                    DieAndReplace(cellSpace, ParticleType.WATER);
                }
            }
        }
    }
    public override bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        return false;
    }
}