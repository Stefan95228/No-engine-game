namespace Sierra3D;



public struct Vec3
{
    public float X;
    public float Y;
    public float Z;

    public Vec3(float x, float y, float z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public Vec3 RotateY(float angle)
    {
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        float newX = X * cos - Z * sin;
        float newZ = X * sin + Z * cos;
        return new Vec3(newX, Y, newZ);
    }

    public Vec3 RotateX(float angle)
    {
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);

        float newY = Y * cos - Z * sin;
        float newZ = Y * sin + Z * cos;
        return new Vec3(X, newY, newZ);

    }

    public Vec3 RotateZ(float angle)
    {
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);

        float newX = X * cos - Y * sin;
        float newY = X * sin + Y * cos;
        return new Vec3(newX, newY, Z);
    }

    public static Vec3 operator -(Vec3 a, Vec3 b)
    {
        return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    }

    public static Vec3 Cross(Vec3 a, Vec3 b)
    {
        return new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    }

    public static float Dot(Vec3 a, Vec3 b)
    {
        return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    }

    public Vec3 Normalize()
    {
        float len = MathF.Sqrt(X * X + Y * Y + Z * Z);

        if (len > 0.0001f)
        {
            return new Vec3(X / len, Y / len, Z / len);
        }

        return new Vec3(0, 0, 0);
    }

    public static float Distance(Vec3 a, Vec3 b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        float dz = a.Z - b.Z;
        return MathF.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}
        
        
       
    
    
    
    
    
    
        
        
    

   

