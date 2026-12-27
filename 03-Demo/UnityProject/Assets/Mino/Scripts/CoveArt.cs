using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MinoIsland
{
    // Every rigid group uses one mesh and a single shared matte material.
    // Palette texels have point sampling and no mipmaps, so hues stay independent.
    public sealed class CoveArt : MonoBehaviour
    {
        const float Tau = Mathf.PI * 2;
        const int PaletteSize = 256;
        const int Sand = 0xffdf99, Foam = 0xecfff0, Grass = 0x99d64f;
        const int Bark = 0x8d462c, Wood = 0xc57336, Heartwood = 0xffd284;
        const int Leaf = 0x41b953, Lime = 0xace447, Pine = 0x19805a;
        const int Berry = 0xfa6554, Cocoa = 0x472527;
        readonly Dictionary<int, Vector2> colours = new Dictionary<int, Vector2>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Mesh[] props = new Mesh[5];
        readonly Transform[] bubbles = new Transform[3];
        readonly System.Random rng = new System.Random(375);
        Material material;
        Texture2D palette;
        Transform flowers, board, face, eyes, chest, fish;
        float bloomStart = -10;
        bool dirty;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Out(float a, float d, float h = 0) => V(Mathf.Cos(a) * d, h, Mathf.Sin(a) * d);
        float Range(float lo, float hi) => Mathf.Lerp(lo, hi, (float)rng.NextDouble());

        Vector2 Colour(int rgb)
        {
            if (colours.TryGetValue(rgb, out var uv)) return uv;
            int i = colours.Count;
            if (i >= PaletteSize) throw new System.InvalidOperationException("Cove palette is full.");
            palette.SetPixel(i, 0, new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            uv = new Vector2((i + .5f) / PaletteSize, .5f);
            colours.Add(rgb, uv);
            dirty = true;
            return uv;
        }

        void FlushPalette()
        {
            if (!dirty) return;
            palette.Apply(false, false);
            dirty = false;
        }

        static Transform Group(string label, Transform parent, Vector3 local)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            return t;
        }

        Transform Attach(Mesh mesh, Transform parent, Vector3 local, bool shadows = true)
        {
            Transform t = Group(mesh.name, parent, local);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            if (!shadows) r.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        Transform Place(Model shape, string label, Transform parent, Vector3 local = default, bool shadows = true)
        {
            return Attach(shape.Finish(label), parent, local, shadows);
        }

        // Primitive mesh builder. Flat facets for scenery, smooth ellipsoids for characters.
        sealed class Model
        {
            readonly CoveArt owner;
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> indices = new List<int>();

            internal Model(CoveArt art) { owner = art; }

            void Vert(Vector3 p, Vector3 n, Vector2 tint)
            {
                points.Add(p);
                normals.Add(n);
                uv.Add(tint);
            }

            void Tri(int a, int b, int c)
            {
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
            }

            public void Face(int rgb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 towards)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, towards) < 0)
                {
                    var swap = d;
                    d = b;
                    b = swap;
                    normal = -normal;
                }
                int start = points.Count;
                Vector2 tint = owner.Colour(rgb);
                Vert(a, normal, tint);
                Vert(b, normal, tint);
                Vert(c, normal, tint);
                Vert(d, normal, tint);
                Tri(start, start + 1, start + 2);
                Tri(start, start + 2, start + 3);
            }

            public void Ball(int rgb, Vector3 centre, float x, float y, float z,
                float tilt = 0, float yaw = 0, int sides = 10)
            {
                int bands = Mathf.Max(4, sides / 2);
                Vector2 tint = owner.Colour(rgb);
                Quaternion rotation = Quaternion.Euler(0, yaw, tilt);
                int offset = points.Count;
                for (int row = 0; row <= bands; row++)
                {
                    float latitude = row * Mathf.PI / bands;
                    for (int col = 0; col < sides; col++)
                    {
                        Vector3 q = Out(col * Tau / sides, Mathf.Sin(latitude), Mathf.Cos(latitude));
                        Vector3 normal = V(q.x / x, q.y / y, q.z / z).normalized;
                        Vert(centre + rotation * V(q.x * x, q.y * y, q.z * z), rotation * normal, tint);
                        if (row == 0) continue;
                        int a = offset + (row - 1) * sides + col;
                        int b = offset + (row - 1) * sides + (col + 1) % sides;
                        if (row != 1) Tri(a, b, b + sides);
                        if (row != bands) Tri(a, b + sides, a + sides);
                    }
                }
            }

            // Tapered cylinder, optionally flattened along local Z.
            public void Rod(int rgb, Vector3 a, Vector3 b, float r, float end = -1,
                int sides = 9, float zScale = 1)
            {
                if (end < 0) end = r;
                Vector3 axis = (b - a).normalized;
                var rot = Quaternion.FromToRotation(Vector3.up, axis);
                Vector2 tint = owner.Colour(rgb);
                Vector3 first = rot * Vector3.right;
                Vector3 prev = first;
                for (int i = 1; i <= sides; ++i)
                {
                    float angle = Tau * i / sides;
                    Vector3 next = i == sides ? first : rot * V(Mathf.Cos(angle), 0, Mathf.Sin(angle) * zScale);
                    Vector3 p = a + prev * r, q = a + next * r;
                    Vector3 s = b + prev * end, t = b + next * end;
                    Face(rgb, p, q, t, s, prev + next);
                    int k = points.Count;
                    Vert(a, -axis, tint); Vert(p, -axis, tint); Vert(q, -axis, tint);
                    Tri(k, k + 1, k + 2);
                    Vert(b, axis, tint); Vert(t, axis, tint); Vert(s, axis, tint);
                    Tri(k + 3, k + 4, k + 5);
                    prev = next;
                }
            }

            public void Disc(int rgb, Vector3 top, float x, float z, float h, float taper = 1, int sides = 28)
            {
                Rod(rgb, top - Vector3.up * h, top, x * taper, x, sides, z / x);
            }

            // Rounded edges on deck planks and bridge boards.
            public void Block(int rgb, Vector3 p, float width, float height, float depth, float yaw = 0)
            {
                Quaternion q = Quaternion.Euler(0, yaw, 0);
                var w = q * Vector3.right * (width * .5f);
                var d = q * Vector3.forward * (depth * .5f);
                var h = Vector3.up * (height * .5f);
                Vector3[] corners = { w + d, w - d, -w - d, -w + d };
                Vector3 a = p - h, b = p + h;
                for (int i = 0; i < 4; ++i)
                {
                    Vector3 u = corners[i], v = corners[(i + 1) % 4];
                    Face(rgb, a + u, b + u - .3f * h, b + v - .3f * h, a + v, u + v);
                    Face(rgb, b + u - .3f * h, b + u * .91f, b + v * .91f, b + v - .3f * h, Vector3.up);
                }
                Face(rgb, b + corners[0] * .91f, b + corners[1] * .91f,
                    b + corners[2] * .91f, b + corners[3] * .91f, Vector3.up);
                Face(rgb, a + corners[0], a + corners[1], a + corners[2], a + corners[3], Vector3.down);
            }

            public Mesh Finish(string label)
            {
                var mesh = new Mesh { name = label };
                if (points.Count > 65534) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateBounds();
                owner.meshes.Add(mesh);
                return mesh;
            }
        }

        public void Build()
        {
            if (material != null) return;
            palette = new Texture2D(PaletteSize, 1, TextureFormat.RGBA32, false)
            {
                name = "Samur Koyu", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            material = new Material(Shader.Find("Standard"))
            {
                name = "Mino / Mat", mainTexture = palette
            };
            material.SetFloat("_Glossiness", .04f);
            material.SetFloat("_Metallic", 0);
            material.DisableKeyword("_EMISSION");
            var sun = Group("Güneş", transform, V(-6, 20, -5)).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(51, 33, 0);
            sun.color = new Color(1f, .97f, .9f);
            sun.intensity = 1.12f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .32f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.79f, .90f, .99f);
            RenderSettings.ambientEquatorColor = new Color(.68f, .77f, .81f);
            RenderSettings.ambientGroundColor = new Color(.69f, .55f, .5f);
            RenderSettings.reflectionIntensity = 0;
            Coast();
            Dressing();
            Garden();
            FlushPalette();
        }

        static float Shore(float x)
        {
            return .95f + Mathf.Sin(x * .74f) * .24f + Mathf.Cos(x * 1.48f) * .1f
                - 3.2f * Mathf.SmoothStep(0, 1, (x - 4.06f) / 2.1f)
                - 4 * Mathf.SmoothStep(0, 1, (-x - 8) / 6);
        }

        void Coast()
        {
            var m = new Model(this);
            m.Block(0x1aaabe, V(0, -.32f, 0), 112, .2f, 90);
            int[] stripes = { Sand, 0xffefb0, 0xf0c979, Foam, 0x8be6d0, 0x50d9d2, 0x28c5ca };
            float[] limits = { -40, -.14f, 0, .13f, .25f, .54f, 1.2f, 2.6f };
            float[] heights = { 0, 0, -.035f, -.095f, -.125f, -.155f, -.185f, -.22f };
            for (int k = 0; k < 7; k++)
            {
                Vector3 L(float x, int j) => V(x, heights[j], Shore(x) + limits[j] +
                    (j < 4 ? 0 : Mathf.Sin(1.65f * x) * .045f * (j - 3)));
                for (float x = -36; x < 36; x += .4f)
                {
                    m.Face(stripes[k], L(x, k), L(x + .4f, k), L(x + .4f, k + 1), L(x, k + 1), Vector3.up);
                }
            }

            Vector3 rock = V(-1, 0, 4.65f);
            m.Disc(0x4ad7ca, rock - Vector3.up * .197f, 2.13f, 1.63f, .035f);
            m.Disc(0xa7f4db, rock - Vector3.up * .155f, 1.76f, 1.28f, .047f);
            m.Disc(0x687e96, rock + Vector3.up * .24f, 1.32f, .95f, .47f, 1.2f, 9);
            m.Disc(0xa4b7c5, rock + Vector3.up * .35f, 1.13f, .86f, .11f, 1.18f, 9);
            m.Ball(0x88a0b3, rock + V(1.33f, -.03f, -.37f), .45f, .31f, .53f);
            m.Ball(0xa2b6c3, rock + V(-1.56f, -.09f, .48f), .33f, .26f, .43f);
            Place(m, "Kum ve mercan sığlığı", transform, default, false);

            for (int group = 0; group < bubbles.Length; ++group)
            {
                var waves = new Model(this);
                for (int j = 0; j < 47; j++)
                {
                    float x = Range(-21, 22), z = Range(Shore(x) + .3f, 15);
                    if (Mathf.Abs(x + 1) < 1.6f && Mathf.Abs(z - 4.65f) < 1.25f) continue;
                    float span = Range(.06f, .36f);
                    Vector3 p = V(x, -.11f, z);
                    waves.Ball(j % 4 == 0 ? Foam : 0x85e7de, p, span, .016f, .044f, sides: 6);
                    if (j % 5 == 0)
                        waves.Ball(Foam, p, .037f, .02f, span * .78f, sides: 6);
                }
                bubbles[group] = Place(waves, "Köpük", transform, default, false);
            }
            var fins = new Model(this);
            for (int i = 0; i < 3; i++)
            {
                Vector3 centre = V(i * .27f, -.182f, i * .33f);
                fins.Ball(0x128e9f, centre, .23f, .013f, .095f, sides: 8);
                fins.Ball(0x128e9f, centre + V(-.24f, 0, 0), .063f, .012f, .11f, sides: 6);
            }
            fish = Place(fins, "Balıklar", transform, default, false);
        }

        void Palm(Model m, Vector3 basePoint, float scale, float lean)
        {
            Vector3 prev = basePoint;
            for (int i = 1; i <= 6; ++i)
            {
                float t = i / 6f;
                Vector3 next = basePoint + scale * V(lean * (2 - t) * t, 2.78f * t, -.15f * t);
                m.Rod(i % 2 == 0 ? 0xb36439 : 0xcd844a, prev, next, (.28f - .11f * t) * scale,
                    (.22f - .085f * t) * scale, 8);
                prev = next;
            }
            int[] fronds = { Pine, 0x24a55b, 0x4eb946, 0x85cf3e, 0xa4d83c };
            for (int i = 0; i < 10; ++i)
            {
                float angle = 2.4f * i;
                float reach = (2.06f - .085f * i) * scale;
                float rise = (-.71f + .15f * i) * scale;
                Vector3 fold = Out(angle + Mathf.PI / 2, .43f * scale);
                Vector3 Blade(float t) => prev + Out(angle, reach * t, rise * t + Mathf.Sin(t * Mathf.PI) * .68f * scale);
                for (int j = 0; j < 4; ++j)
                {
                    float u = j * .25f, v = u + .25f;
                    Vector3 a = Blade(u), b = Blade(v);
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 side = fold * sign + Vector3.down * (.19f * scale);
                        Vector3 c = b + side * (.036f + Mathf.Sin(Mathf.PI * v));
                        Vector3 d = a + side * (.036f + Mathf.Sin(Mathf.PI * u));
                        int colour = fronds[Mathf.Min(4, i / 3 + (sign == 1 ? 1 : 0))];
                        m.Face(colour, a, b, c, d, Vector3.up);
                        m.Face(Pine, a, b, c, d, Vector3.down);
                    }
                }
            }
            for (int i = 0; i < 3; ++i)
                m.Ball(Bark, prev + Out(2.1f * i, .23f, -.15f) * scale, .2f * scale, .24f * scale, .2f * scale);
        }

        static void Bush(Model m, Vector3 p, float s)
        {
            m.Ball(Pine, p + V(.18f, .23f, .13f) * s, .65f * s, .56f * s, .62f * s, sides: 8);
            m.Ball(Leaf, p + V(-.37f, .25f, -.05f) * s, .45f * s, .43f * s, .52f * s, sides: 8);
            for (int i = -1; i <= 1; ++i)
                m.Ball(i == 0 ? Lime : 0x7dce3a, p + V(i * .34f, .25f, -.34f) * s,
                    .18f * s, .52f * s, .23f * s, -i * 46, sides: 8);
        }

        static void Flower(Model m, Vector3 p, float s, int colour)
        {
            Vector3 bud = p + Vector3.up * (.72f * s);
            m.Rod(0x298742, p, bud, .046f * s, sides: 5);
            m.Ball(Leaf, p + V(.16f, .29f, 0) * s, .22f * s, .09f * s, .11f * s, 36, sides: 6);
            for (int i = 0; i < 5; ++i)
            {
                float a = i * Tau / 5 + .31f;
                Vector3 petal = V(Mathf.Cos(a), .79f * Mathf.Sin(a), .61f * Mathf.Sin(a));
                m.Ball(colour, bud + petal * (.188f * s), .143f * s, .15f * s, .143f * s, sides: 8);
            }
            m.Ball(0xffbd22, bud + V(0, .066f, -.096f) * s, .15f * s, .14f * s, .139f * s);
        }

        static void Starfish(Model m, Vector3 p, float s)
        {
            for (int i = 0; i < 5; ++i)
            {
                Vector3 ray = Out(i * Tau / 5 + .28f, s);
                m.Rod(0xff7e45, p, p + ray, s * .32f, s * .082f, 7);
                m.Ball(Heartwood, p + ray * .54f + Vector3.up * (.2f * s), s * .075f, s * .06f, s * .075f, sides: 6);
            }
            m.Ball(0xff9e4c, p, .38f * s, .34f * s, .38f * s, sides: 8);
        }

        void Dressing()
        {
            var m = new Model(this);
            // Silhouettes at the edges frame the playable area, never cover the four sticks.
            // Flat contact patches stay visible even with real-time shadows disabled.
            m.Disc(0xe6ba70, V(-8.55f, .014f, -.73f), 1.38f, .57f, .018f, 1, 14);
            m.Disc(0xe6ba70, V(-8.27f, .016f, -1.85f), 1.23f, .94f, .02f, 1, 14);
            m.Disc(0xe6ba70, V(9.22f, .014f, -4.75f), 1.64f, 1.13f, .018f, 1, 14);
            m.Disc(0xe6ba70, V(8.98f, .016f, -3.59f), 1.22f, .64f, .02f, 1, 14);
            m.Disc(0xe6ba70, V(5.97f, .018f, -2.5f), 1.12f, .43f, .02f, 1, 14);
            Palm(m, V(-8.94f, 0, -.55f), 1.14f, .59f);
            Palm(m, V(-10.33f, 0, -2.55f), .96f, -.85f);
            Palm(m, V(9.35f, 0, -4.22f), 1.12f, .5f);
            Palm(m, V(11.22f, 0, -3.17f), .84f, -.62f);
            Palm(m, V(-7.9f, 0, -12.1f), 1.2f, -.8f);
            Palm(m, V(7.36f, 0, -11.28f), 1.07f, .7f);
            for (int i = 0; i < 28; ++i)
            {
                float z = Range(-10, -3.89f);
                float x = (i % 2 == 0 ? -1 : 1) * Range(9.4f, 17f);
                Bush(m, V(x, 0, z), Range(.8f, 1.8f));
            }
            for (int i = 0; i < 18; ++i)
            {
                Vector3 p = V(i * 1.02f - 8.52f, 0, Range(-11, -9.75f));
                float size = Range(.75f, 1.4f);
                m.Disc(0xe9bb77, p + V(.08f, .011f + .001f * (i % 4), 0), size, .77f * size, .02f, 1, 11);
                Bush(m, p, size);
                if (i % 3 == 1) Flower(m, p + V(0, .46f, .17f), .91f * size, i % 2 == 1 ? Berry : Foam);
            }
            Bush(m, V(-8.42f, 0, -1.77f), 1.24f);
            Bush(m, V(8.72f, 0, -5.12f), 1.15f);
            Bush(m, V(8.57f, 0, -3.47f), .86f);
            Flower(m, V(-8.34f, .3f, -2.23f), 1.05f, Berry);
            Flower(m, V(-7.85f, .14f, -2.02f), .74f, Foam);
            Flower(m, V(8.38f, .22f, -5.66f), .82f, 0xff799b);
            Flower(m, V(8.93f, .29f, -5.61f), 1.12f, Berry);
            Starfish(m, V(-6.55f, .02f, .29f), .44f);
            Starfish(m, V(5.92f, .04f, -5.51f), .46f);
            Starfish(m, V(-4.25f, .02f, -7.39f), .29f);
            for (int i = 0; i < 154; ++i)
            {
                float x = Range(-10, 10), z = Range(-10, Shore(x) - .14f);
                float s = Range(.03f, .14f);
                m.Ball(i % 3 == 0 ? 0xffefc3 : 0xf6ca7b, V(x, .009f, z), s, .013f, s * .51f, sides: 6);
            }
            for (int i = 0; i < 10; i++)
            {
                float x = Range(-8, 6.21f), z = i % 2 == 1 ? Shore(x) - .42f : Range(-8, -7.05f);
                for (int j = 0; j < 3; ++j)
                    m.Ball(j == 1 ? 0xfff4d6 : 0xffbb99, V(x + j * .089f, .059f, z), .074f, .078f, .174f, 0, (j - 1) * 22f, 8);
            }
            Place(m, "Sahil", transform);

            var far = new Model(this);
            void Islet(float x, float z, float s)
            {
                var p = V(x, 0, z);
                far.Disc(0x55d5c9, p + V(0, -.19f, 0), 3 * s, 2.08f * s, .04f);
                far.Disc(0xacf3db, p + V(0, -.13f, 0), 2.59f * s, 1.68f * s, .09f);
                far.Disc(Sand, p + V(0, .04f, 0), 1.87f * s, 1.16f * s, .19f, 1.28f);
                far.Ball(Grass, p + V(-.19f, .11f, .09f), s * 1.37f, s * .27f, s * .83f);
                Palm(far, p + V(-.25f, .12f, .18f), s * .68f, -.67f);
                Bush(far, p + V(.54f, .12f, -.15f), s * .88f);
                Bush(far, p + V(-.79f, .09f, -.37f), s * .66f);
            }
            Islet(-8.54f, 8.2f, 1.14f);
            Islet(3.15f, 11.97f, .86f);
            Islet(18.65f, 6.31f, 1.82f);
            Islet(-17.16f, 1.3f, 1.62f);
            Islet(-2.86f, 17.93f, 2.24f);
            Place(far, "Uzak adalar", transform);
        }

        void Garden()
        {
            Vector3 centre = V(7, 0, 4.65f);
            var island = new Model(this);
            island.Disc(0x46cec3, V(0, -.187f, 0), 3.29f, 2.95f, .045f);
            island.Disc(0xa6f4d8, V(0, -.145f, 0), 2.96f, 2.46f, .058f);
            island.Disc(Sand, V(0, 0, 0), 2.48f, 2.02f, .17f, 1.12f);
            island.Disc(0x5fb540, V(0, .093f, .04f), 2.13f, 1.68f, .1f, 1.07f);
            island.Disc(Grass, V(0, .15f, .04f), 2.02f, 1.6f, .075f, 1.06f);
            Palm(island, V(1.26f, .12f, .55f), .88f, .56f);
            Bush(island, V(1.34f, .13f, .46f), .85f);
            Bush(island, V(-.7f, .13f, 1.04f), .69f);
            for (int i = 0; i < 5; ++i)
                island.Ball(0xffe2ac, V(-.98f + .15f * i, .155f, -1.9f + .41f * i), .32f, .04f, .174f);
            for (int i = 0; i < 3; ++i)
                island.Ball(0xa07141, V(-.78f + i * .78f, .146f, .22f - .28f * i), .39f, .055f, .29f);
            Place(island, "Bahçe adası", transform, centre);

            var bouquet = new Model(this);
            int[] petal = { Berry, 0xff8ba5, Foam, 0xa27af0, 0xffb23b };
            for (int i = 0; i < 11; ++i)
            {
                Vector3 p = i == 0 ? Vector3.zero : Out(i * 2.4f, .6f + .095f * i);
                p.z *= .71f;
                Flower(bouquet, p, i == 0 ? 1.69f : Range(.83f, 1.32f) + p.z * .42f, petal[i % 5]);
            }
            flowers = Place(bouquet, "Çiçekler", transform, centre + Vector3.up * .15f);

            var bridge = new Model(this);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 6 + .87f * side;
                bridge.Rod(Bark, V(x, -.016f, -2.56f), V(x, -.016f, 3.43f), .087f);
                Vector3 last = Vector3.zero;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 post = V(x, 0, -2.34f + 1.88f * i);
                    bridge.Rod(Bark, post - Vector3.up * .26f, post + Vector3.up * .72f, .144f);
                    bridge.Rod(Heartwood, post + Vector3.up * .68f, post + Vector3.up * .74f, .147f);
                    bridge.Rod(0xe5ad69, post + Vector3.up * .46f, post + Vector3.up * .58f, .162f);
                    if (i != 0)
                    {
                        Vector3 low = (last + post) / 2 + Vector3.up * .31f;
                        bridge.Rod(Heartwood, last + Vector3.up * .52f, low, .043f);
                        bridge.Rod(Heartwood, low, post + Vector3.up * .52f, .043f);
                    }
                    last = post;
                }
            }
            var missing = new Model(this);
            for (int i = -5; i <= 5; i++)
            {
                bool gap = Mathf.Abs(i) <= 1;
                var plank = gap ? missing : bridge;
                plank.Block(gap ? 0xffbe55 : (i % 2 == 0 ? 0xd68743 : 0xe89d5a),
                    V(6, .04f, .5f + .55f * i), 1.81f, .17f, .52f, .6f * Mathf.Sin(i));
                for (int side = -1; side <= 1; side += 2)
                    plank.Ball(Bark, V(6 + side * .67f, .12f, .5f + .55f * i), .047f, .026f, .047f, sides: 6);
            }
            Place(bridge, "Köprü", transform);
            board = Place(missing, "Onarılan bölüm", transform);
            SetGarden(false);
        }

        public void SetGarden(bool completed)
        {
            if (completed && !flowers.gameObject.activeSelf)
            {
                flowers.localScale = Vector3.one * .001f;
                bloomStart = Time.time;
            }
            board.gameObject.SetActive(completed);
            flowers.gameObject.SetActive(completed);
        }

        public Transform CreateOtter()
        {
            const int Fur = 0xa25533, Soft = 0xd4874b, Belly = 0xffdfa3;
            const int Scarf = 0x00a6b4, Ink = 0x251820;
            var root = Group("Mino", null, Vector3.zero);
            var body = new Model(this);
            body.Ball(Bark, V(.65f, .21f, .35f), .69f, .19f, .255f, 9, -15, 14);
            body.Ball(Fur, V(.98f, .29f, .49f), .38f, .18f, .223f, 21, -15, 12);
            body.Ball(Fur, V(0, .73f, 0), .62f, .70f, .495f, sides: 20);
            body.Ball(Belly, V(0, .68f, -.256f), .46f, .545f, .319f, sides: 16);
            for (int i = -1; i <= 1; i += 2)
            {
                body.Ball(Bark, V(.33f * i, .148f, -.25f), .243f, .14f, .314f, 0, -9 * i, 12);
                body.Ball(Fur, V(i * .53f, .82f, -.34f), .189f, .336f, .174f, -21 * i, 0, 14);
                body.Ball(Bark, V(i * .438f, .61f, -.466f), .177f, .168f, .15f, sides: 12);
                for (int k = -1; k <= 1; k++)
                    body.Ball(Soft, V(i * .33f + k * .113f, .18f, -.509f), .048f, .055f, .069f);
            }
            body.Ball(Scarf, V(0, 1.102f, -.03f), .651f, .166f, .544f, sides: 16);
            body.Ball(0x25cfcd, V(.31f, .93f, -.444f), .125f, .32f, .077f, 36);
            body.Ball(0xf8b82c, V(0, 1.016f, -.55f), .149f, .139f, .056f);
            body.Ball(0xffefa9, V(0, 1.02f, -.597f), .088f, .088f, .021f);
            chest = Place(body, "Atkı ve patiler", root);

            var head = new Model(this);
            head.Ball(Fur, Vector3.zero, .893f, .743f, .693f, sides: 24);
            head.Ball(Soft, V(0, -.104f, -.303f), .812f, .569f, .479f, sides: 22);
            head.Ball(Belly, V(0, -.254f, -.417f), .704f, .401f, .398f, sides: 20);
            for (int i = -1; i <= 1; i += 2)
            {
                head.Ball(Bark, V(.7f * i, .37f, .045f), .249f, .232f, .194f, sides: 14);
                head.Ball(0xf69a72, V(.724f * i, .381f, -.072f), .144f, .133f, .079f, sides: 12);
                head.Ball(0xff9975, V(.543f * i, -.178f, -.657f), .136f, .069f, .032f, 0, -30 * i, 12);
                head.Ball(Bark, V(.368f * i, .285f, -.60f), .125f, .044f, .037f, -11 * i, -20 * i, 12);
                for (int j = -1; j <= 1; j++)
                    head.Rod(0x713c2c, V(.39f * i, -.243f + .051f * j, -.726f),
                        V(.84f * i, -.285f + .118f * j, -.74f), .016f, .007f, 6);
            }
            head.Ball(Cocoa, V(0, -.324f, -.795f), .142f, .132f, .049f, sides: 14);
            head.Ball(0xff9179, V(0, -.38f, -.83f), .086f, .052f, .023f, sides: 12);
            for (int i = -1; i <= 1; i += 2)
            {
                head.Ball(0xffebc4, V(.129f * i, -.206f, -.764f), .212f, .15f, .119f, sides: 16);
                head.Ball(0xcc845b, V(.197f * i, -.194f, -.881f), .018f, .019f, .009f, sides: 8);
                head.Ball(0xcc845b, V(.235f * i, -.243f, -.862f), .016f, .016f, .008f, sides: 8);
            }
            head.Ball(Ink, V(0, -.113f, -.88f), .131f, .093f, .076f, sides: 14);
            head.Ball(0xba8277, V(-.03f, -.082f, -.953f), .046f, .019f, .009f);
            head.Ball(Fur, V(-.085f, .644f, -.071f), .123f, .225f, .148f, 41);
            head.Ball(Fur, V(.1f, .667f, -.036f), .12f, .201f, .125f, 23);
            face = Place(head, "Baş", root, V(0, 1.651f, -.085f));
            face.localRotation = Quaternion.Euler(27, 0, 0);

            var gaze = new Model(this);
            for (int i = -1; i <= 1; i += 2)
            {
                gaze.Ball(Ink, V(i * .376f, 0, -.712f), .115f, .151f, .09f, sides: 16);
                gaze.Ball(0xffffff, V(i * .376f - .033f, .057f, -.795f), .038f, .044f, .013f);
                gaze.Ball(0xffe1a2, V(i * .376f + .04f, -.068f, -.788f), .019f, .017f, .011f);
            }
            eyes = Place(gaze, "Gözler", face, V(0, .073f, 0));
            FlushPalette();
            return root;
        }

        public Transform CreateItem(int kind)
        {
            if (kind < 0 || kind >= props.Length) throw new System.ArgumentOutOfRangeException(nameof(kind));
            if (props[kind] == null)
            {
                var m = new Model(this);
                string label;
                switch (kind)
                {
                    case 0: Stick(m); label = "Dal"; break;
                    case 1: Plank(m); label = "Tahta"; break;
                    case 2: Raft(m); label = "Sal"; break;
                    default:
                        House(m, kind == 4);
                        label = kind == 4 ? "Yaprak çatı" : "Mercan çatı";
                        break;
                }
                props[kind] = m.Finish(label);
                FlushPalette();
            }
            return Attach(props[kind], null, Vector3.zero);
        }

        static void Stick(Model m)
        {
            Vector3 p = V(-1.13f, .224f, -.099f), q = V(.11f, .23f, .056f), r = V(1.06f, .214f, -.029f);
            m.Rod(Bark, p, q, .216f, .198f, 11);
            m.Rod(0xa95528, q - Vector3.right * .083f, r, .198f, .152f, 11);
            m.Rod(Heartwood, p - Vector3.right * .02f, p + Vector3.right * .017f, .173f);
            m.Rod(Heartwood, r - Vector3.right * .012f, r + Vector3.right * .023f, .124f);
            m.Rod(Wood, V(-.94f, .388f, -.196f), V(-.226f, .374f, -.094f), .05f, .03f);
            m.Rod(0xe99947, V(.153f, .359f, -.071f), V(.849f, .331f, -.124f), .037f, .017f);
            m.Rod(Bark, V(-.51f, .204f, .013f), V(-.811f, .495f, .324f), .136f, .112f);
            m.Rod(Heartwood, V(-.811f, .495f, .324f), V(-.825f, .507f, .335f), .091f);
            m.Rod(Bark, V(.09f, .226f, .068f), V(.542f, .53f, .428f), .114f, .077f);
            m.Ball(Leaf, V(.77f, .594f, .452f), .45f, .176f, .229f, 17, -13, 12);
            m.Ball(Lime, V(.364f, .682f, .544f), .166f, .289f, .178f, 36, 0, 12);
            m.Rod(0xd1f269, V(.46f, .581f, .28f), V(1.06f, .719f, .441f), .022f, .009f);
        }

        static void Plank(Model m)
        {
            m.Block(0xa9582a, V(0, .139f, 0), 2.49f, .288f, .831f);
            m.Block(0xe48c3c, V(0, .31f, 0), 2.5f, .172f, .85f);
            m.Block(0xffbf64, V(.11f, .404f, .172f), 1.94f, .028f, .074f, 2);
            m.Block(0xffc066, V(-.38f, .402f, -.163f), 1.32f, .026f, .083f, -2);
            m.Ball(0x9e4827, V(.674f, .397f, -.112f), .231f, .026f, .115f, sides: 12);
            m.Ball(0xf9a759, V(.674f, .408f, -.112f), .14f, .025f, .057f);
            for (int side = -1; side <= 1; side += 2)
                m.Block(Heartwood, V(1.242f * side, .193f, 0), .022f, .264f, .736f);
        }

        static void Raft(Model m)
        {
            for (int i = -2; i <= 2; ++i)
            {
                float w = 1.53f - Mathf.Abs(i) * .051f;
                m.Rod(i % 2 == 0 ? 0xc96931 : 0xec954f, V(-w, .11f, .435f * i),
                    V(w, .11f, .435f * i), .227f, .221f, 12);
                for (int side = -1; side <= 1; side += 2)
                {
                    m.Rod(Heartwood, V(w * side, .11f, .435f * i),
                        V((w + .021f) * side, .11f, .435f * i), .172f);
                    m.Rod(0xffda80, V(.976f * side, .27f, .435f * i), V(.976f * side, .311f, .435f * i), .113f);
                }
            }
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 2; k++)
                {
                    float x = side * (.925f + .114f * k);
                    m.Rod(k == 0 ? 0xffd674 : 0xffeea1, V(x, .325f, -1.08f), V(x, .325f, 1.08f), .068f);
                    m.Rod(0xffd674, V(x, .33f, -1.08f), V(x, -.046f, -1.08f), .058f);
                }
            m.Rod(Bark, V(-1.13f, .11f, .798f), V(-1.13f, 1.59f, .798f), .052f);
            m.Ball(0xffbd23, V(-1.13f, 1.63f, .798f), .11f, .11f, .11f);
            m.Block(Berry, V(-.758f, 1.317f, .798f), .765f, .465f, .066f, -4);
            m.Ball(Foam, V(-.754f, 1.317f, .75f), .105f, .115f, .029f);
        }

        static void House(Model m, bool green)
        {
            m.Disc(0xe6ba70, V(.106f, .018f, -.079f), 1.74f, 1.454f, .023f);
            int shade = green ? 0x19764e : 0xb63332;
            int tint = green ? 0x54bf45 : 0xf55046;
            int light = green ? 0xb1dc36 : 0xff8b54;
            m.Disc(Bark, V(0, .218f, 0), 1.369f, 1.21f, .217f, 1.054f);
            m.Disc(0xffc66d, V(0, 1.702f, 0), 1.306f, 1.131f, 1.514f, .981f);
            m.Disc(0xaf582e, V(0, 1.681f, 0), 1.417f, 1.24f, .166f);
            for (int i = 0; i < 18; ++i)
            {
                float a = i * Tau / 18;
                Vector3 p = V(Mathf.Cos(a) * 1.259f, .159f, Mathf.Sin(a) * 1.121f);
                m.Rod(0xe59849, p, p + Vector3.up * 1.409f, .049f);
            }
            m.Block(Bark, V(0, .576f, -1.148f), 1.16f, 1.028f, .169f);
            m.Ball(Bark, V(0, 1.017f, -1.158f), .59f, .481f, .112f, sides: 16);
            m.Block(Cocoa, V(0, .565f, -1.243f), .89f, .88f, .092f);
            m.Ball(Cocoa, V(0, .979f, -1.233f), .451f, .374f, .083f, sides: 16);
            m.Block(0xffe6a2, V(0, .119f, -1.277f), 1.276f, .217f, .46f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 p = V(.948f * sign, 1.056f, -.786f);
                m.Ball(Bark, p, .302f, .35f, .171f, 0, -sign * 34, 14);
                m.Ball(0x69d9eb, p + V(.054f * sign, 0, -.086f), .237f, .279f, .113f, 0, -sign * 34, 14);
                m.Ball(Foam, p + V(.114f * sign, .089f, -.177f), .061f, .081f, .034f);
                Bush(m, V(1.236f * sign, 0, -.798f), .535f);
                Flower(m, V(1.204f * sign, .186f, -1.069f), .559f, green ? Berry : Foam);
            }

            m.Disc(shade, V(0, 1.884f, 0), 1.58f, 1.46f, .225f, 1.099f);
            m.Rod(tint, V(0, 1.774f, 0), V(0, 3.146f, 0), 1.746f, .205f, 18, .915f);
            for (int i = 0; i < 14; ++i)
            {
                float a = i * Tau / 14;
                float angle = -a * Mathf.Rad2Deg;
                Vector3 centre = V(1.284f * Mathf.Cos(a), 2.019f, 1.16f * Mathf.Sin(a));
                m.Ball(i % 2 == 0 ? tint : light, centre, .715f, .199f, .377f, -34, angle, 12);
                if (green)
                    m.Rod(Lime, centre + Out(a, -.426f, .5f), centre + Out(a, .499f, -.221f), .03f, .018f);
            }
            m.Rod(light, V(0, 2.354f, 0), V(0, 3.239f, 0), 1.217f, .136f, 16, .934f);
            m.Ball(0xffb52f, V(0, 3.194f, 0), .234f, .22f, .234f, sides: 14);
            if (green)
            {
                m.Ball(Lime, V(.204f, 3.42f, 0), .319f, .149f, .164f, 39);
                m.Ball(Leaf, V(-.169f, 3.389f, 0), .239f, .124f, .146f, -33);
                Flower(m, V(-.7f, 1.91f, -.97f), .87f, Foam);
                Flower(m, V(-.363f, 1.81f, -1.14f), .72f, 0xff85ac);
            }
            else
            {
                m.Rod(Heartwood, V(0, 3.178f, 0), V(0, 3.78f, 0), .046f);
                m.Block(Berry, V(.304f, 3.606f, 0), .602f, .299f, .061f);
            }
        }

        void Update()
        {
            float t = Time.time;
            if (face != null)
            {
                float breath = Mathf.Sin(2.7f * t);
                face.localPosition = V(0, 1.651f + .034f * breath, -.085f);
                face.localRotation = Quaternion.Euler(27 + 1.7f * breath, 5 * Mathf.Sin(t * .79f), 3.5f * Mathf.Sin(t * 1.12f));
                chest.localScale = V(1, 1 + .029f * breath, 1);
                float blink = Mathf.Abs(Mathf.Repeat(t, 3.63f) - 1.73f);
                eyes.localScale = V(1, Mathf.SmoothStep(.059f, 1, blink / .115f), 1);
            }
            if (fish == null) return;
            fish.localPosition = V(-5.28f + Mathf.Sin(.62f * t) * 1.99f, 0, 4.36f + .93f * Mathf.Cos(.62f * t));
            fish.localRotation = Quaternion.Euler(0, t * .62f * Mathf.Rad2Deg, 0);
            for (int i = 0; i < bubbles.Length; ++i)
            {
                float phase = t * 1.43f + i * 2.1f;
                bubbles[i].localPosition = V(.099f * Mathf.Cos(phase), .062f * Mathf.Sin(phase), .093f * Mathf.Sin(phase));
            }
            if (flowers.gameObject.activeSelf)
            {
                float u = Mathf.Clamp01((t - bloomStart) * 1.41f);
                float s = Mathf.Max(.001f, u + .43f * Mathf.Sin(Mathf.PI * u));
                flowers.localScale = V(s, s * (1 + .029f * Mathf.Sin(t * 2)), s);
            }
        }

        void OnDestroy()
        {
            foreach (Mesh mesh in meshes) if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (palette != null) Destroy(palette);
        }
    }
}
