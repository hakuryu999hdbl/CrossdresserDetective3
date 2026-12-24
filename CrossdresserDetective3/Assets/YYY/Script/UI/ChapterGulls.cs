using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 每群共用一个网格。鸟翼在局部空间拍动，整群沿地图上的椭圆航线滑翔。
internal static class ChapterGulls
{
    public static void Draw(CommandBuffer buffer, Mesh flock, Material material, Transform map, float time)
    {
        void Fly(Vector3 center, float radius, float speed, float phase)
        {
            float angle = speed * time + phase;
            float x = Mathf.Sin(angle);
            float z = Mathf.Cos(angle);
            var position = center + new Vector3(radius * x, 1.1f * Mathf.Sin(angle * 2f), 0.63f * radius * z);
            var forward = new Vector3(z, 0, -0.63f * x) * Mathf.Sign(speed);
            var rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0, 0, -12f * Mathf.Sign(speed));
            var pose = map.localToWorldMatrix * Matrix4x4.TRS(position, rotation, Vector3.one);
            buffer.DrawMesh(flock, pose, material, 0, 1);
        }

        // 三条屋顶上方的航线，以及海湾和园区上空的两条低空航线。
        Fly(new Vector3(-65, 27, 40), 14f, 0.24f, 0.15f);
        Fly(new Vector3(-119, 27, 38), 15f, -0.21f, 1.3f);
        Fly(new Vector3(-37, 26, -9), 17f, -0.19f, 0.4f);
        Fly(new Vector3(-106, 10, -81), 14f, 0.25f, 1.1f);
        Fly(new Vector3(-161, 16, -147), 16f, -0.22f, -0.2f);
    }

    public static Mesh Build()
    {
        // 局部 +Z 为头部方向，左右翼各由肩、腕和收尖的翼梢组成。
        Vector3[] bird =
        {
            new(0, 0, 0.37f), new(-0.065f, 0, 0), new(0.065f, 0, 0),
            new(0, -0.095f, -0.03f), new(0, 0.02f, -0.37f),
            new(-0.43f, 0.18f, 0.09f), new(-0.45f, 0.13f, -0.13f), new(-0.92f, -0.035f, -0.18f),
            new(0.43f, 0.18f, 0.09f), new(0.45f, 0.13f, -0.13f), new(0.92f, -0.035f, -0.18f),
            // 翼下也有厚度，迎着镜头滑翔时不会只剩断续的细线。
            new(-0.43f, 0.055f, -0.02f), new(0.43f, 0.055f, -0.02f)
        };
        int[] triangles =
        {
            0,1,3, 0,3,2, 1,4,3, 2,3,4, 0,2,1, 1,2,4,
            1,5,6, 1,6,4, 5,7,6, 2,9,8, 2,4,9, 8,9,10,
            1,3,11, 1,11,5, 3,6,11, 3,4,6, 5,11,7, 6,7,11,
            2,12,3, 2,8,12, 3,12,9, 3,9,4, 8,10,12, 9,12,10
        };
        var positions = new List<Vector3>();
        var offsets = new List<Vector4>();
        var indices = new List<int>();
        void AddBird(float x, float y, float z, float phase)
        {
            int first = positions.Count;
            positions.AddRange(bird);
            foreach (var vertex in bird) offsets.Add(new Vector4(x, y, z, phase));
            foreach (int index in triangles) indices.Add(first + index);
        }
        AddBird(0, 0, 0, 0);
        AddBird(-2.3f, 0.8f, -1.9f, 2.5f);
        AddBird(1.2f, -0.6f, -3.7f, 4.1f);
        AddBird(-3.7f, 0.2f, -5.5f, 1.3f);
        var mesh = new Mesh { name = "Harbour gulls" };
        mesh.SetVertices(positions);
        mesh.SetUVs(0, offsets);
        mesh.SetTriangles(indices, 0);
        mesh.bounds = new Bounds(new Vector3(-1, 0, -3), Vector3.one * 12f);
        mesh.UploadMeshData(true);
        return mesh;
    }
}
