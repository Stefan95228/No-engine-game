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
}
        
        
       
    
    
    
    
    
    
        
        
    

   

