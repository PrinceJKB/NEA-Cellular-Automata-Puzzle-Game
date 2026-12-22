using System;

public abstract class Liquid : Particle
{
    // Density is how dense a liquid is and therefore allows
    // for some liquids to float on top of others. For example,
    // water is more dense than oil so it sinks through it
    // and oil sits on top of water.
    public int Density { get; protected set; }

    // Dispersion rate controls how fast a liquid disperses,
    // also known as viscosity, but with inverted values.
    public int DispersionRate { get; protected set; }

    public Liquid(int x, int y) : base(x, y)
    {
        motionlessThreshold = 10;
        frictionFactor = 0.2f;
    }


    public override void Step(CellSpace cellSpace)
    {
        // Liquid simulation
        if (!cellSpace.ShouldParticleInChunkStep(this))
        {
            return;
        }

        IncreaseVelocityDueToGravity();
        if (GetPositionY() == 0)
        {
            IncreaseVelocityDueToGravity();
        }

        int x = GetPositionX();
        int y = GetPositionY();
        Particle below = cellSpace.GetParticleAt(x, y - 1);
        bool restingOnSurface = below != null && below is not EmptySpace && below is not Gas;
        if (!isFreeFalling && restingOnSurface && Math.Abs(Velocity.x) > 0)
        {
            // Dampen lateral drift while resting so liquids settle instead of surfing forever.
            if (UnityEngine.Random.value > 0.35f)
            {
                SetVelocity(0, Velocity.y);
            }
        }
        int desiredX = GetDesiredNewPositionX();
        int desiredY = GetDesiredNewPositionY();
        if (CellularAutomaton.Instance.IsMenuSimulationMode())
        {
            if (y < 4 || desiredY < 4)
            {
                cellSpace.DeleteParticle(x, y);
                return;
            }
        }

        int diffX = x - desiredX;
        int diffY = y - desiredY;

        int xModifier = diffX < 0 ? 1 : -1;
        int yModifier = diffY < 0 ? 1 : -1;
        bool xDiffIsLarger = Math.Abs(diffX) > Math.Abs(diffY);
        SetVelocity(diffX != 0 ? -xModifier : 0, Velocity.y);

        int longestSideXorY = Math.Max(Math.Abs(diffX), Math.Abs(diffY));
        int shortestSideXorY = Math.Min(Math.Abs(diffX), Math.Abs(diffY));
        float gradient = (longestSideXorY == 0 || shortestSideXorY == 0) ? 0 : ((float)(shortestSideXorY + 1) / (longestSideXorY + 1));

        int shorterSideIncrease;
        int previousX = x;
        int previousY = y;
        int startingX = x;
        int startingY = y;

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
            int newY = y + (yIncrease * yModifier);
            int newX = x + (xIncrease * xModifier);
            Particle neighbor = cellSpace.GetParticleAt(newX, newY);
            if (neighbor == this) continue;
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

        if (DidNotMove(startingX, startingY))
        {
            motionlessCount++;
            SetVelocity(0, -2);
        }
        else
        {
            motionlessCount = 0;
        }
        if (motionlessCount > motionlessThreshold)
        {
            motionlessCount = motionlessThreshold;
        }

        if ((onFire || !MotionlessBeyondThreshhold()))
        {
            cellSpace.ReportActivityToChunk(GetPositionX(), GetPositionY());
            cellSpace.ReportActivityToChunk(startingX, startingY);
        }
    }
    protected override bool PerformOnNeighbouringParticle(CellSpace cellSpace, Particle neighbour, int previousX, int previousY, int newX, int newY, bool isFinal, bool recursive)
    {
        bool performedAction = ActOnOtherParticles(cellSpace, neighbour);
        if (performedAction) return true;

        if (neighbour is EmptySpace)
        {
            timeSpentFreefalling++;
            SetNeighboursFreeFalling(cellSpace, previousX, previousY);
            if (isFinal)
            {
                isFreeFalling = true;
                MoveTo(cellSpace, previousX, previousY);
            }
            else
            {
                return false;
            }
        }
        else if (neighbour is Liquid)
        {
            if (isFreeFalling && timeSpentFreefalling > 8)
            {
                SoundController.Instance.TryPlayWaterDroplet();
            }
            timeSpentFreefalling = 0;
            Liquid liquid = (Liquid)neighbour;
            if (CompareDensities(liquid))
            {
                SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX, newY);
                return false;
            }
            if (isFinal)
            {
                MoveTo(cellSpace, previousX, previousY);
                return true;
            }
            //if (Velocity.y < -6) SetVelocity(UnityEngine.Random.value > 0.5 ? Velocity.y / 3 : -(Velocity.y / 3), Velocity.y);

            //SetVelocity(Velocity.x, -2);
            //neighbour.SetVelocity(neighbour.Velocity.x, Velocity.y);
            int additionalX = Velocity.x > 0 ? -1 : Velocity.x == 0 ? UnityEngine.Random.value >= 0.5 ? 1 : -1 : 1;

            int dispersion = additionalX * (UnityEngine.Random.value > 0.5 ? DispersionRate + 2 : DispersionRate - 1);
            if (cellSpace.GetParticleAt(GetPositionX() + dispersion, GetPositionY() - 1) is EmptySpace)
            {
                dispersion = additionalX * 2;
            }

            Particle diagNeighbor = cellSpace.GetParticleAt(GetPositionX() + additionalX, newY);
            if (diagNeighbor is EmptySpace)
            {
                MoveTo(cellSpace, newX + additionalX, newY);
            }
            bool success = IterateOverDispersion(cellSpace, GetPositionX(), GetPositionY(), dispersion, previousX, previousY);
            if (!success)
            {
                isFreeFalling = false;
                SetVelocity(0, Velocity.y);
                return true;
            }
            //SetVelocity(0, Velocity.y);

            bool successDiagonal = IterateOverDispersion(cellSpace, GetPositionX(), GetPositionY(), dispersion, previousX, previousY);
            if (!successDiagonal)
            {
                isFreeFalling = false;
                SetVelocity(0, Velocity.y);
                return true;
            }

            if (UnityEngine.Random.value > frictionFactor)
            {
                bool successAdjacent = IterateOverDispersion(cellSpace, GetPositionX(), GetPositionY(), dispersion, previousX, previousY);
                if (!successAdjacent)
                {
                    isFreeFalling = false;
                    SetVelocity(0, Velocity.y);
                    return true;
                }
            }

            isFreeFalling = false;
            SetVelocity(0, Velocity.y);
            MoveTo(cellSpace, previousX, previousY);
            return true;
        }
        else if (neighbour is Solid)
        {
            if (isFreeFalling && timeSpentFreefalling > 8)
            {
                SoundController.Instance.TryPlayWaterDroplet();
            }
            timeSpentFreefalling = 0;
            if (isFinal)
            {
                MoveTo(cellSpace, previousX, previousY);
                return true;
            }
            //if (Velocity.y < -6) SetVelocity(UnityEngine.Random.value > 0.5 ? Velocity.y / 3 : -(Velocity.y / 3), Velocity.y);

            //SetVelocity(Velocity.x, -2);
            //neighbour.SetVelocity(neighbour.Velocity.x, Velocity.y);
            int additionalX = Velocity.x > 0 ? -1 : Velocity.x == 0 ? UnityEngine.Random.value >= 0.5 ? 1 : -1 : 1;

            int dispersion = additionalX * (UnityEngine.Random.value > 0.5 ? DispersionRate + 2 : DispersionRate - 1);
            if (cellSpace.GetParticleAt(GetPositionX() + dispersion, GetPositionY() - 1) is EmptySpace)
            {
                dispersion = additionalX * (Math.Abs(DispersionRate - 2));
            }

            Particle diagNeighbor = cellSpace.GetParticleAt(GetPositionX() + additionalX, newY);
            if (diagNeighbor is EmptySpace)
            {
                MoveTo(cellSpace, newX + additionalX, newY);
            }
            bool success = IterateOverDispersion(cellSpace, GetPositionX(), GetPositionY(), dispersion, previousX, previousY);
            if (!success)
            {
                isFreeFalling = false;
                SetVelocity(0, Velocity.y);
                return true;
            }
            //SetVelocity(0, Velocity.y);

            bool successDiagonal = IterateOverDispersion(cellSpace, GetPositionX(), GetPositionY(), dispersion, previousX, previousY);
            if (!successDiagonal)
            {
                isFreeFalling = false;
                SetVelocity(0, Velocity.y);
                return true;
            }

            if (UnityEngine.Random.value > frictionFactor)
            {
                bool successAdjacent = IterateOverDispersion(cellSpace, GetPositionX(), GetPositionY(), dispersion, previousX, previousY);
                if (!successAdjacent)
                {
                    isFreeFalling = false;
                    SetVelocity(0, Velocity.y);
                    return true;
                }
            }

            isFreeFalling = false;
            SetVelocity(0, Velocity.y);
            MoveTo(cellSpace, previousX, previousY);
            return true;
        }
        else if (neighbour is Gas)
        {
            if (isFinal)
            {
                SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX, newY);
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

    // This function describes how a liquid disperses from one point 
    // to another based on it's dispersion rate.
    private bool IterateOverDispersion(CellSpace cellSpace, int startX, int startY, int distance, int previousX, int previousY)
    {
        if (isFreeFalling) return false;
        int xModifier = distance < 0 ? -1 : 1;
        int prevX = previousX;
        int prevY = previousY;

        for (int x = 0; x <= Math.Abs(distance); x++)
        {
            int newX = startX + (x * xModifier);
            Particle neighbor = cellSpace.GetParticleAt(newX, startY);
            if (neighbor == null) return true;
            //if (newX == startX) continue;

            bool performedAction = ActOnOtherParticles(cellSpace, neighbor);
            if (performedAction) return false;


            bool isLast = x == Math.Abs(distance);
            bool isFirst = x == 0;
            // If a particle in the travel path of this dispersion function
            // is empty space then we set our last valid position to the position
            // of that particle. We do not actually move ourselfs unless we reach
            // the last iteration or we collide with another particle.
            if (neighbor is EmptySpace)
            {
                if (isLast)
                {
                    SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX, startY);
                    
                    // When we set our x velocity to the direction of flow of the liquid,
                    // it makes the liquid look like it retained the energy from flowing.
                    SetVelocity(xModifier, Velocity.y);
                    return false;
                }
                prevX = newX;
                prevY = startY;
            }
            else if (neighbor is Liquid)
            {
                Liquid lNeighbour = (Liquid) neighbor;
                if (isLast)
                {
                    // This allows for liquids that are underneath other because they have 
                    // a lower density to still flow and disperse correctly.
                    if (CompareDensities(lNeighbour))
                    {
                        SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX, startY);
                        return false;
                    }
                }
            }
            else if (neighbor is Solid)
            {
                if (isFirst)
                {
                    return true;
                }
                MoveTo(cellSpace, prevX, prevY);
                return false;
            }
        }
        SetVelocity(0, Velocity.y);
        return true;
    }
    private bool TrySetParticleFreeFalling(Particle particle)
    {
        particle.SetFreefalling(UnityEngine.Random.value > particle.inertialResistance || particle.isFreeFalling);
        return particle.isFreeFalling;
    }

    // This function return true if the density of this 
    // liquid is greater than the density of the neighbour
    // we are comparing with and vise versa.
    private bool CompareDensities(Liquid neighbour)
    {
        return Density > neighbour.Density;
    }
}
