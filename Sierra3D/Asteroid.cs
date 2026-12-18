namespace Sierra3D;

public struct Asteroid
{
    public Vec3 Pos;
    public Vec3 Rot;
    public Vec3 RotSpeed;
    public float Speed;

    public Asteroid(Vec3 pos, Vec3 rot, Vec3 rotSpeed, float speed)
    {
        Pos = pos;
        Rot = rot;
        RotSpeed = rotSpeed;
        Speed = speed;
    }
}