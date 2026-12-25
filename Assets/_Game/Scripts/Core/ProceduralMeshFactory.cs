using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Core
{
    /// <summary>
    /// Builds smooth, beveled, lathe-turned stylized mid-poly meshes at runtime/build time
    /// so every prop has rich silhouettes even before Blender FBX assets are imported.
    /// Once Blender FBXs exist in Assets/_Game/Art/Models/, BlenderAssetSwapper replaces them seamlessly.
    /// </summary>
    public static class ProceduralMeshFactory
    {
        public static Mesh CreateLathe(string name, Vector2[] profile, int segments = 24, bool flipNormals = false)
        {
            int ringCount = profile.Length;
            int vertsPerRing = segments + 1;
            var verts = new List<Vector3>(ringCount * vertsPerRing);
            var uvs = new List<Vector2>(ringCount * vertsPerRing);
            var tris = new List<int>((ringCount - 1) * segments * 6);

            float totalLen = 0f;
            float[] cumLen = new float[ringCount];
            for (int r = 1; r < ringCount; r++)
            {
                totalLen += Vector2.Distance(profile[r - 1], profile[r]);
                cumLen[r] = totalLen;
            }
            if (totalLen < 0.0001f) totalLen = 1f;

            for (int r = 0; r < ringCount; r++)
            {
                float radius = Mathf.Max(0f, profile[r].x);
                float y = profile[r].y;
                float v = cumLen[r] / totalLen;

                for (int s = 0; s <= segments; s++)
                {
                    float u = (float)s / segments;
                    float ang = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * radius, y, Mathf.Sin(ang) * radius));
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int r = 0; r < ringCount - 1; r++)
            {
                int rowA = r * vertsPerRing;
                int rowB = (r + 1) * vertsPerRing;
                for (int s = 0; s < segments; s++)
                {
                    int i0 = rowA + s;
                    int i1 = rowA + s + 1;
                    int i2 = rowB + s;
                    int i3 = rowB + s + 1;

                    if (flipNormals)
                    {
                        tris.Add(i0); tris.Add(i1); tris.Add(i2);
                        tris.Add(i1); tris.Add(i3); tris.Add(i2);
                    }
                    else
                    {
                        tris.Add(i0); tris.Add(i2); tris.Add(i1);
                        tris.Add(i1); tris.Add(i2); tris.Add(i3);
                    }
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateKulhadMesh()
        {
            var profile = new[]
            {
                new Vector2(0.00f, 0.000f),
                new Vector2(0.025f, 0.000f),
                new Vector2(0.029f, 0.008f),
                new Vector2(0.032f, 0.026f),
                new Vector2(0.036f, 0.044f),
                new Vector2(0.039f, 0.056f),
                new Vector2(0.043f, 0.072f),
                new Vector2(0.046f, 0.082f),
                new Vector2(0.048f, 0.088f),
                new Vector2(0.045f, 0.091f),
                new Vector2(0.041f, 0.088f),
                new Vector2(0.037f, 0.068f),
                new Vector2(0.026f, 0.012f),
                new Vector2(0.00f, 0.010f)
            };
            return CreateLathe("Mesh_Kulhad", profile, 22);
        }

        public static Mesh CreateCuttingGlassMesh()
        {
            var profile = new[]
            {
                new Vector2(0.00f, 0.000f),
                new Vector2(0.023f, 0.000f),
                new Vector2(0.025f, 0.014f),
                new Vector2(0.029f, 0.042f),
                new Vector2(0.034f, 0.082f),
                new Vector2(0.036f, 0.092f),
                new Vector2(0.033f, 0.094f),
                new Vector2(0.030f, 0.088f),
                new Vector2(0.024f, 0.022f),
                new Vector2(0.00f, 0.018f)
            };
            return CreateLathe("Mesh_CuttingGlass", profile, 12); // classic faceted flutes!
        }

        public static Mesh CreatePaperCupMesh()
        {
            var profile = new[]
            {
                new Vector2(0.00f, 0.000f),
                new Vector2(0.024f, 0.000f),
                new Vector2(0.024f, 0.005f),
                new Vector2(0.035f, 0.084f),
                new Vector2(0.038f, 0.088f),
                new Vector2(0.036f, 0.091f),
                new Vector2(0.033f, 0.087f),
                new Vector2(0.022f, 0.008f),
                new Vector2(0.00f, 0.007f)
            };
            return CreateLathe("Mesh_PaperCup", profile, 20);
        }

        public static Mesh CreatePatilaMesh()
        {
            var profile = new[]
            {
                new Vector2(0.00f, 0.000f),
                new Vector2(0.095f, 0.000f),
                new Vector2(0.118f, 0.018f),
                new Vector2(0.128f, 0.055f),
                new Vector2(0.126f, 0.115f),
                new Vector2(0.132f, 0.138f),
                new Vector2(0.142f, 0.148f),
                new Vector2(0.138f, 0.153f),
                new Vector2(0.126f, 0.142f),
                new Vector2(0.116f, 0.122f),
                new Vector2(0.116f, 0.038f),
                new Vector2(0.098f, 0.014f),
                new Vector2(0.00f, 0.012f)
            };
            return CreateLathe("Mesh_Patila", profile, 28);
        }

        public static Mesh CreateGasCylinderMesh()
        {
            var profile = new[]
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(0.12f, 0.00f),
                new Vector2(0.125f, 0.055f),
                new Vector2(0.115f, 0.06f),
                new Vector2(0.145f, 0.09f),
                new Vector2(0.162f, 0.16f),
                new Vector2(0.162f, 0.42f),
                new Vector2(0.145f, 0.48f),
                new Vector2(0.095f, 0.525f),
                new Vector2(0.035f, 0.54f),
                new Vector2(0.035f, 0.58f),
                new Vector2(0.00f, 0.58f)
            };
            return CreateLathe("Mesh_GasCylinder", profile, 24);
        }

        public static Mesh CreateDabbaMesh(float radius = 0.072f, float height = 0.11f)
        {
            var profile = new[]
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(radius * 0.92f, 0.00f),
                new Vector2(radius, 0.010f),
                new Vector2(radius, height * 0.85f),
                new Vector2(radius * 1.04f, height * 0.88f),
                new Vector2(radius * 1.04f, height),
                new Vector2(radius * 0.90f, height),
                new Vector2(radius * 0.86f, height * 0.25f),
                new Vector2(0.00f, height * 0.22f)
            };
            return CreateLathe("Mesh_Dabba", profile, 20);
        }

        public static Mesh CreateMilkJugMesh()
        {
            var profile = new[]
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(0.062f, 0.00f),
                new Vector2(0.072f, 0.025f),
                new Vector2(0.075f, 0.135f),
                new Vector2(0.060f, 0.175f),
                new Vector2(0.056f, 0.198f),
                new Vector2(0.065f, 0.215f),
                new Vector2(0.052f, 0.215f),
                new Vector2(0.048f, 0.175f),
                new Vector2(0.056f, 0.02f),
                new Vector2(0.00f, 0.018f)
            };
            return CreateLathe("Mesh_MilkJug", profile, 22);
        }

        public static Mesh CreateStoolTopMesh()
        {
            var profile = new[]
            {
                new Vector2(0.025f, 0.00f),
                new Vector2(0.155f, 0.00f),
                new Vector2(0.165f, 0.012f),
                new Vector2(0.165f, 0.036f),
                new Vector2(0.152f, 0.045f),
                new Vector2(0.035f, 0.045f),
                new Vector2(0.025f, 0.036f),
                new Vector2(0.025f, 0.00f)
            };
            return CreateLathe("Mesh_StoolTop", profile, 24);
        }

        public static Mesh CreateLanternMesh()
        {
            var profile = new[]
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(0.028f, 0.012f),
                new Vector2(0.052f, 0.055f),
                new Vector2(0.060f, 0.115f),
                new Vector2(0.048f, 0.175f),
                new Vector2(0.068f, 0.195f),
                new Vector2(0.032f, 0.228f),
                new Vector2(0.00f, 0.245f)
            };
            return CreateLathe("Mesh_Lantern", profile, 12);
        }

        public static Mesh CreateSamosaMesh()
        {
            var mesh = new Mesh { name = "Mesh_Samosa" };
            Vector3 top = new Vector3(0, 0.055f, 0);
            Vector3 a = new Vector3(-0.042f, 0, -0.026f);
            Vector3 b = new Vector3(0.042f, 0, -0.026f);
            Vector3 c = new Vector3(0f, 0, 0.046f);
            mesh.vertices = new[] { top, a, b, b, c, top, c, a, top, a, c, b };
            mesh.triangles = new[] { 0, 2, 1, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateScallopedAwningMesh(float width = 2.08f, float depth = 1.24f, float arch = 0.18f, int segsX = 24, int segsZ = 8)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int z = 0; z <= segsZ; z++)
            {
                float vz = (float)z / segsZ;
                float pz = Mathf.Lerp(-depth * 0.5f, depth * 0.5f, vz);
                float slopeY = (vz - 0.5f) * -0.14f;
                float dome = Mathf.Sin(vz * Mathf.PI) * arch;

                for (int x = 0; x <= segsX; x++)
                {
                    float vx = (float)x / segsX;
                    float px = Mathf.Lerp(-width * 0.5f, width * 0.5f, vx);
                    float scallop = (z == segsZ || z == 0) ? -Mathf.Abs(Mathf.Sin(vx * Mathf.PI * 8f)) * 0.045f : 0f;
                    verts.Add(new Vector3(px, slopeY + dome + scallop, pz));
                    uvs.Add(new Vector2(vx, vz));
                }
            }

            int row = segsX + 1;
            for (int z = 0; z < segsZ; z++)
            {
                for (int x = 0; x < segsX; x++)
                {
                    int i0 = z * row + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + row;
                    int i3 = i2 + 1;
                    // Single clean winding (double-sided handled by giving proper top/bottom vertices or material Cull Off!)
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            // Add clean mirrored underside shell offset slightly down (-0.022m) so awning has solid cloth thickness!
            int baseCount = verts.Count;
            for (int i = 0; i < baseCount; i++)
            {
                verts.Add(verts[i] + Vector3.down * 0.022f);
                uvs.Add(uvs[i]);
            }
            for (int z = 0; z < segsZ; z++)
            {
                for (int x = 0; x < segsX; x++)
                {
                    int i0 = baseCount + z * row + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + row;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }

            var mesh = new Mesh { name = "Mesh_ScallopedAwning" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject MakePart(string name, Mesh mesh, Material mat, Transform parent, Vector3 localPos, Vector3 localRot, Vector3 localScale, bool addCollider = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localRot;
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (addCollider) go.AddComponent<MeshCollider>();
            return go;
        }

        public static GameObject MakePrimitive(string name, PrimitiveType type, Material mat, Transform parent, Vector3 localPos, Vector3 localRot, Vector3 localScale, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localRot;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        public static GameObject BuildSpokedWheel(string name, Transform parent, Vector3 localPos, float radius, Material rimMat, Material woodMat, Material metalMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            // Tire ring
            var tire = MakePrimitive("Tire", PrimitiveType.Cylinder, rimMat, root.transform, Vector3.zero, new Vector3(0, 0, 90), new Vector3(radius * 2f, 0.036f, radius * 2f));
            // Inner bright rim
            MakePrimitive("Rim", PrimitiveType.Cylinder, woodMat, root.transform, Vector3.zero, new Vector3(0, 0, 90), new Vector3(radius * 1.66f, 0.042f, radius * 1.66f));
            // Hub
            MakePrimitive("Hub", PrimitiveType.Cylinder, metalMat, root.transform, Vector3.zero, new Vector3(0, 0, 90), new Vector3(radius * 0.34f, 0.065f, radius * 0.34f));

            // 8 spokes
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                MakePrimitive($"Spoke_{i}", PrimitiveType.Cube, metalMat, root.transform, Vector3.zero, new Vector3(a, 0, 0), new Vector3(0.022f, radius * 1.62f, 0.022f));
            }
            return root;
        }

        public static GameObject BuildStylizedNpc(string name, Transform parent, Color skin, Color topColor, Color bottomColor, Color hairColor, int styleIndex)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            var skinMat = GamePalette.MakeToon($"Mat_{name}_Skin", skin, 0.25f, 0.06f, 0.004f);
            var topMat = GamePalette.MakeToon($"Mat_{name}_Top", topColor, 0.22f, 0.05f, 0.0045f);
            var botMat = GamePalette.MakeToon($"Mat_{name}_Bot", bottomColor, 0.20f, 0.05f, 0.0045f);
            var hairMat = GamePalette.MakeToon($"Mat_{name}_Hair", hairColor, 0.18f, 0.16f, 0.003f);
            var shoeMat = GamePalette.MakeToon($"Mat_{name}_Shoe", GamePalette.OutlineInk, 0.1f, 0.12f, 0.002f);

            // Legs & Shoes
            MakePrimitive("Leg_L", PrimitiveType.Capsule, botMat, root.transform, new Vector3(-0.105f, 0.42f, 0), new Vector3(0, 0, -2), new Vector3(0.145f, 0.42f, 0.145f));
            MakePrimitive("Leg_R", PrimitiveType.Capsule, botMat, root.transform, new Vector3(0.105f, 0.42f, 0), new Vector3(0, 0, 2), new Vector3(0.145f, 0.42f, 0.145f));
            MakePrimitive("Shoe_L", PrimitiveType.Sphere, shoeMat, root.transform, new Vector3(-0.105f, 0.06f, 0.055f), Vector3.zero, new Vector3(0.13f, 0.10f, 0.24f));
            MakePrimitive("Shoe_R", PrimitiveType.Sphere, shoeMat, root.transform, new Vector3(0.105f, 0.06f, 0.055f), Vector3.zero, new Vector3(0.13f, 0.10f, 0.24f));

            // Torso (slightly rounded stylized silhouette)
            float torsoScaleX = styleIndex == 1 ? 0.44f : 0.40f;
            MakePrimitive("Torso", PrimitiveType.Capsule, topMat, root.transform, new Vector3(0, 1.05f, 0), Vector3.zero, new Vector3(torsoScaleX, 0.36f, 0.28f));

            if (styleIndex == 1)
            {
                // Aunty dupatta drape & saree skirt
                MakePrimitive("SareeSkirt", PrimitiveType.Cylinder, topMat, root.transform, new Vector3(0, 0.48f, 0), Vector3.zero, new Vector3(0.42f, 0.38f, 0.35f));
                MakePrimitive("Dupatta", PrimitiveType.Cube, GamePalette.MakeToon("Mat_Dupatta", GamePalette.Marigold), root.transform, new Vector3(0.08f, 1.07f, 0.13f), new Vector3(0, 0, 24), new Vector3(0.13f, 0.50f, 0.05f));
            }
            else if (styleIndex == 2)
            {
                // Student backpack
                MakePrimitive("Backpack", PrimitiveType.Cube, GamePalette.MakeToon("Mat_Bag", GamePalette.RoyalTeal), root.transform, new Vector3(0, 1.08f, -0.19f), new Vector3(6, 0, 0), new Vector3(0.29f, 0.36f, 0.15f));
            }
            else
            {
                // Commuter satchel strap + bag
                MakePrimitive("Satchel", PrimitiveType.Cube, GamePalette.MakeToon("Mat_Satchel", GamePalette.DarkWood), root.transform, new Vector3(0.24f, 0.80f, 0.02f), new Vector3(0, 0, 8), new Vector3(0.09f, 0.24f, 0.28f));
            }

            // Arms tucked naturally to shoulders (no floating side gaps!)
            MakePrimitive("Arm_L", PrimitiveType.Capsule, topMat, root.transform, new Vector3(-0.225f, 1.00f, 0.01f), new Vector3(4, 0, 4), new Vector3(0.115f, 0.27f, 0.115f));
            MakePrimitive("Arm_R", PrimitiveType.Capsule, topMat, root.transform, new Vector3(0.225f, 1.00f, 0.01f), new Vector3(4, 0, -4), new Vector3(0.115f, 0.27f, 0.115f));
            MakePrimitive("Hand_L", PrimitiveType.Sphere, skinMat, root.transform, new Vector3(-0.242f, 0.75f, 0.028f), Vector3.zero, new Vector3(0.085f, 0.085f, 0.085f));
            MakePrimitive("Hand_R", PrimitiveType.Sphere, skinMat, root.transform, new Vector3(0.242f, 0.75f, 0.028f), Vector3.zero, new Vector3(0.085f, 0.085f, 0.085f));

            // Head & expressive eyes/nose/hair
            var head = new GameObject("Head");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0, 1.50f, 0);
            MakePrimitive("Skull", PrimitiveType.Sphere, skinMat, head.transform, Vector3.zero, Vector3.zero, new Vector3(0.29f, 0.31f, 0.29f));
            MakePrimitive("HairCap", PrimitiveType.Sphere, hairMat, head.transform, new Vector3(0, 0.055f, -0.025f), Vector3.zero, new Vector3(0.305f, 0.26f, 0.295f));
            if (styleIndex == 1)
                MakePrimitive("HairBun", PrimitiveType.Sphere, hairMat, head.transform, new Vector3(0, 0.04f, -0.17f), Vector3.zero, new Vector3(0.13f, 0.13f, 0.13f));

            // Eyes & Nose
            MakePrimitive("Eye_L", PrimitiveType.Sphere, shoeMat, head.transform, new Vector3(-0.06f, 0.01f, 0.135f), Vector3.zero, new Vector3(0.03f, 0.038f, 0.025f));
            MakePrimitive("Eye_R", PrimitiveType.Sphere, shoeMat, head.transform, new Vector3(0.06f, 0.01f, 0.135f), Vector3.zero, new Vector3(0.03f, 0.038f, 0.025f));
            MakePrimitive("Nose", PrimitiveType.Sphere, skinMat, head.transform, new Vector3(0, -0.028f, 0.148f), Vector3.zero, new Vector3(0.045f, 0.04f, 0.05f));

            if (styleIndex == 0)
            {
                // Commuter mustache + glasses bar
                MakePrimitive("Mustache", PrimitiveType.Cube, hairMat, head.transform, new Vector3(0, -0.072f, 0.138f), Vector3.zero, new Vector3(0.095f, 0.022f, 0.025f));
            }
            if (styleIndex == 1)
            {
                // Bindi accent
                MakePrimitive("Bindi", PrimitiveType.Sphere, GamePalette.MakeToon("Mat_Bindi", GamePalette.Vermilion), head.transform, new Vector3(0, 0.055f, 0.146f), Vector3.zero, new Vector3(0.018f, 0.018f, 0.01f));
            }

            return root;
        }
    }
}
