using System;
using UnityEngine;

public abstract class Particle
{
    private int PositionX;
    private int PositionY;

    public Vector2 Velocity { get; private set; } = new Vector2(0, -2);

    // All of these attributes have a protected set restriction so that only
    // classes that inherit this class can change their value.
    public SpriteRenderer SpriteRenderer { get; protected set; }
    public GameObject GameObject { get; protected set; }

    // This is the current color of the particle whereas 
    // 'OriginalColor' is the color of the particle it was 
    // initially when it was spawned
    public Color Color { get; protected set; }
    public Color OriginalColor { get; protected set; }
    public ParticleType ParticleType { get; protected set; }

    // This string is what appears when you hover your mouse
    // over a particle and it tells you what it is.
    // We cannot simply convert 'ParticleType' to a string
    // as some particles have two words in their name and 
    // would appear as one.
    public string Name { get; protected set; }

    // Healh can be reduced by corrosion and fire damage and when
    // it reaches 0 the Die() function is called.
    public float Health { get; protected set; } = 500;
    public bool onFire { get; protected set; } = false;
    public int fireResistance { get; protected set; } = 200;

    // Heat is increased every time a particle recieves heat until
    // it reaches the value of 'fireResistance' or higher and then
    // it becomes ignitied.
    public int heat { get; protected set; } = 0;

    // This value represents how much heat neighbours recieve when
    // this particle is on fire.
    public int spreadHeatDamage { get; protected set; } = 3;

    // This value represents how much this particle's health is 
    // reducded by every frame this particle is on fire.
    public int fireDamage { get; protected set; } = 3;

    // This value represents how much this particle reduces the heat
    // of others when coming into contact with a particle that is on fire.
    public int coolingFactor { get; protected set; } = 0;
    public bool isFreeFalling { get; protected set; }

    // This value represents how easy it is for a powder solid to spread.
    public float frictionFactor { get; protected set; }
    public float OGfrictionFactor { get; protected set; }

    // This value represents how fast a powder solid can spread.
    public float inertialResistance { get; protected set; }
    public bool stained { get; protected set; } = false;
    public int? lifeTime { get; protected set; } = null;
    public bool discoloured { get; protected set; } = false;

    // This value is incremented every time a particle moves in a frame
    // until it reaches the value of CellularAutomaton.Gravity and then
    // the y velocity of the particle is reduced by 1 and this value is reset.
    public int accelerationCounter { get; protected set; } = 0;

    // This value measures how many frames a particle how been motionless.
    // When this value reaches 'motionlessThreshhold' the particle 
    // no longer reports any activity to the chunk it is in until
    // the chunk is awoken by an external factor.
    public int motionlessCount { get; protected set; } = 0;
    public int motionlessThreshold { get; protected set; }
    
    public int timeSpentFreefalling { get; protected set; }

    // This flag makes sure that a particle is not being simulated
    // more than once per step.
    public bool hasSteppedThisFrame { get; protected set; } = false;
    
    
    public Particle(int x, int y)
    {
        if (this is EmptySpace) return;
        ParticleType = (ParticleType)Enum.Parse(typeof(ParticleType), GetType().Name.ToUpper());
        Color = ParticleColors.GetColorForParticle(ParticleType);
        if (CellularAutomaton.Instance.IsMenuSimulationMode())
        {
            Color = new Color(Color.r, Color.g, Color.b, 1);
        }
        OriginalColor = Color;
        SetPositionX(x);
        SetPositionY(y);
        CellSpace.Instance.SpawnNewParticle(x, y, this);
    }


    // This function is called for each particle in the collision path of 
    // a particle moving.
    protected abstract bool PerformOnNeighbouringParticle(CellSpace cellSpace, Particle neighbour, int previousX, int previousY, int newX, int newY, bool isFinal, bool recursive);

    // This function is called every frame which (for most cases) moves
    // the particle based on its velocity and calls the above function.
    public abstract void Step(CellSpace cellSpace);


    private bool RecieveExactHeat(int heat)
    {
        if (onFire) return false;

        this.heat += heat;
        CheckForIgnition();
        return true;
    }

