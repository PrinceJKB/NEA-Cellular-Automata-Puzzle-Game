using System;

public abstract class PowderSolid : Solid
{
    public PowderSolid(int x, int y) : base(x, y)
    {
        SetVelocity(0, -2);
        motionlessThreshold = 5;
    }


    public override void Step(CellSpace cellSpace)
    {
        if (!cellSpace.ShouldParticleInChunkStep(this))
        {
            return;
        }
        IncreaseVelocityDueToGravity();

        // This math is explained in IterateBetweenTwoPointsAndDrawSelected() in CellSpace.
        int x = GetPositionX();
        int y = GetPositionY();
        int desiredX = GetDesiredNewPositionX();
        int desiredY = GetDesiredNewPositionY();

        int diffX = x - desiredX;
        int diffY = y - desiredY;

        int xModifier = diffX < 0 ? 1 : -1;
        int yModifier = diffY < 0 ? 1 : -1;
        bool xDiffIsLarger = Math.Abs(diffX) > Math.Abs(diffY);

        int longestSideXorY = Math.Max(Math.Abs(diffX), Math.Abs(diffY));
        int shortestSideXorY = Math.Min(Math.Abs(diffX), Math.Abs(diffY));
        float gradient = (longestSideXorY == 0 || shortestSideXorY == 0) ? 0 : ((float)(shortestSideXorY + 1) / (longestSideXorY + 1));

        int shorterSideIncrease;
        int previousX = x;
        int previousY = y;
        int startingX = x, startingY = y;
        int newX, newY;

        for (int i = 1; i <= longestSideXorY; i++)
        {
            shorterSideIncrease = (int)Math.Floor(i * gradient);
            int xIncrease;
            int yIncrease;

            if (xDiffIsLarger)
            {
                xIncrease = i;
                yIncrease = shorterSideIncrease;
            }
            else
            {
                yIncrease = i;
                xIncrease = shorterSideIncrease;
            }
            newY = y + (yIncrease * yModifier);
            newX = x + (xIncrease * xModifier);
            Particle neighbor = cellSpace.GetParticleAt(newX, newY);
            if (neighbor == this) continue;
            if (neighbor == null) return;

            // We call PerformOnNeighbouringParticle() for every particle (or EmptySpace) in the
            // collision path of this particle.
            bool blocked = PerformOnNeighbouringParticle(cellSpace, neighbor, previousX, previousY, newX, newY, i == longestSideXorY, false);
            if (blocked)
            {
                break;
            }
            IncrementAccelerationCounter();
            previousX = newX;
            previousY = newY;
        }
        ApplyHeatToNeighbors(cellSpace);
        ModifyColor();
        SpawnSparkIfOnFire(cellSpace);
        CheckLifeTime(cellSpace);
        TakeEffectsDamage(cellSpace);

        if (DidNotMove(startingX, startingY) && !onFire)
        {
            motionlessCount++;
        }
        else
        {
            motionlessCount = 0;
        }
        if (motionlessCount > motionlessThreshold)
        {
            motionlessCount = motionlessThreshold;
        }

        if ((onFire || isFreeFalling || !MotionlessBeyondThreshhold()))
        {
            cellSpace.ReportActivityToChunk(GetPositionX(), GetPositionY());
            cellSpace.ReportActivityToChunk(startingX, startingY);
        }
    }
    protected override bool PerformOnNeighbouringParticle(CellSpace cellSpace, Particle neighbour, int previousX, int previousY, int newX, int newY, bool isFinal, bool recursive)
    {
        bool acted = ActOnOtherParticles(cellSpace, neighbour);
        if (acted) return true;

        // If the particle in our path is Empty space, we (try) set our immediate 
        // neighbours freefalling flag to true and move to that position.
        if (neighbour is EmptySpace)
        {
            timeSpentFreefalling++;
            SetNeighboursFreeFalling(cellSpace, previousX, previousY);
            if (isFinal)
            {
                isFreeFalling = true;
                frictionFactor = OGfrictionFactor;
                MoveTo(cellSpace, newX, newY);
            }
            else
            {
                isFreeFalling = true;
                return false;
            }
        }

        // If the particle in our path is a Liquid, we swap positions with
        // the liquid particle.
        else if (neighbour is Liquid)
        {
            timeSpentFreefalling = 0;
            isFreeFalling = true;
            SetVelocity(0, Velocity.y);
            MoveTo(cellSpace, previousX, previousY);
            SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX, newY);
            int additionalX = Velocity.x > 0 ? -1 : Velocity.x == 0 ? UnityEngine.Random.value > 0.5 ? -1 : 1 : 1;

            Particle diagonalNeightbor = cellSpace.GetParticleAt(newX + additionalX, newY);
            if (diagonalNeightbor is Liquid)
            {
                isFreeFalling = false;
                SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX + additionalX, newY);
                return true;
            }
            return true;
        }

        // If the particle in our path is a Solid, we reset our y velocity and 
        // reset our neighbours y velocity. We then calculate our additional x value 
        // based on whether or not our x velocity is negative or positive but if it is 
        // zero, then it is decided by a 50/50 chance. With this value we try to move to
        // our diagonal neighbour and then try to move to our adjacent neighbour if a
        // random value between 0 and our frictional factor.
        else if (neighbour is Solid)
        {
            if (isFreeFalling && timeSpentFreefalling > 8)
            {
                SoundController.Instance.TryPlayPowderSound();
            }
            timeSpentFreefalling = 0;
            if (isFinal)
            {
                MoveTo(cellSpace, previousX, previousY);
                return true;
            }
            SetVelocity(Velocity.x, -2);
            neighbour.SetVelocity(neighbour.Velocity.x, Velocity.y);
            int additionalX = Velocity.x > 0 ? -1 : Velocity.x == 0 ? UnityEngine.Random.value > 0.5 ? -1 : 1 : 1;
            SetVelocity(0, Velocity.y);

            Particle diagonalNeightbor = cellSpace.GetParticleAt(newX + additionalX, newY);
            if (diagonalNeightbor is EmptySpace)
            {
                isFreeFalling = true;
                MoveTo(cellSpace, newX + additionalX, newY);
                return true;
            }
            else if (diagonalNeightbor is Liquid)
            {
                isFreeFalling = false;
                SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX + additionalX, newY);
                return true;
            }
            
            if (UnityEngine.Random.value > frictionFactor)
            {
                int xMovement = UnityEngine.Random.value > 0.5 ? -1 : 1;
                Particle adjacentNeighbour = cellSpace.GetParticleAt(previousX + xMovement, previousY);
                if (adjacentNeighbour is EmptySpace)
                {
                    isFreeFalling = false;
                    MoveTo(cellSpace, previousX + xMovement, previousY);
                    return true;
                }
            }
            else
            {
                frictionFactor = 1;
            }

            isFreeFalling = false;
            MoveTo(cellSpace, previousX, previousY);
            return true;
        }

        // If the particle in our path is a gas, we simply swap positions
        // with it as to not get stuck on gas particles.
        else if (neighbour is Gas)
        {
            if (isFinal)
            {
                SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX, newY - 1);
                return true;
            }
            return false;
        }
        return false;
    }

    private void SetNeighboursFreeFalling(CellSpace cellSpace, int x, int y)
    {
        Particle neighbour1 = cellSpace.GetParticleAt(x - 1, y);
        if (neighbour1 is Solid)
        {
            bool sucess = TrySetParticleFreeFalling(neighbour1);
            if (sucess)
            {
                cellSpace.ReportActivityToChunk(x - 1, y);
            }
        }

        Particle neighbour2 = cellSpace.GetParticleAt(x + 1, y);
        if (neighbour2 is Solid)
        {
            bool sucess = TrySetParticleFreeFalling(neighbour2);
            if (sucess)
            {
                cellSpace.ReportActivityToChunk(x + 1, y);
            }
        }
    }

    // When calling SetNeighboursFreeFalling(), a neighbour will only
    // have its freefalling flag set to true if a random value between
    // 0 and our inertial resistance.
    private bool TrySetParticleFreeFalling(Particle particle)
    {
        particle.SetFreefalling(UnityEngine.Random.value > particle.inertialResistance || particle.isFreeFalling);
        return particle.isFreeFalling;
    }
}