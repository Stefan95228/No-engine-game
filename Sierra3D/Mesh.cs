namespace Sierra3D;

public class Mesh
{
    public Vec3[] Vertices;
    public int[,] Triangles;

    public Mesh(Vec3[] vertices, int[,] triangles)
    {
        Vertices = vertices;
        Triangles = triangles;

      
    }
    
    public static Mesh CreateShip()
    {
        Vec3[] v =
        {
            new Vec3(0f, 0f, 1.5f), new Vec3(-1.4f, -0.15f, -0.8f), new Vec3(1.4f, -0.15f, -0.8f),
            new Vec3(0f, 0.45f, -0.3f), new Vec3(0f, -0.25f, -0.6f), new Vec3(0f, 0.05f, -0.9f)
        };

        int[,] t =
        {
            { 0, 1, 3 }, { 0, 3, 2 }, { 0, 4, 1 }, { 0, 2, 4 }, { 1, 5, 3 }, { 3, 5, 2 }, { 4, 5, 1 }, { 2, 5, 4 }
        };

        return new Mesh(v, t);

    }

    public static Mesh CreateLaser()
    {
       
        

        Vec3[] v = 
            { 
                new Vec3(0f, 0f, 0.7f), new Vec3(0f, 0f, -0.7f), new Vec3(-0.06f, 0.06f, 0f), 
                new Vec3(0.06f, 0.06f, 0f), new Vec3(0.06f, -0.06f, 0f), new Vec3(-0.06f, -0.06f, 0f)
            };
        int[,] t =
        {
            { 0, 2, 3 }, { 0, 3, 4 }, { 0, 4, 5 }, { 0, 5, 2 }, { 1, 3, 2 }, { 1, 4, 3 }, { 1, 5, 4 }, { 1, 2, 5 }
        };
        return new Mesh(v, t);
    }

    public static Mesh CreateAsteroids()
    {
        Vec3[] v =
        {
            new Vec3(0f, 1.1f, 0f), new Vec3(0f, -1.0f, 0f), new Vec3(-1.0f, 0.1f, 0.2f), new Vec3(0.15f, -0.1f, 1.05f),
            new Vec3(1.05f, 0.15f, -0.15f), new Vec3(-0.1f, -0.05f, -1.0f)
        };
        int[,] t = 
        {
            { 0, 3, 2 },  { 0, 4, 3 }, { 0, 5, 4 }, { 0, 2, 5 }, 
            { 1, 2, 3 }, { 1, 3, 4 }, { 1, 4, 5 }, { 1, 5, 2 } 
        };
        return new Mesh(v, t);
    }

    public static Mesh CreateEnemyShip()
    {
        Vec3[] v =
        {
            new Vec3(0f, 0f, -1.4f), new Vec3(-1.35f, 0.1f, 0.6f), new Vec3(1.35f, 0.1f, 0.6f),
            new Vec3(0f, 0.4f, 0.3f), new Vec3(0f, -0.3f, 0.4f), new Vec3(0f, 0f, 0.9f)
        };
        int[,] t =
        {
            { 0, 3, 1 }, { 0, 2, 3 }, { 0, 1, 4 }, { 0, 4, 2 }, 
            { 1, 3, 5 }, { 3, 2, 5 }, { 4, 1, 5 }, { 2, 4, 5 }
        };
        return new Mesh(v, t);
    }

    public static Mesh CreatePowerUp()
    {
        Vec3[] v = 
        {
            new Vec3(0f, 0.55f, 0f), new Vec3(0f, -0.55f, 0f), new Vec3(0f, 0f, -0.55f), 
            new Vec3(0.55f, 0f, 0f), new Vec3(0f, 0f, 0.55f), new Vec3(-0.55f, 0f, 0f)
        };
        int[,] t =
        {
            {0, 2, 3}, {0, 3, 4}, {0, 4, 5}, {0, 5, 2}, 
            {1, 3, 2}, {1, 4, 3}, {1, 5, 4}, {1, 2, 5}
        };
        return new Mesh(v, t);
    }

    public static Mesh CreateBoss()
    {
        Vec3[] v =
        {
            new Vec3(0f, 0f, -1.6f), new Vec3(-2.2f, 0.1f, 0.2f), new Vec3(2.2f, 0.1f, 0.2f),
            new Vec3(-2.6f, -0.2f, 1.2f), new Vec3(2.6f, -0.2f, 1.2f), new Vec3(0f, 0.75f, 0.4f),
            new Vec3(0f, -0.55f, 0.5f), new Vec3(0f, 0.1f, 1.5f)
        };
        int[,] t =
        {
            { 0, 5, 1 }, { 0, 2, 5 }, { 0, 1, 6 }, { 0, 6, 2 }, { 1, 5, 3 }, { 5, 2, 4 }, { 6, 1, 3 }, { 2, 6, 4 },
            { 3, 5, 7 }, { 5, 4, 7 }, { 6, 3, 7 }, { 4, 6, 7 }
        };
        return new Mesh(v, t);
    }
}