    // All of these functions can be overridden so that, for example, 
    // when water recieves heat, instead of igniting, it would Die and
    // replace itself with steam.

    // This function acts as a special function for certain particles
    // (e.g. Acid) and is called when it collides with a particle.
    public virtual bool ActOnOtherParticles(CellSpace cellSpace, Particle neighbour)
    {
        return false;
    }
    public virtual bool RecieveHeat(CellSpace cellSpace, int heat)
    {
        cellSpace.ReportActivityToChunk(GetPositionX(), GetPositionY());

        // We multiply the parameter, 'heat', by a random floating 
        // point number from 0 to 1 to make the fire spreading appear
        // less linear.
        return RecieveExactHeat((int)(UnityEngine.Random.value * heat));
    }
    public virtual bool RecieveCooling(CellSpace cellSpace, int cooling)
    {
        if (onFire)
        {
            heat -= cooling;
            if (UnityEngine.Random.value > 0.2)
            {
                Die(cellSpace);
            }
            CheckForIgnition();
            return true;
        }
        return false;
    }
    public virtual bool Corrode(CellSpace cellSpace)
    {
        Health -= 140;
        CheckIfDead(cellSpace);
        return true;
    }
    public virtual bool ApplyHeatToNeighbors(CellSpace cellSpace)
    {
        if (onFire)
        {
            for (int x = PositionX - 1; x <= PositionX + 1; x++)
            {
                for (int y = PositionY - 1; y <= PositionY + 1; y++)
                {
                    if (x == 0 && y == 0) continue;
                    Particle particle = cellSpace.GetParticleAt(x, y);
                    if (particle != null && particle is not EmptySpace)
                    {
                        particle.RecieveHeat(cellSpace, spreadHeatDamage);
                    }
                }
            }
        }
        else
        {
            return false;
        }
        return true;
    }
    public virtual void DieAndReplace(CellSpace cellSpace, ParticleType toReplace)
    {
        cellSpace.DeleteParticle(GetPositionX(), GetPositionY());
        cellSpace.SpawnParticleByType(toReplace, GetPositionX(), GetPositionY());
    }
    public virtual void SpawnSparkIfOnFire(CellSpace cellSpace)
    {
        if (!onFire) return;
        Particle neighbor = cellSpace.GetParticleAt(GetPositionX(), GetPositionY() + 1);
        if (neighbor != null && neighbor is EmptySpace)
        { 
            // Sparks that can be seen when a particle is on fire are 
            // actually gas particles with very short life times.
            // We also set a 10% chance for a smoke particle to be 
            // spawned instead of a spark.
            if (UnityEngine.Random.value > 0.1)
            {
                cellSpace.SpawnParticleByType(ParticleType.SPARK, GetPositionX(), GetPositionY() + 1);
            }
            else
            {
                cellSpace.SpawnParticleByType(ParticleType.SMOKE, GetPositionX(), GetPositionY() + 1);
            }
        }
    }
    public virtual void CheckIfDead(CellSpace cellSpace)
    {
        if (Health <= 0)
        {
            Die(cellSpace);
        }
    }
    public virtual void CheckLifeTime(CellSpace cellSpace)
    {
        if (lifeTime != null)
        {
            lifeTime--;
            if (lifeTime <= 0)  
            {
                Die(cellSpace);
            }
        }
    }
    public virtual void CheckForIgnition()
    {
        if (heat >= fireResistance)
        {
            onFire = true;
            ModifyColor();
        }
        else
        {
            onFire = false;
            ChangeColor(OriginalColor);
        }
    }

