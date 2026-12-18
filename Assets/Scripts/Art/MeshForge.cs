using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 程序化建模库：不依赖任何外部模型文件，用代码生成低多边形但结构完整的网格。
/// 全部网格带顶点色（用于渐变、暗部、青苔等细节），可直接被 Fish/StylizedLit 着色。
/// </summary>
public static class MeshForge
{
    // ======================= 顶点缓冲 =======================

    public class Buf
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<int> T = new List<int>();
        public Color col = Color.white;

        public int Add(Vector3 p, Vector2 uv)
        {
            V.Add(p); UV.Add(uv); C.Add(col);
            return V.Count - 1;
        }

        public int Add(Vector3 p, Vector2 uv, Color c)
        {
            V.Add(p); UV.Add(uv); C.Add(c);
            return V.Count - 1;
        }

        public void Tri(int a, int b, int c)
        {
            T.Add(a); T.Add(b); T.Add(c);
        }

        public void Quad(int a, int b, int c, int d)
        {
            Tri(a, b, c);
            Tri(a, c, d);
        }

        /// <summary>复制整体并反向绕序，用于薄片（水草、鳍、水母）双面可见。</summary>
        public void MakeDoubleSided()
        {
            int n = V.Count;
            for (int i = 0; i < n; i++)
            {
                V.Add(V[i]); UV.Add(UV[i]); C.Add(C[i]);
            }
            int tn = T.Count;
            for (int i = 0; i < tn; i += 3)
            {
                T.Add(T[i] + n);
                T.Add(T[i + 2] + n);
                T.Add(T[i + 1] + n);
            }
        }

        public Mesh ToMesh(string name, bool flat = false)
        {
            var mesh = new Mesh();
            mesh.name = name;

            if (flat)
            {
                var fv = new List<Vector3>();
                var fuv = new List<Vector2>();
                var fc = new List<Color>();
                var fn = new List<Vector3>();
                var ft = new List<int>();

                for (int i = 0; i < T.Count; i += 3)
                {
                    Vector3 a = V[T[i]], b = V[T[i + 1]], c = V[T[i + 2]];
                    Vector3 nor = Vector3.Cross(b - a, c - a).normalized;
                    int baseIdx = fv.Count;
                    fv.Add(a); fv.Add(b); fv.Add(c);
                    fuv.Add(UV[T[i]]); fuv.Add(UV[T[i + 1]]); fuv.Add(UV[T[i + 2]]);
                    fc.Add(C[T[i]]); fc.Add(C[T[i + 1]]); fc.Add(C[T[i + 2]]);
                    fn.Add(nor); fn.Add(nor); fn.Add(nor);
                    ft.Add(baseIdx); ft.Add(baseIdx + 1); ft.Add(baseIdx + 2);
                }

                mesh.SetVertices(fv);
                mesh.SetUVs(0, fuv);
                mesh.SetColors(fc);
                mesh.SetNormals(fn);
                mesh.SetTriangles(ft, 0);
            }
            else
            {
                mesh.SetVertices(V);
                mesh.SetUVs(0, UV);
                mesh.SetColors(C);
                mesh.SetTriangles(T, 0);
                mesh.RecalculateNormals();
            }

            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // ======================= 基础工具 =======================

    static float Hash(int seed, int i)
    {
        System.Random r = new System.Random(seed * 7919 + i * 104729);
        return (float)r.NextDouble();
    }

    static float Fbm(float x, float y, float z, int octaves = 4)
    {
        float sum = 0f, amp = 0.5f, freq = 1f;
        for (int i = 0; i < octaves; i++)
        {
            sum += (Mathf.PerlinNoise(x * freq + 31.7f * i, y * freq + z * 0.37f + 11.3f * i) - 0.5f) * 2f * amp;
            freq *= 2.03f;
            amp *= 0.5f;
        }
        return sum;
    }

    static Color Lerp3(Color a, Color b, Color c, float t)
    {
        return t < 0.5f ? Color.Lerp(a, b, t * 2f) : Color.Lerp(b, c, (t - 0.5f) * 2f);
    }

    // ======================= 球 / 岩石 / 鹅卵石 =======================

    static void IcosphereData(int subdiv, List<Vector3> verts, List<int> tris)
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        verts.Clear();
        tris.Clear();
        verts.Add(new Vector3(-1, t, 0).normalized);
        verts.Add(new Vector3(1, t, 0).normalized);
        verts.Add(new Vector3(-1, -t, 0).normalized);
        verts.Add(new Vector3(1, -t, 0).normalized);
        verts.Add(new Vector3(0, -1, t).normalized);
        verts.Add(new Vector3(0, 1, t).normalized);
        verts.Add(new Vector3(0, -1, -t).normalized);
        verts.Add(new Vector3(0, 1, -t).normalized);
        verts.Add(new Vector3(t, 0, -1).normalized);
        verts.Add(new Vector3(t, 0, 1).normalized);
        verts.Add(new Vector3(-t, 0, -1).normalized);
        verts.Add(new Vector3(-t, 0, 1).normalized);

        int[] f =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
            1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };
        tris.AddRange(f);

