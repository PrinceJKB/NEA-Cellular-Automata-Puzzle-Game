public class Spout
{
    public int PositionX { get; private set; }
    public int PositionY { get; private set; }
    public ParticleType ParticleType { get; private set; }
    public int VelocityX { get; private set; }
    public int VelocityY { get; private set; }
    public int SpawnRate { get; private set; }
    public float Delay { get; private set; }
    public float Duration { get; private set; }

    private int frameCounter = 0;


    public Spout(int positionX, int positionY, ParticleType particleType, int velocityX = -1, int velocityY = -1, int spawnRate = 1, float delay = 0f, float duration = -1f)
    {
        PositionX = positionX;
        PositionY = positionY;
        ParticleType = particleType;
        VelocityX = velocityX;
        VelocityY = velocityY;
        SpawnRate = spawnRate < 1 ? 1 : spawnRate;
        Delay = delay < 0f ? 0f : delay;
        Duration = duration;
    }

    public void Execute(CellSpace cellSpace, float spoutElapsedTime)
    {
        if (spoutElapsedTime < Delay) return;

        float activeTime = spoutElapsedTime - Delay;
        if (Duration >= 0f && activeTime > Duration) return;

        frameCounter++;
        if (frameCounter < SpawnRate) return;
        frameCounter = 0;

        int randPosX = UnityEngine.Random.Range(-2, 3);
        int randPosY = UnityEngine.Random.Range(-2, 1);
        Particle particle = cellSpace.GetParticleAt(PositionX + randPosX, PositionY + randPosY);
        if (particle == null || particle is not EmptySpace)
        {
            Particle particleNormal = cellSpace.GetParticleAt(PositionX, PositionY);
            if (particleNormal == null || particleNormal is not EmptySpace)
            {
                return;
            }
            else
            {
                Particle instance1 = cellSpace.SpawnParticleByType(ParticleType, PositionX, PositionY);
                if (VelocityX != -1 && VelocityY != -1)
                {
                    instance1.SetVelocity(VelocityX, VelocityY);
                }
                return;

            }
        }
        Particle instance2 = cellSpace.SpawnParticleByType(ParticleType, PositionX + randPosX, PositionY + randPosY);
        if (VelocityX != -1 && VelocityY != -1)
        {
            instance2.SetVelocity(VelocityX, VelocityY);
        }
    }

    public void ResetFrameCounter()
    {
        frameCounter = 0;
    }
}
