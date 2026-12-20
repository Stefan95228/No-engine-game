namespace Sierra3D;

public struct PowerUp
{
    public Vec3 Pos;
    public int Type;
    public float RotY;

    public PowerUp(Vec3 pos, int type)
    {
        Pos = pos;
        Type = type;
        RotY = 0f;
    }
}