// =============================================================================
// TrackBuilder.cs
// Builds the whole 3D world from the TrackPath:
//   ground, road mesh (custom mesh with UVs), curbs, walls, start line,
//   Dr. Hataba banner gantries + billboards, grandstand with crowd,
//   ramps, lamp posts (point lights), trees, obstacles and nitro pickups.
// Every object is placed with translate / rotate / scale transformations
// relative to the track's position, forward and right vectors.
// =============================================================================
using System.Collections.Generic;
using MotoRush.Core;
using MotoRush.Gameplay;
using MotoRush.Visuals;
using UnityEngine;

namespace MotoRush.Track
{
    public class TrackWorld
    {
        public readonly List<BoostPickup> Pickups = new List<BoostPickup>();
        public Texture2D Minimap;
        public Rect MinimapWorldRect;
    }

    public class TrackBuilder
    {
        // ---- banner texts shown around the track ----
        public static readonly string[] BannerTexts =
        {
            "IN DR. HATABA WE TRUST",
            "* WE LOVE DR. HATABA *",
            "DR. HATABA FAN CLUB",
            "THANK YOU DR. HATABA",
            "DR. HATABA FOR THE WIN!",
        };

        // Where things go, as a fraction of the lap (0 = start line).
        private static readonly float[] GantryAt = { 0.12f, 0.38f, 0.58f, 0.85f };
        private static readonly float[] RampAt = { 0.07f, 0.95f };
        private static readonly float[] SwingAt = { 0.30f, 0.66f };
        private static readonly float[] BarrelAt = { 0.40f, 0.80f };

        private const float WallOffsetExtra = 4.5f;  // wall distance from the road edge
        private const float WallThickness = 0.6f;
        private const float WallHeight = 1.1f;

        private readonly TrackPath track;
        private readonly Transform root;
        private readonly TrackWorld world = new TrackWorld();
        private readonly System.Random rng = new System.Random(317);
        private readonly Dictionary<string, Material> bannerMats = new Dictionary<string, Material>();

        private Material roadMat, grassMat, curbMat, wallMat, checkerMat, hazardMat, metalMat, darkMat,
                         trunkMat, leafMat, leafMat2, seatMat, lampGlowMat, pickupMat, rampMat;

        private float HalfWidth => track.HalfWidth;
        private float WallOffset => track.HalfWidth + WallOffsetExtra;

        public TrackBuilder(TrackPath track, Transform root)
        {
            this.track = track;
            this.root = root;
        }

        public TrackWorld Build()
        {
            CreateMaterials();
            BuildGround();
            BuildRoad();
            BuildWalls();
            BuildStartLine();
            BuildGantries();
            BuildBillboards();
            BuildGrandstand();
            BuildRamps();
            BuildLamps();
            BuildTrees();
            BuildObstacles();
            BuildPickups();
            world.Minimap = TextureFactory.Minimap(track.Points, 256, out world.MinimapWorldRect);
            return world;
        }

