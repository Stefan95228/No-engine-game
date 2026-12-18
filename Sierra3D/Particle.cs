namespace Sierra3D;

public struct Particle
{
    public Vec3 Pos;
    public Vec3 Vel;
    public float Life;

    public Particle(Vec3 pos, Vec3 vel, float life)
    {
        Pos = pos;
        Vel = vel;
        Life = life;
    }
}