    public bool MotionlessBeyondThreshhold()
    {
        return motionlessCount >= motionlessThreshold;
    }
    public bool Clean()
    {
        if (!discoloured || UnityEngine.Random.value > 0.2) return false;
        ChangeColor(OriginalColor);
        discoloured = false;
        return true;
    }
    public bool IsSurrounded(CellSpace cellSpace)
    {
        if (cellSpace.GetParticleAt(GetPositionX(), GetPositionY() + 1) is EmptySpace)
        {
            return false;
        }
        else if (cellSpace.GetParticleAt(GetPositionX(), GetPositionY() - 1) is EmptySpace)
        {
            return false;
        }
        else if (cellSpace.GetParticleAt(GetPositionX() + 1, GetPositionY()) is EmptySpace)
        {
            return false;
        }
        else if (cellSpace.GetParticleAt(GetPositionX() - 1, GetPositionY()) is EmptySpace)
        {
            return false;
        }
        return true;
    }
    public bool DidNotMove(int prevX, int prevY)
    {
        return prevX == GetPositionX() && prevY == GetPositionY();
    }
    public void TakeEffectsDamage(CellSpace cellSpace)
    {
        if (onFire)
        {
            TakeFireDamage();
        }
        CheckIfDead(cellSpace);
    }
    public void TakeFireDamage()
    {
        Health -= fireDamage;
/*        if (IsSurrounded(cellSpace))
        {
            heat = fireResistance / 2;
        }*/
        CheckForIgnition();
    }
    public void Die(CellSpace cellSpace)
    {
        cellSpace.DeleteParticle(GetPositionX(), GetPositionY());
    }

    // This function is called every frame and creates the effect
    // that particles on fire flicker by changing its color every frame.
    public void ModifyColor()
    {
        if (onFire)
        {
            ChangeColor(EffectColors.GetRandomFireColor());
        }
    }
    public void ChangeColor(Color32 color)
    {
        Color = color;
        SpriteRenderer.color = color;
    }
    public void SwapPositions(CellSpace cellSpace, int x, int y, int swapX, int swapY)
    {
        Particle toSwap = cellSpace.GetParticleAt(swapX, swapY);
        if (toSwap is EmptySpace)
        {
            MoveTo(cellSpace, swapX, swapY);
            return;
        }
        cellSpace.DeleteParticle(swapX, swapY);
        cellSpace.MoveParticle(x, y, swapX, swapY);
        cellSpace.SpawnParticleByType(toSwap.ParticleType, x, y);
    }
    public void MoveTo(CellSpace cellSpace, int newX, int newY)
    {
        if (cellSpace.GetParticleAt(newX, newY) is not EmptySpace) return;
        cellSpace.MoveParticle(GetPositionX(), GetPositionY(), newX, newY);
    }
    public void DeleteParticle(CellSpace cellSpace, int x, int y)
    {
        cellSpace.DeleteParticle(x, y);
    }
    public void MoveParticle(CellSpace cellSpace, int x, int y, int newX, int newY)
    {
        cellSpace.MoveParticle(x, y, newX, newY);
    }
    public void IncreaseVelocityDueToGravity()
    {
        if (accelerationCounter >= CellularAutomaton.Gravity)
        {
            accelerationCounter = 0;
            Velocity = new Vector2(Velocity.x, Velocity.y - 1);
        }
    }
    public void IncrementAccelerationCounter()
    {
        accelerationCounter++;
    }


    public int GetPositionX()
    {
        return PositionX;
    }
    public int GetPositionY()
    {
        return PositionY;
    }
    public int GetDesiredNewPositionX()
    {
        return (int)(PositionX + Velocity.x);
    }
    public int GetDesiredNewPositionY()
    {
        return (int)(PositionY + Velocity.y);
    }


    public void SetPositionX(int value)
    {
        PositionX = value;
    }
    public void SetPositionY(int value)
    {
        PositionY = value;
    }
    public void SetFreefalling(bool value)
    {
        isFreeFalling = value;
    }
    public void SetHasSteppedThisFrame(bool value)
    {
        hasSteppedThisFrame = value;
    }
    public void SetGameObject(GameObject gameObject)
    {
        GameObject = gameObject;
    }
    public void SetSpriteRenderer(SpriteRenderer spriteRenderer)
    {
        SpriteRenderer = spriteRenderer;
    }
    public void SetVelocity(float x, float y)
    {
        Velocity = new Vector2(x, y);
    }
}