        // ------------------------------------------------------------ materials
        private void CreateMaterials()
        {
            roadMat = MaterialFactory.Lit(Color.white, TextureFactory.Asphalt(), null, 0f, 0.25f);
            grassMat = MaterialFactory.Lit(Color.white, TextureFactory.Grass(), null, 0f, 0.05f);
            curbMat = MaterialFactory.Lit(Color.white, TextureFactory.Stripes(new Color(0.85f, 0.1f, 0.1f), Color.white), null, 0f, 0.3f);
            wallMat = MaterialFactory.Lit(Color.white, TextureFactory.Stripes(new Color(0.9f, 0.9f, 0.9f), new Color(0.1f, 0.25f, 0.75f), 2), null, 0f, 0.35f);
            checkerMat = MaterialFactory.Lit(Color.white, TextureFactory.Checker(8), null, 0f, 0.2f);
            hazardMat = MaterialFactory.Lit(Color.white, TextureFactory.Stripes(new Color(1f, 0.8f, 0.05f), new Color(0.08f, 0.08f, 0.08f), 6, true), null, 0.1f, 0.4f);
            rampMat = MaterialFactory.Lit(Color.white, TextureFactory.Stripes(new Color(1f, 0.8f, 0.05f), new Color(0.08f, 0.08f, 0.08f), 8, true), new Vector2(2f, 3f), 0.1f, 0.4f);
            metalMat = MaterialFactory.Lit(new Color(0.55f, 0.57f, 0.6f), null, null, 0.85f, 0.6f);
            darkMat = MaterialFactory.Lit(new Color(0.12f, 0.12f, 0.14f), null, null, 0.3f, 0.3f);
            trunkMat = MaterialFactory.Lit(new Color(0.36f, 0.24f, 0.14f), null, null, 0f, 0.1f);
            leafMat = MaterialFactory.Lit(new Color(0.15f, 0.42f, 0.14f), null, null, 0f, 0.15f);
            leafMat2 = MaterialFactory.Lit(new Color(0.22f, 0.5f, 0.18f), null, null, 0f, 0.15f);
            seatMat = MaterialFactory.Lit(new Color(0.75f, 0.12f, 0.12f), null, null, 0.1f, 0.4f);
            lampGlowMat = MaterialFactory.Emissive(new Color(1f, 0.95f, 0.8f), new Color(2.5f, 2.2f, 1.6f));
            pickupMat = MaterialFactory.Emissive(new Color(0.1f, 0.8f, 1f), new Color(0.2f, 1.6f, 2.4f));
        }

        private Material BannerMaterial(int textIndex, int palette)
        {
            string key = textIndex + "_" + palette;
            if (bannerMats.TryGetValue(key, out var m)) return m;
            Color bg, fg, border;
            switch (palette % 3)
            {
                case 0: bg = new Color(0.72f, 0.06f, 0.08f); fg = Color.white; border = new Color(1f, 0.8f, 0.1f); break;
                case 1: bg = new Color(0.05f, 0.12f, 0.45f); fg = new Color(1f, 0.85f, 0.1f); border = Color.white; break;
                default: bg = new Color(0.06f, 0.06f, 0.07f); fg = new Color(0.2f, 1f, 0.5f); border = new Color(0.9f, 0.1f, 0.1f); break;
            }
            var tex = TextureFactory.Banner(BannerTexts[textIndex % BannerTexts.Length], bg, fg, border);
            m = MaterialFactory.Emissive(Color.white, new Color(0.55f, 0.55f, 0.55f), tex, true);
            bannerMats[key] = m;
            return m;
        }

