using UnityEngine;

public abstract class Solid : Particle
{
    // Even though this class has no properties, it suits to create a 
    // Solid, Liquid, Gas inheritance model
    public Solid(int x, int y) : base(x, y)
    {

    }
}