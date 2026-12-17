using UnityEngine;
using static ThemeFx;

/// <summary>Spore Valley's village, rotating saucer and beam.</summary>
internal sealed class HorizonModel
{
    private readonly Transform root;
    private readonly Material paint;
    private readonly Mesh structure;
    private Mesh moving, volume;
    private Transform mobile;
    private Material light;
    private PropMesh m;
    private static readonly int Seconds = Shader.PropertyToID("_Seconds");

    public HorizonModel(ThemeFx fx, Transform parent)
    {
        root = new GameObject(fx.world + " focus").transform;
        root.SetParent(parent, false);
        root.localPosition = new(0, -31.06f, 700);
        root.localScale = Vector3.one * 7.5f;
        paint = new Material(Resources.Load<Shader>("WallRushHorizon"));
        paint.SetColor("_Mist", fx.mist);
        m = new PropMesh();
        Village();
        structure = m.Build(fx.world + " sculpture");
        GameJuice.NewMesh("Architecture", root, structure, paint, 0);
        structure.UploadMeshData(true);
        m = null;
    }

    public void Tick(float t)
    {
        paint.SetFloat(Seconds, t);
        if (mobile == null)
            return;
        mobile.localPosition = new(0.57f * Mathf.Sin(t * 0.73f), 8.71f + 0.34f * Mathf.Sin(t * 1.47f), 0);
        mobile.localRotation = Quaternion.Euler(0, t * 14, 0);
        light.color = new Color(0.78f, 1, 0.42f, 0.32f + 0.046f * Mathf.Sin(t * 2.64f));
    }

    public void Dispose()
    {
        Object.Destroy(structure);
        Object.Destroy(moving);
        Object.Destroy(volume);
        Object.Destroy(light);
        Object.Destroy(paint);
    }

    private void At(Vector3 p, float roll = 0) => m.Move(p.x, p.y, p.z, roll);

    private void Oval(Vector3 p, Vector3 r, int c, float glow = 0, int sides = 10, float roll = 0)
    {
        m.at = Matrix4x4.TRS(p, Quaternion.Euler(0, 0, roll), r);
        m.Ball(1, RGB(c), RGB(c), glow, sides);
    }

    private void Turn(int c, int n, float glow, params Vector2[] points) => m.Lathe(n, RGB(c), RGB(c), glow, points);

    private void Arch(Vector3 p, float inner, float outer, float depth, int count, int c, int trim)
    {
        At(p);
        for (int i = 0; i < count; i++)
        {
            float a = Mathf.PI * i / count, b = Mathf.PI * (i + 1) / count;
            bool key = i == count / 2;
            float r = inner - (key ? 0.36f : 0), R = outer + (key ? 0.48f : 0);
            float z = -depth * 0.5f - (key ? 0.41f : 0);
            Vector3 P(float angle, float radius, float d) => new(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, d);
            Vector3 A = P(a, r, z), B = P(b, r, z), C = P(b, R, z), D = P(a, R, z);
            Vector3 back = Vector3.forward * depth;
            Color stone = RGB(c) * (0.95f + 0.055f * Mathf.Sin(i * 3.9f)), edge = RGB(trim);
            m.Quad(A, B, C, D, stone, stone, 0.17f);
            m.Quad(A + back, D + back, C + back, B + back, stone, stone, 0);
            m.Quad(A, A + back, B + back, B, stone * 0.51f, stone * 0.64f, 0);
            m.Quad(D, C, C + back, D + back, edge, edge, 0);
            m.Quad(D, D + back, A + back, A, stone, stone, 0);
            m.Quad(B, B + back, C + back, C, stone, stone, 0);
            m.Quad(A, B, P(b, r + 0.38f, z - 0.16f), P(a, r + 0.38f, z - 0.16f), edge, edge, 0.25f);
            m.Quad(P(a, r + 0.38f, z - 0.16f), P(b, r + 0.38f, z - 0.16f), P(b, r + 0.61f, z), P(a, r + 0.61f, z), stone, stone, 0);
        }
    }

    private void Village()
    {
        for (int s = -1; s <= 1; s += 2)
        {
            float x = 12.5f * s;
            At(new(x, 0, 3));
            Turn(0x23736a, 10, 0, new(4.6f, -0.74f), new(4.71f, 2.33f), new(3.5f, 7.24f), new(2.78f, 8.47f));
            Turn(0x1d4c54, 10, 0, new(5.82f, 7.14f), new(5.43f, 8.76f), new(2.32f, 12.41f), new(0, 13.62f));
            Turn(0x539b55, 10, 0.28f, new(5.83f, 7.12f), new(5.77f, 7.42f));
            Oval(new(x, 2.44f, -1.54f), new(2.06f, 3.87f, 0.88f), 0x092338);
            Arch(new(x, 3.48f, -1.6f), 1.91f, 2.41f, 0.76f, 9, 0x52a76b, 0x9abd53);
            for (int j = -1; j <= 1; j++)
                Oval(new(x + j * 1.85f, 8.43f, -1.82f + j * j * 0.43f), new(0.34f, 0.47f, 0.47f), 0xb9ff65, 0.93f, 6);
            for (int j = 0; j < 3; j++)
            {
                float u = s * (16.1f + 1.73f * j);
                m.at = Matrix4x4.identity;
                m.Tube(7, 0.77f, 0.24f, RGB(0x186356), RGB(0x186356), 0, new(u, 0, 2), new(u + s * 0.91f, 7.2f, 1),
                       new(u - 2 * s, 10.35f + j * 2, 0));
                Oval(new(u - 2 * s, 10.35f + j * 2, 0), new(0.88f, 1.72f, 1.02f), 0x76dd65, 0.68f, 7, 16 * s);
            }
        }
        var body = m;
        m = new PropMesh();
        Turn(0x162238, 24, 0, new(0, -1.09f), new(3.82f, -0.84f), new(7.44f, 0), new(7.2f, 0.41f), new(4.52f, 1.31f), new(0, 1.31f));
        Turn(0x3dafa4, 24, 0.31f, new(7.43f, 0), new(7.36f, 0.17f));
        Turn(0x89fa34, 16, 1, new(0, -1.26f), new(2.21f, -1.21f), new(2.52f, -0.98f));
        Oval(new(0, 1.19f, 0), new(3.42f, 1.87f, 3.42f), 0x17586a, 0.23f, 14);
        At(Vector3.zero);
        Turn(0x58c4ab, 20, 0.35f, new(3.76f, 1.2f), new(3.58f, 1.5f));
        for (int j = 0; j < 18; j++)
        {
            float a = 2 * Mathf.PI * j / 18;
            Oval(new(6.08f * Mathf.Sin(a), 0.81f, 6.08f * Mathf.Cos(a)), new(0.37f, 0.18f, 0.34f), j % 3 == 0 ? 0xffd858 : 0xaeff57, 1, 6);
        }
        moving = m.Build("Survey saucer");
        mobile = GameJuice.NewMesh(moving.name, root, moving, paint, 0).transform;
        moving.UploadMeshData(true);
        m = body;
        light = new Material(Resources.Load<Shader>("WallRushFx"));
        var cone = new PropMesh();
        for (int j = 0; j < 3; j++)
            cone.Lathe(18, RGB(0x78ad29), RGB(0xb6fc51), 0.27f, new(5.71f - j * 1.29f, -10), new(1.83f - j * 0.43f, -1.13f));
        volume = cone.Build("Tractor cone");
        GameJuice.NewMesh("Tractor beam", mobile, volume, light, 1);
        volume.UploadMeshData(true);
    }
}
