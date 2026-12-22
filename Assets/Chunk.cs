public class Chunk
{
    public static int Size = 32;

    public bool ShouldStep { get; private set; } = true;
    public bool ShouldStepNextFrame { get; private set; } = true;
    public (int, int) TopLeft { get; private set; }
    public (int, int) BottomRight { get; private set; }

    public Chunk((int, int) topLeft, (int, int) bottomRight)
    {
        this.TopLeft = topLeft;
        this.BottomRight = bottomRight;
    }

    public void ProcessChunkAndReset()
    {
        ShouldStep = ShouldStepNextFrame;
        ShouldStepNextFrame = false;
    }
    public void SetShouldStepNextFrame(bool value)
    {
        ShouldStepNextFrame = value;
    }
}