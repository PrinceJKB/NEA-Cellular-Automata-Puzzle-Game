using UnityEngine;

public class Ember : PowderSolid
{
    public Ember(int x, int y) : base(x, y)
    {
        Name = "Fire";
        onFire = true;
        frictionFactor = 0.02f;
        inertialResistance = 0.99f;
        Health = Random.Range(0, 100) + 200;
        lifeTime = 200 + Random.Range(0, 100);
        fireResistance = 0;
    }

    public override bool ActOnOtherParticles(CellSpace cellSpace, Particle neighbour)
    {
        if (neighbour.coolingFactor != 0)
        {
            neighbour.RecieveHeat(cellSpace, spreadHeatDamage);
            RecieveCooling(cellSpace, neighbour.coolingFactor);
            return true; 
        }
        return false;
    }
    public override bool RecieveCooling(CellSpace cellSpace, int cooling)
    {
        if (Random.value > 0.7) Die(cellSpace);
        return true;
    }
}