        for (int s = 0; s < subdiv; s++)
        {
            var cache = new Dictionary<long, int>();
            var nt = new List<int>(tris.Count * 4);

            System.Func<int, int, int> mid = (i0, i1) =>
            {
                long key = i0 < i1 ? ((long)i0 << 32) + i1 : ((long)i1 << 32) + i0;
                if (cache.TryGetValue(key, out int idx)) return idx;
                Vector3 m = (verts[i0] + verts[i1]).normalized;
                verts.Add(m);
                idx = verts.Count - 1;
                cache[key] = idx;
                return idx;
            };

            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                int ab = mid(a, b), bc = mid(b, c), ca = mid(c, a);
                nt.Add(a); nt.Add(ab); nt.Add(ca);
                nt.Add(b); nt.Add(bc); nt.Add(ab);
                nt.Add(c); nt.Add(ca); nt.Add(bc);
                nt.Add(ab); nt.Add(bc); nt.Add(ca);
            }
            tris.Clear();
            tris.AddRange(nt);
        }
    }

    public static Mesh Sphere(string name, float radius, int subdiv = 2, Color? color = null)
    {
        var vs = new List<Vector3>();
        var ts = new List<int>();
        IcosphereData(subdiv, vs, ts);
        var b = new Buf();
        b.col = color ?? Color.white;
        foreach (var v in vs) b.Add(v * radius, Vector2.zero);
        b.T.AddRange(ts);
        return b.ToMesh(name);
    }

    /// <summary>低多边形岩石：多倍频噪声位移 + 平直法线 + 底部压暗、顶部青苔。</summary>
    public static Mesh Rock(int seed, float radius, int subdiv = 2, Color? rockColor = null, Color? mossColor = null)
    {
        var vs = new List<Vector3>();
        var ts = new List<int>();
        IcosphereData(subdiv, vs, ts);
        float off = Hash(seed, 1) * 100f;

        for (int i = 0; i < vs.Count; i++)
        {
            Vector3 p = vs[i];
            float n1 = Fbm(p.x * 1.4f + off, p.y * 1.4f, p.z * 1.4f + off, 4);
            float n2 = Fbm(p.x * 3.9f - off, p.y * 3.1f + off, p.z * 3.5f, 2);
            float scale = 1f + n1 * 0.30f + n2 * 0.09f;
            p *= radius * scale;
            p.y *= 0.72f + Hash(seed, 2) * 0.2f;
            vs[i] = p;
        }

        Color baseC = rockColor ?? new Color(0.55f, 0.58f, 0.56f);
        Color mossC = mossColor ?? new Color(0.36f, 0.50f, 0.33f);

        var b = new Buf();
        for (int i = 0; i < vs.Count; i++)
        {
            float h = Mathf.InverseLerp(-radius, radius, vs[i].y);
            Color c = Color.Lerp(baseC * 0.62f, baseC, h);
            float moss = Mathf.Clamp01((h - 0.55f) * 2.2f) * (0.45f + Hash(seed, i) * 0.55f);
            c = Color.Lerp(c, mossC, moss * 0.75f);
            b.Add(vs[i], new Vector2(vs[i].x * 0.3f, vs[i].z * 0.3f), c);
        }
        b.T.AddRange(ts);
        return b.ToMesh("Rock_" + seed, true);
    }

    public static Mesh Pebble(int seed, float radius)
    {
        var vs = new List<Vector3>();
        var ts = new List<int>();
        IcosphereData(1, vs, ts);
        float off = Hash(seed, 3) * 60f;
        for (int i = 0; i < vs.Count; i++)
        {
            Vector3 p = vs[i];
            p *= 1f + Fbm(p.x * 2.2f + off, p.y * 2.6f, p.z * 2.4f, 2) * 0.22f;
            p.y *= 0.52f;
            vs[i] = p * radius;
        }
        Color c = new Color(0.62f + Hash(seed, 7) * 0.12f, 0.58f + Hash(seed, 8) * 0.1f, 0.52f);
        var b = new Buf();
        foreach (var v in vs) b.Add(v, Vector2.zero, c * (0.85f + Hash(seed, 9) * 0.3f));
        b.T.AddRange(ts);
        return b.ToMesh("Pebble_" + seed, true);
    }

    // ======================= 鱼 =======================

    /// <summary>
    /// 程序化鱼：沿 Z 轴放样的椭圆截面（头朝 +Z），带背鳍/胸鳍/尾鳍/眼睛与腹部渐变。
    /// 顶点色把"背部深、腹部亮"和条纹直接烘进网格。
    /// </summary>
    public static Mesh Fish(int seed, float length,
        Color backColor, Color bellyColor, Color finColor,
        bool striped = true, bool longTail = false, int bodyShape = 0, bool spots = false)
    {
        var b = new Buf();
        var rnd = new System.Random(seed);

        int rings = 14;
        int sides = 12;
        float halfLen = length * 0.5f;

        // 体型：0 标准 / 1 修长 / 2 圆胖 / 3 扁宽
        float shapeW = 1f, shapeH = 1f;
        switch (bodyShape)
        {
            case 1: shapeW = 0.78f; shapeH = 0.90f; break;
            case 2: shapeW = 1.22f; shapeH = 1.25f; break;
            case 3: shapeW = 1.35f; shapeH = 0.72f; break;
        }

        System.Func<float, float> profile = (t) =>
        {
            // t: 0 = 尾柄, 1 = 吻端
            if (t < 0.22f) return Mathf.Lerp(0.10f, 0.92f, Mathf.SmoothStep(0f, 1f, t / 0.22f));
            if (t < 0.40f) return Mathf.Lerp(0.92f, 1.0f, (t - 0.22f) / 0.18f);
            return Mathf.Lerp(1.0f, 0.06f, Mathf.Pow((t - 0.40f) / 0.60f, 1.25f));
        };

        int[] ringStart = new int[rings + 1];
        var ringZ = new float[rings + 1];
        var ringW = new float[rings + 1];
        var ringH = new float[rings + 1];

        for (int r = 0; r <= rings; r++)
        {
            float t = r / (float)rings;
            float bodyH = profile(t) * length * 0.30f * shapeH;
            float bodyW = profile(t) * length * 0.115f * shapeW;
            float z = -halfLen + t * length;
            ringZ[r] = z;
            ringW[r] = bodyW;
            ringH[r] = bodyH;
            ringStart[r] = b.V.Count;

            for (int s = 0; s < sides; s++)
            {
                float ang = (s / (float)sides) * Mathf.PI * 2f;
                float x = Mathf.Cos(ang) * bodyW;
                float y = Mathf.Sin(ang) * bodyH;
                // 轻微腹部下垂
                if (y < 0) y *= 0.92f;

                float vNorm = (y / Mathf.Max(0.0001f, bodyH)) * 0.5f + 0.5f;
                Color c = Color.Lerp(bellyColor, backColor, Mathf.SmoothStep(0f, 1f, vNorm * vNorm));
                if (striped)
                {
                    float band = Mathf.Sin((t * 7.5f + 0.35f) * Mathf.PI);
                    c = Color.Lerp(c, backColor * 0.55f, Mathf.Clamp01(band) * 0.35f * Mathf.Clamp01(vNorm));
                }
                if (spots && Hash(seed, r * 31 + s) > 0.86f)
                {
                    c = Color.Lerp(c, backColor * 0.5f, 0.55f);
                }
                b.Add(new Vector3(x, y, z), new Vector2(s / (float)sides, t), c);
            }
        }

        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int s2 = (s + 1) % sides;
                int a = ringStart[r] + s;
                int bb = ringStart[r] + s2;
                int c = ringStart[r + 1] + s2;
                int d = ringStart[r + 1] + s;
                b.Quad(a, bb, c, d);
            }
        }

        // 头部封口
        int headCenter = b.Add(new Vector3(0, 0, halfLen + length * 0.012f), new Vector2(0.5f, 1f), backColor);
        for (int s = 0; s < sides; s++)
        {
            int s2 = (s + 1) % sides;
            b.Tri(ringStart[rings] + s, ringStart[rings] + s2, headCenter);
        }

        // 尾鳍（竖直双层薄片，分叉）
        b.col = finColor;
        float tailDrop = longTail ? 0.42f : 0.30f;
        float tailSpan = length * tailDrop;
        float tailBack = -halfLen - length * (longTail ? 0.16f : 0.09f);
        Vector3 ta = new Vector3(0, tailSpan * 0.55f, tailBack);
        Vector3 tb = new Vector3(0, tailSpan, tailBack * 0.72f);
        Vector3 tc = new Vector3(0, -tailSpan, tailBack * 0.72f);
        Vector3 td = new Vector3(0, -tailSpan * 0.55f, tailBack);
        Vector3 te = new Vector3(0, 0, -halfLen + length * 0.02f);
        int i0 = b.Add(ta, new Vector2(0, 1));
        int i1 = b.Add(tb, new Vector2(0, 0));
        int i2 = b.Add(tc, new Vector2(1, 0));
        int i3 = b.Add(td, new Vector2(1, 1));
        int i4 = b.Add(te, new Vector2(0.5f, 0.5f));
        b.Tri(i0, i1, i4);
        b.Tri(i1, i2, i4);
        b.Tri(i2, i3, i4);
        b.Tri(i3, i0, i4);

        // 背鳍
        float dorsalBase = length * 0.06f;
        Vector3 d0 = new Vector3(0, length * 0.30f, halfLen * 0.35f);
        Vector3 d1 = new Vector3(0, length * 0.30f, -halfLen * 0.35f);
        Vector3 d2 = new Vector3(0, length * 0.30f + dorsalBase * 2.4f, -halfLen * 0.05f);
        int j0 = b.Add(d0, new Vector2(0, 0));
        int j1 = b.Add(d1, new Vector2(1, 0));
        int j2 = b.Add(d2, new Vector2(0.5f, 1));
        b.Tri(j0, j2, j1);

        // 臀鳍
        Vector3 v0 = new Vector3(0, -length * 0.24f, -halfLen * 0.25f);
        Vector3 v1 = new Vector3(0, -length * 0.24f, -halfLen * 0.62f);
        Vector3 v2 = new Vector3(0, -length * 0.24f - dorsalBase * 1.4f, -halfLen * 0.42f);
        int k0 = b.Add(v0, new Vector2(0, 0));
        int k1 = b.Add(v1, new Vector2(1, 0));
        int k2 = b.Add(v2, new Vector2(0.5f, 1));
        b.Tri(k0, k1, k2);

        // 胸鳍（左右各一）
        for (int side = -1; side <= 1; side += 2)
        {
            float zf = halfLen * 0.32f;
            Vector3 p0 = new Vector3(side * length * 0.10f, -length * 0.04f, zf);
            Vector3 p1 = new Vector3(side * length * 0.30f, -length * 0.16f, zf - length * 0.16f);
            Vector3 p2 = new Vector3(side * length * 0.13f, -length * 0.20f, zf + length * 0.06f);
            int a0 = b.Add(p0, new Vector2(0, 0));
            int a1 = b.Add(p1, new Vector2(1, 0));
            int a2 = b.Add(p2, new Vector2(0.5f, 1));
            if (side > 0) b.Tri(a0, a1, a2);
            else b.Tri(a0, a2, a1);
        }

        // 眼睛
        float eyeT = 0.86f;
        float eyeH = profile(eyeT) * length * 0.30f * 0.42f;
        float eyeZ = -halfLen + eyeT * length;
        float eyeR = length * 0.030f;
        for (int side = -1; side <= 1; side += 2)
        {
            float eyeW = profile(eyeT) * length * 0.115f * 0.72f;
            AddSphere(b, new Vector3(side * eyeW, eyeH, eyeZ), eyeR, new Color(0.05f, 0.06f, 0.07f));
        }

        b.MakeDoubleSided(); // 鳍是薄片，双面可见（鱼身对称，重复无副作用但保证鳍可见）
        var mesh = b.ToMesh("Fish_" + seed);
        mesh.MarkDynamic();
        return mesh;
    }

    static void AddSphere(Buf b, Vector3 center, float radius, Color c, int subdiv = 1)
    {
        var vs = new List<Vector3>();
        var ts = new List<int>();
        IcosphereData(subdiv, vs, ts);
        Color old = b.col;
        b.col = c;
        int start = b.V.Count;
        foreach (var v in vs) b.Add(center + v * radius, Vector2.zero);
        for (int i = 0; i < ts.Count; i++) b.T.Add(ts[i] + start);
        b.col = old;
    }

    // ======================= 水草 / 芦苇 / 海带 =======================

    public static Mesh KelpBlade(int seed, float height, float width, int segs = 9)
    {
        var b = new Buf();
        float bendPhase = Hash(seed, 4) * Mathf.PI * 2f;
        float bendAmp = 0.25f + Hash(seed, 5) * 0.55f;
        float twist = (Hash(seed, 6) - 0.5f) * 1.6f;
        float waveFreq = 5f + Hash(seed, 10) * 6f;

        Color root = new Color(0.20f, 0.37f, 0.20f);
        Color mid = new Color(0.30f, 0.62f, 0.30f);
        Color tip = new Color(0.66f, 0.88f, 0.42f);

        int prevL = -1, prevR = -1;

        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            float y = t * height;
            float ang = bendPhase + t * Mathf.PI * 0.85f;
            Vector3 center = new Vector3(Mathf.Cos(ang) * bendAmp * t * t * 1.4f, y,
                                         Mathf.Sin(ang) * bendAmp * t * t * 0.9f);

            float taper = Mathf.Sin(Mathf.Lerp(0.22f, 2.6f, t)) * (1f - t * 0.55f);
            float w = width * Mathf.Clamp(taper, 0.12f, 1.4f) * (1f + 0.18f * Mathf.Sin(t * waveFreq));

            float rot = twist * t;
            Vector3 right = new Vector3(Mathf.Cos(rot), 0f, Mathf.Sin(rot));
            Color c = Lerp3(root, mid, tip, Mathf.Pow(t, 1.35f));

            int l = b.Add(center - right * w * 0.5f, new Vector2(0f, t), c);
            int r = b.Add(center + right * w * 0.5f, new Vector2(1f, t), c);

            if (i > 0) b.Quad(prevL, prevR, r, l);
            prevL = l; prevR = r;
        }

        b.MakeDoubleSided();
        return b.ToMesh("Kelp_" + seed);
    }

    /// <summary>丛生水草：一簇多片从根部向外张开，蓬状，颜色三段渐变。</summary>
    public static Mesh KelpBush(int seed, float size, Color root, Color mid, Color tip)
    {
        var b = new Buf();
        var rnd = new System.Random(seed);
        int blades = 5 + rnd.Next(3);
        for (int blade = 0; blade < blades; blade++)
        {
            float a = blade / (float)blades * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.6f;
            float lean = 0.35f + (float)rnd.NextDouble() * 0.45f;
            float h = size * (0.6f + (float)rnd.NextDouble() * 0.5f);
            Vector3 dir = new Vector3(Mathf.Cos(a) * lean, 1f, Mathf.Sin(a) * lean).normalized;
            Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            int segs = 4;
            int prevL = -1, prevR = -1;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                Vector3 center = dir * (h * t) + Vector3.up * (h * t * t * 0.25f);
                float w = size * 0.16f * (1f - t * 0.6f);
                Color c = Lerp3(root, mid, tip, Mathf.Pow(t, 1.2f));
                int l = b.Add(center - side * w * 0.5f, new Vector2(0, t), c);
                int r = b.Add(center + side * w * 0.5f, new Vector2(1, t), c);
                if (i > 0) b.Quad(prevL, prevR, r, l);
                prevL = l; prevR = r;
            }
        }
        b.MakeDoubleSided();
        return b.ToMesh("Bush_" + seed);
    }

    /// <summary>圆叶水草：几片宽短圆钝的叶子，区别于长条海带。</summary>
    public static Mesh RoundLeafWeed(int seed, float height, Color root, Color tip)
    {
        var b = new Buf();
        var rnd = new System.Random(seed);
        int leaves = 2 + rnd.Next(2);
        for (int leaf = 0; leaf < leaves; leaf++)
        {
            float a = leaf / (float)leaves * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.5f;
            Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            float h = height * (0.65f + (float)rnd.NextDouble() * 0.35f);
            float lean = 0.18f + (float)rnd.NextDouble() * 0.22f;
            int segs = 3;
            int prevL = -1, prevR = -1;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                Vector3 center = new Vector3(Mathf.Cos(a) * lean * t, h * t, Mathf.Sin(a) * lean * t);
                float w = height * 0.20f * Mathf.Sin(Mathf.Lerp(0.25f, Mathf.PI - 0.15f, t));
                Color c = Color.Lerp(root, tip, Mathf.Pow(t, 1.1f));
                int l = b.Add(center - side * w * 0.5f, new Vector2(0, t), c);
                int r = b.Add(center + side * w * 0.5f, new Vector2(1, t), c);
                if (i > 0) b.Quad(prevL, prevR, r, l);
                prevL = l; prevR = r;
            }
        }
        b.MakeDoubleSided();
        return b.ToMesh("RoundWeed_" + seed);
    }

    public static Mesh Reed(int seed, float height)
    {
        var b = new Buf();
        int segs = 6;
        float off = Hash(seed, 11) * Mathf.PI * 2f;
        Color root = new Color(0.25f, 0.34f, 0.18f);
        Color tip = new Color(0.72f, 0.66f, 0.34f);

        Vector3 prev = Vector3.zero;
        int prevIdx = -1;
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            Vector3 p = new Vector3(Mathf.Sin(off + t * 2.4f) * 0.14f * t, t * height, Mathf.Cos(off + t * 1.8f) * 0.12f * t);
            Color c = Color.Lerp(root, tip, t);
            int idx = b.Add(p, new Vector2(0, t), c);
            if (i > 0)
            {
                // 极细三角条，模拟草茎
                b.Tri(prevIdx, idx, b.Add(prev + new Vector3(0.012f, 0, 0), new Vector2(1, 0), c));
            }
            prev = p;
            prevIdx = idx;
        }
        b.MakeDoubleSided();
        return b.ToMesh("Reed_" + seed);
    }

    // ======================= 珊瑚 =======================

    static void CoralBranch(Buf b, Vector3 origin, Vector3 dir, float len, float rad, int depth, System.Random rnd, Color c)
    {
        int segs = 4, sides = 5;
        Vector3 up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
        Vector3 right = Vector3.Cross(dir, up).normalized;
        Vector3 fwd = Vector3.Cross(right, dir).normalized;

        int[] ringStart = new int[segs + 1];
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            Vector3 center = origin + dir * (len * t) + new Vector3(
                Mathf.Sin(t * 2.1f + depth) * len * 0.06f, t * t * len * 0.05f, 0);
            float r = rad * (1f - t * 0.72f);
            ringStart[i] = b.V.Count;
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                Vector3 p = center + right * Mathf.Cos(a) * r + fwd * Mathf.Sin(a) * r;
                Color cc = Color.Lerp(c * 0.72f, c, t);
                if (Hash(depth * 31 + i, s) > 0.82f) cc = Color.Lerp(cc, Color.Lerp(c, Color.white, 0.5f), 0.7f);
                b.Add(p, new Vector2(s / (float)sides, t), cc);
            }
        }
        for (int i = 0; i < segs; i++)
        {
            for (int s = 0; s < sides; s++)
            {
                int s2 = (s + 1) % sides;
                b.Quad(ringStart[i] + s, ringStart[i] + s2, ringStart[i + 1] + s2, ringStart[i + 1] + s);
            }
        }

        int endRing = ringStart[segs];
        int tipIdx = b.Add(origin + dir * len, new Vector2(0.5f, 1f), Color.Lerp(c, Color.white, 0.25f));
        for (int s = 0; s < sides; s++) b.Tri(endRing + s, endRing + (s + 1) % sides, tipIdx);

        if (depth < 2)
        {
            int forks = depth == 0 ? 3 : 2;
            for (int f = 0; f < forks; f++)
            {
                Vector3 baseP = origin + dir * len * (0.62f + 0.24f * f);
                float ang = ((float)rnd.NextDouble() - 0.5f) * 1.5f + f * 0.8f;
                Vector3 nd = Quaternion.AngleAxis(ang * Mathf.Rad2Deg * 0.6f, fwd) * dir;
                nd = (nd + right * ((float)rnd.NextDouble() - 0.5f) * 0.7f).normalized;
                CoralBranch(b, baseP, nd, len * 0.58f, rad * 0.62f, depth + 1, rnd, c);
            }
        }
    }

    public static Mesh Coral(int seed, float size, Color c)
    {
        var b = new Buf();
        var rnd = new System.Random(seed);
        int stems = 3 + rnd.Next(2);
        for (int i = 0; i < stems; i++)
        {
            float a = i / (float)stems * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.6f;
            Vector3 dir = new Vector3(Mathf.Cos(a) * 0.35f, 1f, Mathf.Sin(a) * 0.35f).normalized;
            CoralBranch(b, new Vector3(Mathf.Cos(a) * size * 0.12f, 0, Mathf.Sin(a) * size * 0.12f),
                dir, size * (0.5f + (float)rnd.NextDouble() * 0.2f), size * 0.075f, 0, rnd, c);
        }
        return b.ToMesh("Coral_" + seed);
    }

    // ======================= 贝壳 / 海星 =======================

    public static Mesh Shell(int seed, float size)
    {
        var b = new Buf();
        int rings = 6, arc = 16;
        float spread = Mathf.PI * 0.62f;
        Color c0 = new Color(0.96f, 0.82f, 0.72f);
        Color c1 = new Color(1.0f, 0.66f, 0.58f);

        int prevStart = -1;
        for (int r = 0; r <= rings; r++)
        {
            float rt = r / (float)rings;
            int start = b.V.Count;
            for (int a = 0; a <= arc; a++)
            {
                float at = a / (float)arc;
                float ang = (at - 0.5f) * spread;
                float rad = size * rt * (1f + 0.16f * Mathf.Cos(at * Mathf.PI * 2f));
                // 放射状棱
                rad *= 1f + 0.045f * Mathf.Sin(at * Mathf.PI * 7f);
                float x = Mathf.Sin(ang) * rad;
                float z = Mathf.Cos(ang) * rad * 0.75f;
                float y = (1f - rt) * size * 0.16f + Mathf.Sin(rt * Mathf.PI) * size * 0.10f
                        + Mathf.Sin(at * Mathf.PI * 7f) * size * 0.012f;
                b.Add(new Vector3(x, y, z), new Vector2(at, rt), Color.Lerp(c0, c1, rt * 0.85f));
            }
            if (r > 0)
            {
                for (int a = 0; a < arc; a++)
                {
                    b.Quad(prevStart + a, prevStart + a + 1, start + a + 1, start + a);
                }
            }
            prevStart = start;
        }
        b.MakeDoubleSided();
        return b.ToMesh("Shell_" + seed);
    }

    public static Mesh Starfish(int seed, float size)
    {
        var b = new Buf();
        int arms = 5, steps = 5;
        Color c = new Color(0.95f, 0.55f, 0.42f);
        int center = b.Add(new Vector3(0, size * 0.10f, 0), Vector2.zero, c);

        for (int a = 0; a < arms; a++)
        {
            float baseAng = a / (float)arms * Mathf.PI * 2f;
            int prevInner = -1, prevOuter = -1;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                float ang = baseAng;
                float len = Mathf.Lerp(size * 0.24f, size, Mathf.SmoothStep(0, 1, t));
                float halfW = Mathf.Lerp(size * 0.20f, size * 0.03f, t);
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                Vector3 side = new Vector3(-dir.z, 0, dir.x);
                Vector3 basePos = dir * len;
                Vector3 pL = basePos + side * halfW;
                Vector3 pR = basePos - side * halfW;
                float y = size * 0.10f + Mathf.Sin(t * Mathf.PI) * size * 0.08f;
                int l = b.Add(new Vector3(pL.x, y, pL.z), new Vector2(0, t), c * (0.9f + t * 0.2f));
                int r = b.Add(new Vector3(pR.x, y, pR.z), new Vector2(1, t), c * (0.9f + t * 0.2f));
                if (s > 0) b.Quad(prevInner, prevOuter, r, l);
                prevInner = l; prevOuter = r;
            }
            b.Tri(center, prevInner, prevOuter);
        }
        b.MakeDoubleSided();
        return b.ToMesh("Starfish_" + seed);
    }

    // ======================= 水母 =======================

    public static Mesh Jellyfish(int seed, float size, Color bellColor, Color tentacleColor)
    {
        var b = new Buf();
        int rings = 7, sides = 16;
        int prevStart = -1;

        for (int r = 0; r <= rings; r++)
        {
            float rt = r / (float)rings;
            float ang = rt * Mathf.PI * 0.5f;
            float rad = Mathf.Cos(ang) * size;
            float y = Mathf.Sin(ang) * size * 0.72f;
            int start = b.V.Count;
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                // 伞缘波浪
                float ruffle = 1f + 0.06f * Mathf.Sin(a * 6f) * rt;
                Vector3 p = new Vector3(Mathf.Cos(a) * rad * ruffle, y, Mathf.Sin(a) * rad * ruffle);
                Color c = Color.Lerp(bellColor, Color.Lerp(bellColor, Color.white, 0.6f), rt * 0.55f);
                b.Add(p, new Vector2(s / (float)sides, rt), c);
            }
            if (r > 0)
            {
                for (int s = 0; s < sides; s++)
                {
                    int s2 = (s + 1) % sides;
                    b.Quad(prevStart + s, prevStart + s2, start + s2, start + s);
                }
            }
            prevStart = start;
        }

        // 触须：细长飘带
        int tentacles = 8;
        for (int t = 0; t < tentacles; t++)
        {
            float a = t / (float)tentacles * Mathf.PI * 2f;
            Vector3 startP = new Vector3(Mathf.Cos(a) * size * 0.85f, -size * 0.02f, Mathf.Sin(a) * size * 0.85f);
            int segs = 7;
            int prevL = -1, prevR = -1;
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                Vector3 p = startP + new Vector3(Mathf.Sin(u * 3.2f + a) * size * 0.10f, -u * size * 1.9f,
                                                 Mathf.Cos(u * 2.7f + a) * size * 0.10f);
                float w = size * 0.05f * (1f - u * 0.6f);
                Vector3 side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * w;
                Color c = Color.Lerp(tentacleColor, new Color(tentacleColor.r, tentacleColor.g, tentacleColor.b, 1f), u);
                int l = b.Add(p - side, new Vector2(0, u), c);
                int r = b.Add(p + side, new Vector2(1, u), c);
                if (i > 0) b.Quad(prevL, prevR, r, l);
                prevL = l; prevR = r;
            }
        }

        b.MakeDoubleSided();
        return b.ToMesh("Jelly_" + seed);
    }

    // ======================= 沉木 =======================

    public static Mesh Log(int seed, float length, float radius)
    {
        var b = new Buf();
        int segs = 12, sides = 10;
        float off = Hash(seed, 13) * 50f;
        int prevStart = -1;

        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            float r = radius * (1f - 0.35f * t) * (1f + 0.06f * Mathf.Sin(t * 9f));
            float z = (t - 0.5f) * length;
            int start = b.V.Count;
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                float bump = 1f + Fbm(Mathf.Cos(a) * 2f + off, Mathf.Sin(a) * 2f, z * 0.6f, 2) * 0.12f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r * bump, Mathf.Sin(a) * r * bump, z);
                Color c = Color.Lerp(new Color(0.24f, 0.17f, 0.12f), new Color(0.42f, 0.31f, 0.21f), Hash(seed + s, i) * 0.9f);
                if (Mathf.Sin(a) > 0.3f) c = Color.Lerp(c, new Color(0.30f, 0.42f, 0.24f), 0.45f); // 青苔
                b.Add(p, new Vector2(s / (float)sides, t), c);
            }
            if (i > 0)
            {
                for (int s = 0; s < sides; s++)
                {
                    int s2 = (s + 1) % sides;
                    b.Quad(prevStart + s, prevStart + s2, start + s2, start + s);
                }
            }
            prevStart = start;
        }

        // 端面
        int endCenter = b.Add(new Vector3(0, 0, length * 0.5f + 0.01f), new Vector2(0.5f, 0.5f), new Color(0.30f, 0.22f, 0.15f));
        for (int s = 0; s < sides; s++) b.Tri(prevStart + s, prevStart + (s + 1) % sides, endCenter);

        // 断枝
        for (int k = 0; k < 2; k++)
        {
            float a = Hash(seed, 20 + k) * Mathf.PI * 2f;
            Vector3 baseP = new Vector3(Mathf.Cos(a) * radius * 0.8f, Mathf.Sin(a) * radius * 0.8f, Mathf.Lerp(-length * 0.3f, length * 0.25f, Hash(seed, 24 + k)));
            Vector3 tip = baseP + new Vector3(Mathf.Cos(a) * radius * 1.6f, radius * 1.5f, radius * 0.6f);
            int s0 = b.Add(baseP, Vector2.zero, new Color(0.28f, 0.20f, 0.14f));
            int s1 = b.Add(baseP + new Vector3(0.06f, 0.05f, 0), Vector2.zero, new Color(0.30f, 0.22f, 0.15f));
            int s2 = b.Add(tip, Vector2.zero, new Color(0.22f, 0.16f, 0.11f));
            b.Tri(s0, s1, s2);
        }

        b.MakeDoubleSided();
        return b.ToMesh("Log_" + seed);
    }

    // ======================= 环（光门） =======================

    public static Mesh Torus(string name, float majorRadius, float minorRadius, int majorSeg = 36, int minorSeg = 10)
    {
        var b = new Buf();
        for (int i = 0; i <= majorSeg; i++)
        {
            float u = i / (float)majorSeg;
            float a = u * Mathf.PI * 2f;
            Vector3 center = new Vector3(Mathf.Cos(a) * majorRadius, Mathf.Sin(a) * majorRadius, 0);
            Vector3 outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            for (int j = 0; j <= minorSeg; j++)
            {
                float v = j / (float)minorSeg;
                float bb = v * Mathf.PI * 2f;
                Vector3 p = center + outward * Mathf.Cos(bb) * minorRadius + Vector3.forward * Mathf.Sin(bb) * minorRadius;
                b.Add(p, new Vector2(u, v), Color.white);
            }
        }
        int stride = minorSeg + 1;
        for (int i = 0; i < majorSeg; i++)
        {
            for (int j = 0; j < minorSeg; j++)
            {
                int a0 = i * stride + j;
                int a1 = (i + 1) * stride + j;
                b.Quad(a0, a1, a1 + 1, a0 + 1);
            }
        }
        return b.ToMesh(name);
    }

    // ======================= 地形 =======================

    public static Mesh Terrain(string name, float width, float zStart, float zEnd, int resX = 96, int resZ = 150)
    {
        var b = new Buf();
        Color sand = new Color(0.72f, 0.68f, 0.55f);
        Color sandDark = new Color(0.45f, 0.47f, 0.38f);
        Color bankGrass = new Color(0.38f, 0.48f, 0.30f);
        Color bankRock = new Color(0.40f, 0.42f, 0.38f);

        for (int z = 0; z < resZ; z++)
        {
            float tz = z / (float)(resZ - 1);
            float wz = Mathf.Lerp(zStart, zEnd, tz);
            for (int x = 0; x < resX; x++)
            {
                float tx = x / (float)(resX - 1);
                float wx = Mathf.Lerp(-width * 0.5f, width * 0.5f, tx);
                float y = RiverProfile.Height(wx, wz);
                float halfW = RiverProfile.HalfWidth(wz);
                float d = Mathf.Abs(wx) / halfW;

                Color c;
                if (d < 0.92f)
                {
                    float ripple = Fbm(wx * 0.35f, wz * 0.12f, 3.1f, 3) * 0.5f + 0.5f;
                    c = Color.Lerp(sandDark, sand, ripple);
                    c *= 0.86f + 0.18f * Mathf.PerlinNoise(wx * 1.7f, wz * 1.7f);
                }
                else if (d < 1.35f)
                {
                    c = Color.Lerp(sand, bankGrass, Mathf.InverseLerp(0.92f, 1.35f, d));
                }
                else
                {
                    float n = Mathf.PerlinNoise(wx * 0.8f, wz * 0.8f);
                    c = Color.Lerp(bankGrass, bankRock, n);
                }

                b.Add(new Vector3(wx, y, wz), new Vector2(tx * 10f, tz * 40f), c);
            }
        }

        for (int z = 0; z < resZ - 1; z++)
        {
            for (int x = 0; x < resX - 1; x++)
            {
                int i0 = z * resX + x;
                int i1 = i0 + 1;
                int i2 = i0 + resX;
                int i3 = i2 + 1;
                b.Quad(i0, i2, i3, i1);
            }
        }

        return b.ToMesh(name);
    }

    // ======================= 平面网格（水面、焦散片） =======================

    public static Mesh Plane(string name, float width, float length, int resX = 32, int resZ = 48, float uvScale = 1f)
    {
        var b = new Buf();
        for (int z = 0; z <= resZ; z++)
        {
            float tz = z / (float)resZ;
            for (int x = 0; x <= resX; x++)
            {
                float tx = x / (float)resX;
                b.Add(new Vector3((tx - 0.5f) * width, 0f, (tz - 0.5f) * length),
                      new Vector2(tx * uvScale, tz * uvScale), Color.white);
            }
        }
        int stride = resX + 1;
        for (int z = 0; z < resZ; z++)
        {
            for (int x = 0; x < resX; x++)
            {
                int i0 = z * stride + x;
                b.Quad(i0, i0 + 1, i0 + stride + 1, i0 + stride);
            }
        }
        return b.ToMesh(name);
    }

    // ======================= 水柱 / 光柱薄片 =======================

    public static Mesh VerticalQuad(string name, float width, float height, int segs = 4)
    {
        var b = new Buf();
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            float w = width * Mathf.Lerp(0.35f, 1f, t);
            b.Add(new Vector3(-w * 0.5f, -height * t, 0), new Vector2(0, t));
            b.Add(new Vector3(w * 0.5f, -height * t, 0), new Vector2(1, t));
            if (i > 0)
            {
                int a = (i - 1) * 2;
                b.Quad(a, a + 1, a + 3, a + 2);
            }
        }
        b.MakeDoubleSided();
        return b.ToMesh(name);
    }
}
