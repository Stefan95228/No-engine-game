namespace Sierra3D;

public struct Enemy
{
    public Vec3 Pos;
    public float BaseX;
    public float Phase;
    public float Speed;
    public float HitFlash;
    public float FireTimer;
    public int Hp;

    public Enemy(Vec3 pos, float baseX, float phase, float speed, int hp)
    {
        Pos = pos;
        BaseX = baseX;
        Phase = phase;
        Speed = speed;
        Hp = hp;
        HitFlash = 0f;
        FireTimer = 0.80f;
    }
}