        // --------------------------------------------------------------- ground
        private void BuildGround()
        {
            Bounds b = track.GetBounds();
            float size = Mathf.Max(b.size.x, b.size.z) + 500f;
            var ground = UnityCompat.Primitive(PrimitiveType.Cube, "Ground", root, true);
            ground.transform.position = new Vector3(b.center.x, -0.5f, b.center.z);
            ground.transform.localScale = new Vector3(size, 1f, size);
            var mat = new Material(grassMat) { mainTextureScale = new Vector2(size / 10f, size / 10f) };
            ground.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // ----------------------------------------------------------------- road
        /// <summary>
        /// Builds a mesh strip along the whole track.
        /// For each sample i: vertex A = edgeA(i), vertex B = edgeB(i).
        /// UV: u = 0 at A and 1 at B, v = distance / vLength (texture repeats along the track).
        /// The front face normal is Cross(trackForward, A->B).
        /// </summary>
        private GameObject Strip(string name, System.Func<int, Vector3> edgeA, System.Func<int, Vector3> edgeB,
                                 float vLength, Material mat, bool collider)
        {
            int n = track.Count;
            var verts = new Vector3[(n + 1) * 2];
            var uvs = new Vector2[(n + 1) * 2];
            var tris = new int[n * 6];
            for (int k = 0; k <= n; k++)
            {
                int i = k % n;
                float v = k * track.Spacing / vLength;
                verts[2 * k] = edgeA(i);
                verts[2 * k + 1] = edgeB(i);
                uvs[2 * k] = new Vector2(0f, v);
                uvs[2 * k + 1] = new Vector2(1f, v);
            }
            for (int k = 0; k < n; k++)
            {
                int a = 2 * k, b = a + 1, c = a + 2, d = a + 3;
                int t = k * 6;
                tris[t] = a; tris[t + 1] = c; tris[t + 2] = b;     // clockwise = front face
                tris[t + 3] = b; tris[t + 4] = c; tris[t + 5] = d;
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private Vector3 P(int i, float lateral, float y) => track.Points[i] + track.Rights[i] * lateral + Vector3.up * y;

        private void BuildRoad()
        {
            float hw = HalfWidth;
            // Road surface (visual only: the ground cube underneath is the physics floor).
            Strip("Road", i => P(i, -hw, 0.02f), i => P(i, hw, 0.02f), 12f, roadMat, false);
            // Red/white curbs on both edges.
            Strip("CurbLeft", i => P(i, -hw - 1.2f, 0.03f), i => P(i, -hw, 0.03f), 4f, curbMat, false);
            Strip("CurbRight", i => P(i, hw, 0.03f), i => P(i, hw + 1.2f, 0.03f), 4f, curbMat, false);
        }

        private void BuildWalls()
        {
            float w = WallOffset, t = WallThickness, h = WallHeight;
            // Right wall: inner face (collider), top, outer face.
            Strip("WallRight_Inner", i => P(i, w, 0f), i => P(i, w, h), 6f, wallMat, true);
            Strip("WallRight_Top", i => P(i, w, h), i => P(i, w + t, h), 6f, darkMat, false);
            Strip("WallRight_Outer", i => P(i, w + t, h), i => P(i, w + t, 0f), 6f, wallMat, false);
            // Left wall.
            Strip("WallLeft_Inner", i => P(i, -w, h), i => P(i, -w, 0f), 6f, wallMat, true);
            Strip("WallLeft_Top", i => P(i, -w - t, h), i => P(i, -w, h), 6f, darkMat, false);
            Strip("WallLeft_Outer", i => P(i, -w - t, 0f), i => P(i, -w - t, h), 6f, wallMat, false);
        }

        private void BuildStartLine()
        {
            track.GetFrame(0f, out var p, out var f, out _);
            var line = UnityCompat.Primitive(PrimitiveType.Quad, "StartFinishLine", root);
            line.transform.position = p + Vector3.up * 0.035f;
            // Quad faces -Z; rotate 90 degrees on X so it lies flat facing up.
            line.transform.rotation = Quaternion.LookRotation(f, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
            line.transform.localScale = new Vector3(HalfWidth * 2f, 3f, 1f);
            var m = new Material(checkerMat) { mainTextureScale = new Vector2(HalfWidth * 2f / 3f, 1f) };
            line.GetComponent<Renderer>().sharedMaterial = m;

            // The main start/finish gantry.
            BuildGantry(0f, 0, 1, 0);
        }

        // ------------------------------------------------------------- banners
        /// <summary>A frame over the road with a banner on each side.</summary>
        private void BuildGantry(float distance, int frontText, int backText, int palette)
        {
            track.GetFrame(distance, out var p, out var f, out _);
            var g = new GameObject("BannerGantry");
            g.transform.SetParent(root, false);
            g.transform.position = p;
            g.transform.rotation = Quaternion.LookRotation(f, Vector3.up);

            float postX = HalfWidth + 1.6f;
            const float topY = 7.6f;
            foreach (float side in new[] { -1f, 1f })
            {
                var post = UnityCompat.Primitive(PrimitiveType.Cube, "Post", g.transform, true);
                post.transform.localPosition = new Vector3(side * postX, topY / 2f, 0f);
                post.transform.localScale = new Vector3(0.6f, topY, 0.6f);
                post.GetComponent<Renderer>().sharedMaterial = metalMat;
            }
            var beam = UnityCompat.Primitive(PrimitiveType.Cube, "Beam", g.transform);
            beam.transform.localPosition = new Vector3(0f, topY, 0f);
            beam.transform.localScale = new Vector3(postX * 2f + 0.6f, 0.5f, 0.5f);
            beam.GetComponent<Renderer>().sharedMaterial = metalMat;

            float bw = HalfWidth * 2f + 1f, bh = bw / 4f; // banner textures are 4:1
            var back = UnityCompat.Primitive(PrimitiveType.Cube, "BannerBoard", g.transform);
            back.transform.localPosition = new Vector3(0f, topY - 0.3f - bh / 2f, 0f);
            back.transform.localScale = new Vector3(bw + 0.2f, bh + 0.2f, 0.08f);
            back.GetComponent<Renderer>().sharedMaterial = darkMat;

            // Front: seen by riders coming towards it (quad's visible face points backwards).
            BannerQuad(g.transform, new Vector3(0f, topY - 0.3f - bh / 2f, -0.06f), Quaternion.identity, bw, bh, BannerMaterial(frontText, palette));
            // Back: seen in the mirror direction.
            BannerQuad(g.transform, new Vector3(0f, topY - 0.3f - bh / 2f, 0.06f), Quaternion.Euler(0f, 180f, 0f), bw, bh, BannerMaterial(backText, palette + 1));
        }

        private void BannerQuad(Transform parent, Vector3 localPos, Quaternion localRot, float w, float h, Material mat)
        {
            var q = UnityCompat.Primitive(PrimitiveType.Quad, "Banner", parent);
            q.transform.localPosition = localPos;
            q.transform.localRotation = localRot;
            q.transform.localScale = new Vector3(w, h, 1f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void BuildGantries()
        {
            for (int i = 0; i < GantryAt.Length; i++)
                BuildGantry(GantryAt[i] * track.Length, (i + 1) % BannerTexts.Length, (i + 3) % BannerTexts.Length, i + 1);
        }

        /// <summary>Billboards on posts beside the track, every ~65 m, alternating sides.</summary>
        private void BuildBillboards()
        {
            int count = Mathf.FloorToInt(track.Length / 65f);
            for (int i = 0; i < count; i++)
            {
                float d = (i + 0.5f) * track.Length / count;
                float side = i % 2 == 0 ? 1f : -1f;
                track.GetFrame(d, out var p, out var f, out var r);

                var b = new GameObject("Billboard");
                b.transform.SetParent(root, false);
                b.transform.position = p + r * side * (WallOffset + 4f);
                // Face the track and slightly towards riders coming from behind.
                Vector3 away = (r * side + f * 0.5f).normalized;
                b.transform.rotation = Quaternion.LookRotation(away, Vector3.up);

                const float w = 10f, h = 2.5f, y = 3.6f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    var post = UnityCompat.Primitive(PrimitiveType.Cylinder, "Post", b.transform);
                    post.transform.localPosition = new Vector3(sx * w * 0.35f, y / 2f, 0.1f);
                    post.transform.localScale = new Vector3(0.25f, y / 2f, 0.25f);
                    post.GetComponent<Renderer>().sharedMaterial = metalMat;
                }
                var board = UnityCompat.Primitive(PrimitiveType.Cube, "Board", b.transform);
                board.transform.localPosition = new Vector3(0f, y + h / 2f, 0.06f);
                board.transform.localScale = new Vector3(w + 0.3f, h + 0.3f, 0.1f);
                board.GetComponent<Renderer>().sharedMaterial = darkMat;
                BannerQuad(b.transform, new Vector3(0f, y + h / 2f, -0.01f), Quaternion.identity, w, h, BannerMaterial(i % BannerTexts.Length, i));
            }
        }

        // ----------------------------------------------------------- grandstand
        private void BuildGrandstand()
        {
            // Which side of the start straight is the outside of the loop?
            Vector3 centroid = Vector3.zero;
            foreach (var pt in track.Points) centroid += pt;
            centroid /= track.Count;
            track.GetFrame(45f, out var p, out var f, out var r);
            float side = Vector3.Dot(p - centroid, r) > 0f ? 1f : -1f;

            var gs = new GameObject("Grandstand");
            gs.transform.SetParent(root, false);
            gs.transform.position = p + r * side * (WallOffset + 6f);
            gs.transform.rotation = Quaternion.LookRotation(-r * side, Vector3.up); // faces the track

            const float length = 46f;
            Color[] shirts = { Color.red, Color.yellow, Color.blue, Color.white, new Color(1f, 0.5f, 0f), Color.green, Color.magenta };
            var shirtMats = new Material[shirts.Length];
            for (int i = 0; i < shirts.Length; i++) shirtMats[i] = MaterialFactory.Lit(shirts[i], null, null, 0f, 0.3f);
            var skin = MaterialFactory.Lit(new Color(0.8f, 0.6f, 0.45f), null, null, 0f, 0.3f);

            for (int tier = 0; tier < 6; tier++)
            {
                var step = UnityCompat.Primitive(PrimitiveType.Cube, "Tier" + tier, gs.transform, true);
                float y = 0.4f + tier * 0.8f;
                step.transform.localPosition = new Vector3(0f, y / 2f, -tier * 1.6f);
                step.transform.localScale = new Vector3(length, y, 1.6f);
                step.GetComponent<Renderer>().sharedMaterial = tier % 2 == 0 ? seatMat : darkMat;

                // Crowd: simple people made of a capsule body + sphere head.
                for (float x = -length / 2f + 1f; x < length / 2f - 1f; x += 1.3f)
                {
                    if (rng.NextDouble() < 0.25) continue;
                    var body = UnityCompat.Primitive(PrimitiveType.Capsule, "Fan", gs.transform);
                    body.transform.localPosition = new Vector3(x + (float)rng.NextDouble() * 0.3f, y + 0.5f, -tier * 1.6f);
                    body.transform.localScale = new Vector3(0.5f, 0.5f, 0.4f);
                    body.GetComponent<Renderer>().sharedMaterial = shirtMats[rng.Next(shirtMats.Length)];
                    var head = UnityCompat.Primitive(PrimitiveType.Sphere, "Head", body.transform);
                    head.transform.localPosition = new Vector3(0f, 1.25f, 0f);
                    head.transform.localScale = new Vector3(0.6f, 0.6f, 0.75f);
                    head.GetComponent<Renderer>().sharedMaterial = skin;
                }
            }
            // Roof with a big Dr. Hataba banner.
            float roofY = 9.5f;
            foreach (float x in new[] { -length / 2f, 0f, length / 2f })
            {
                var col = UnityCompat.Primitive(PrimitiveType.Cylinder, "Column", gs.transform);
                col.transform.localPosition = new Vector3(x, roofY / 2f, -9f);
                col.transform.localScale = new Vector3(0.4f, roofY / 2f, 0.4f);
                col.GetComponent<Renderer>().sharedMaterial = metalMat;
            }
            var roof = UnityCompat.Primitive(PrimitiveType.Cube, "Roof", gs.transform);
            roof.transform.localPosition = new Vector3(0f, roofY, -4.5f);
            roof.transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            roof.transform.localScale = new Vector3(length + 2f, 0.3f, 11f);
            roof.GetComponent<Renderer>().sharedMaterial = metalMat;
            // Quad facing the track: its visible face points along -forward, so rotate 180.
            BannerQuad(gs.transform, new Vector3(0f, roofY - 2.2f, 0.9f), Quaternion.Euler(0f, 180f, 0f), 18f, 4.5f, BannerMaterial(1, 0));
            var bannerBack = UnityCompat.Primitive(PrimitiveType.Cube, "BannerBack", gs.transform);
            bannerBack.transform.localPosition = new Vector3(0f, roofY - 2.2f, 0.82f); // behind the banner
            bannerBack.transform.localScale = new Vector3(18.3f, 4.8f, 0.08f);
            bannerBack.GetComponent<Renderer>().sharedMaterial = darkMat;
        }

        // ---------------------------------------------------------------- ramps
        private void BuildRamps()
        {
            for (int i = 0; i < RampAt.Length; i++)
            {
                float d = RampAt[i] * track.Length;
                float lane = (i % 2 == 0 ? -1f : 1f) * HalfWidth * 0.45f;
                track.GetFrame(d, out var p, out var f, out var r);

                const float length = 9f, thickness = 0.4f, pitch = 11f;
                float halfRise = Mathf.Sin(pitch * Mathf.Deg2Rad) * length / 2f;
                var ramp = UnityCompat.Primitive(PrimitiveType.Cube, "Ramp", root, true);
                // Rear top edge at ground level, front edge lifted (negative X rotation lifts the front).
                ramp.transform.position = p + r * lane + Vector3.up * (halfRise - thickness / 2f + 0.02f);
                ramp.transform.rotation = Quaternion.LookRotation(f, Vector3.up) * Quaternion.Euler(-pitch, 0f, 0f);
                ramp.transform.localScale = new Vector3(HalfWidth * 0.9f, thickness, length);
                ramp.GetComponent<Renderer>().sharedMaterial = rampMat;
            }
        }

        // ---------------------------------------------------------------- lamps
        private void BuildLamps()
        {
            const int count = 12;
            for (int i = 0; i < count; i++)
            {
                float d = (i + 0.25f) * track.Length / count;
                float side = i % 2 == 0 ? -1f : 1f;
                track.GetFrame(d, out var p, out var f, out var r);
                var lamp = new GameObject("LampPost");
                lamp.transform.SetParent(root, false);
                lamp.transform.position = p + r * side * (WallOffset + 1.5f);
                lamp.transform.rotation = Quaternion.LookRotation(-r * side, Vector3.up);

                var pole = UnityCompat.Primitive(PrimitiveType.Cylinder, "Pole", lamp.transform, true);
                pole.transform.localPosition = new Vector3(0f, 4f, 0f);
                pole.transform.localScale = new Vector3(0.25f, 4f, 0.25f);
                pole.GetComponent<Renderer>().sharedMaterial = metalMat;
                var arm = UnityCompat.Primitive(PrimitiveType.Cube, "Arm", lamp.transform);
                arm.transform.localPosition = new Vector3(0f, 7.9f, 1.4f);
                arm.transform.localScale = new Vector3(0.15f, 0.15f, 3f);
                arm.GetComponent<Renderer>().sharedMaterial = metalMat;
                var head = UnityCompat.Primitive(PrimitiveType.Sphere, "LampHead", lamp.transform);
                head.transform.localPosition = new Vector3(0f, 7.7f, 2.8f);
                head.transform.localScale = new Vector3(0.7f, 0.35f, 0.7f);
                head.GetComponent<Renderer>().sharedMaterial = lampGlowMat;

                if (i % 2 == 0) // point lights on half of them (keeps the frame rate high)
                {
                    var lg = new GameObject("PointLight");
                    lg.transform.SetParent(lamp.transform, false);
                    lg.transform.localPosition = new Vector3(0f, 7.2f, 2.8f);
                    var l = lg.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.range = 24f;
                    l.intensity = 2.2f;
                    l.color = new Color(1f, 0.85f, 0.6f);
                }
            }
        }

        // ---------------------------------------------------------------- trees
        private void BuildTrees()
        {
            Bounds b = track.GetBounds();
            b.Expand(new Vector3(160f, 0f, 160f));
            var parent = new GameObject("Trees").transform;
            parent.SetParent(root, false);
            int placed = 0, tries = 0;
            while (placed < 170 && tries < 4000)
            {
                tries++;
                var pos = new Vector3(Mathf.Lerp(b.min.x, b.max.x, (float)rng.NextDouble()), 0f,
                                      Mathf.Lerp(b.min.z, b.max.z, (float)rng.NextDouble()));
                if (track.DistanceToCenterLine(pos) < WallOffset + 9f) continue;
                if (Vector3.Distance(pos, track.Points[0]) < 70f) continue; // keep the grandstand area clear
                placed++;
                float s = 0.8f + (float)rng.NextDouble() * 0.8f;
                var tree = new GameObject("Tree").transform;
                tree.SetParent(parent, false);
                tree.position = pos;
                tree.localScale = Vector3.one * s;
                tree.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                var trunk = UnityCompat.Primitive(PrimitiveType.Cylinder, "Trunk", tree);
                trunk.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                trunk.transform.localScale = new Vector3(0.45f, 1.5f, 0.45f);
                trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;
                var leaves = UnityCompat.Primitive(PrimitiveType.Sphere, "Leaves", tree);
                leaves.transform.localPosition = new Vector3(0f, 4f, 0f);
                leaves.transform.localScale = new Vector3(3.2f, 3.6f, 3.2f);
                leaves.GetComponent<Renderer>().sharedMaterial = placed % 2 == 0 ? leafMat : leafMat2;
                var top = UnityCompat.Primitive(PrimitiveType.Sphere, "LeavesTop", tree);
                top.transform.localPosition = new Vector3(0.3f, 5.6f, 0.2f);
                top.transform.localScale = new Vector3(2.2f, 2.4f, 2.2f);
                top.GetComponent<Renderer>().sharedMaterial = placed % 2 == 0 ? leafMat2 : leafMat;
            }
        }

        // ------------------------------------------------------------ obstacles
        private void BuildObstacles()
        {
            var parent = new GameObject("Obstacles").transform;
            parent.SetParent(root, false);
            for (int i = 0; i < SwingAt.Length; i++)
            {
                track.GetFrame(SwingAt[i] * track.Length, out var p, out var f, out _);
                SwingingBarrier.Create(p, f, HalfWidth, parent, metalMat, hazardMat, i * 1.7f);
            }
            for (int i = 0; i < BarrelAt.Length; i++)
            {
                for (int k = 0; k < 2; k++) // two barrels, 8 m apart, out of phase
                {
                    track.GetFrame(BarrelAt[i] * track.Length + k * 8f, out var p, out var f, out _);
                    RollingBarrel.Create(p, f, HalfWidth, parent, hazardMat, i * 3f + k * 7f);
                }
            }
        }

        // -------------------------------------------------------------- pickups
        private void BuildPickups()
        {
            var parent = new GameObject("Pickups").transform;
            parent.SetParent(root, false);
            float[] lanes = { -4f, 0f, 4f, 0f };
            int n = 0;
            for (float d = 40f; d < track.Length - 25f; d += 45f)
            {
                if (NearAny(d, RampAt, 18f) || NearAny(d, SwingAt, 15f) || NearAny(d, BarrelAt, 20f)) continue;
                Vector3 pos = track.GetPosition(d, lanes[n % lanes.Length]);
                world.Pickups.Add(BoostPickup.Create(pos, parent, pickupMat));
                n++;
            }
        }

        private bool NearAny(float d, float[] fractions, float margin)
        {
            foreach (float fr in fractions)
                if (Mathf.Abs(d - fr * track.Length) < margin) return true;
            return false;
        }
    }
}
