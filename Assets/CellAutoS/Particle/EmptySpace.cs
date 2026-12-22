// The 2D array of particles stored in CellSpace does not populate 
// empty cells with the EmptySpace class. More can be read in the 
// GetParticle() function in CellSpace.
public class EmptySpace : Particle
{
    public static EmptySpace emptySpace = new EmptySpace(0, 0);
    public EmptySpace(int x, int y) : base(x, y)
    {
    }
    
    public override void Step(CellSpace cellSpace)
    {
        throw new System.NotImplementedException();
    }

    protected override bool PerformOnNeighbouringParticle(CellSpace cellSpace, Particle neighbour, int previousX, int previousY, int newX, int newY, bool isFinal, bool recursive)
    {
        throw new System.NotImplementedException();
    }
}