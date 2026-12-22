using System;

public abstract class Gas : Particle
{
    // IMPORTANT \\ 
    // The same explanations for these variables and for
    // most of these functions can be found in the Liquid class.

    public int Density { get; protected set; }
    public int DispersionRate { get; protected set; }

    public Gas(int x, int y) : base(x, y)
    {
        SetVelocity(0, 2);
    }


    public override void Step(CellSpace cellSpace)
    {
        if (Velocity.y != 2) SetVelocity(Velocity.x, 2);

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
 
        for (int i = 1; i <= longestSideXorY; i++)
        {
            shorterSideIncrease = (int)Math.Round(i * gradient);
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
            if (neighbor == null) return;
            bool blocked = PerformOnNeighbouringParticle(cellSpace, neighbor, previousX, previousY, newX, newY, i == longestSideXorY, false);
            if (blocked)
            {
                break;
            }
            previousX = newX;
            previousY = newY;
        }
        ApplyHeatToNeighbors(cellSpace);
        ModifyColor();
        CheckLifeTime(cellSpace);
        TakeEffectsDamage(cellSpace);
    
        if (onFire)
        {
            cellSpace.ReportActivityToChunk(GetPositionX(), GetPositionY()); 
        }
    }
    protected override bool PerformOnNeighbouringParticle(CellSpace cellSpace, Particle neighbour, int previousX, int previousY, int newX, int newY, bool isFinal, bool recursive)
    {
        bool performedAction = ActOnOtherParticles(cellSpace, neighbour);
        if (performedAction) return true;

        if (neighbour is EmptySpace)
        {
            if (isFinal)
            {
                MoveTo(cellSpace, newX, newY);
            }
            else
            {
                return false;
            }
        }
        else if (neighbour is Gas)
        {
            Gas gas = (Gas)neighbour;
            if (CompareDensities(gas))
            {
                SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX, newY);
                return false;
            }
            if (isFinal)
            {
                MoveTo(cellSpace, previousX, previousY);
                return true;
            }

            int additionalX = UnityEngine.Random.value >= 0.5 ? 1 : -1;
            SetVelocity(0, Velocity.y);
            int dispersion = additionalX * (UnityEngine.Random.value > 0.5 ? DispersionRate + 2 : DispersionRate - 1);

            Particle diagNeibour = cellSpace.GetParticleAt(newX + additionalX, newY);
            if (diagNeibour is EmptySpace)
            {
                MoveTo(cellSpace, newX + additionalX, newY);
            }

            bool successDiagonal = IterateOverDispersion(cellSpace, GetPositionX() + additionalX, GetPositionY() + 1, dispersion, previousX, previousY);
            if (!successDiagonal)
            {
                return true;

            }
            bool success = IterateOverDispersion(cellSpace, GetPositionX() + additionalX, GetPositionY(), dispersion, previousX, previousY);
            if (!success)
            {
                return true;
            }


            MoveTo(cellSpace, previousX, previousY);
            return true;
        }
        else if (neighbour is Solid)
        {
            if (isFinal)
            {
                MoveTo(cellSpace, previousX, previousY);
                return true;
            }

            int additionalX = UnityEngine.Random.value >= 0.5 ? 1 : -1;
            SetVelocity(0, Velocity.y);
            int dispersion = additionalX * (UnityEngine.Random.value > 0.5 ? DispersionRate + 2 : DispersionRate - 1);

            Particle diagNeibour = cellSpace.GetParticleAt(newX + additionalX, newY);
            if (diagNeibour is EmptySpace)
            {
                MoveTo(cellSpace, newX + additionalX, newY);
            }

            bool successDiagonal = IterateOverDispersion(cellSpace, GetPositionX() + additionalX, GetPositionY() + 1, dispersion, previousX, previousY);
            if (!successDiagonal)
            {
                return true;

            }
            bool success = IterateOverDispersion(cellSpace, GetPositionX() + additionalX, GetPositionY(), dispersion, previousX, previousY);
            if (!success)
            {
                return true;
            }


            MoveTo(cellSpace, previousX, previousY);
            return true;
        }
        else if (neighbour is Liquid)
        {
            MoveTo(cellSpace, previousX, previousY);
            SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX, newY);
            return true;
        }
        return false;
    }


    private bool IterateOverDispersion(CellSpace cellSpace, int startX, int startY, int distance, int previousX, int previousY)
    {
        int xModifier = distance < 0 ? -1 : 1;
        int prevX = previousX;
        int prevY = previousY;

        for (int x = 1; x <= Math.Abs(distance); x++)
        {
            int newX = startX + (x * xModifier);
            Particle neighbor = cellSpace.GetParticleAt(newX, startY);
            if (neighbor == null) return true;

            bool performedAction = ActOnOtherParticles(cellSpace, neighbor);
            if (performedAction) return false;


            bool isLast = x == Math.Abs(distance);
            bool isFirst = x == 1;
            if (neighbor is EmptySpace)
            {
                if (isLast)
                {
                    SwapPositions(cellSpace, GetPositionX(), GetPositionY(), newX, startY);
                    return false;
                }
                prevX = newX;
                prevY = startY;
            }
            else if (neighbor is Gas)
            {
                Gas gNeighbour = (Gas)neighbor;
                if (isLast)
                {
                    if (CompareDensities(gNeighbour))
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
        return true;
    }
    private bool CompareDensities(Gas neighbour)
    {
        return Density > neighbour.Density && UnityEngine.Random.value > 0.6;
    }
}