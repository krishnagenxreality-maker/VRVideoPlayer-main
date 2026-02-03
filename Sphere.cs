using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using StbImageSharp;
using System;
using System.Collections.Generic;
using System.IO;

namespace SimpleVRTest
{
    public class Sphere
    {
        private int vao, vbo, ebo;
        private int shader, texture;
        private int indexCount;

        public Sphere()
        {
            shader = Shader.Load("Shaders/sphere.vert", "Shaders/sphere.frag");
            texture = LoadTexture("Assets/test360.jpg");
            CreateSphere(64, 64);
        }

        private void CreateSphere(int lon, int lat)
        {
            List<float> vertices = new();
            List<uint> indices = new();

            for (int y = 0; y <= lat; y++)
            {
                float v = (float)y / lat;
                float theta = v * MathHelper.Pi;

                for (int x = 0; x <= lon; x++)
                {
                    float u = (float)x / lon;
                    float phi = u * MathHelper.TwoPi;

                    float px = MathF.Sin(theta) * MathF.Cos(phi);
                    float py = MathF.Cos(theta);
                    float pz = MathF.Sin(theta) * MathF.Sin(phi);

                    // NOTE: normals inverted by flipping vertex position
                    vertices.Add(-px);
                    vertices.Add(py);
                    vertices.Add(-pz);

                    vertices.Add(u);
                    vertices.Add(1 - v);
                }
            }

            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    uint i0 = (uint)(y * (lon + 1) + x);
                    uint i1 = i0 + 1;
                    uint i2 = i0 + (uint)(lon + 1);
                    uint i3 = i2 + 1;

                    indices.Add(i0);
                    indices.Add(i2);
                    indices.Add(i1);

                    indices.Add(i1);
                    indices.Add(i2);
                    indices.Add(i3);
                }
            }

            indexCount = indices.Count;

            vao = GL.GenVertexArray();
            vbo = GL.GenBuffer();
            ebo = GL.GenBuffer();

            GL.BindVertexArray(vao);

            GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
            GL.BufferData(BufferTarget.ArrayBuffer,
                vertices.Count * sizeof(float),
                vertices.ToArray(),
                BufferUsageHint.StaticDraw);

            GL.BindBuffer(BufferTarget.ElementArrayBuffer, ebo);
            GL.BufferData(BufferTarget.ElementArrayBuffer,
                indices.Count * sizeof(uint),
                indices.ToArray(),
                BufferUsageHint.StaticDraw);

            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);

            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);
        }

        public void Draw(Matrix4 view, float aspect)
        {
            Matrix4 projection = Matrix4.CreatePerspectiveFieldOfView(
                MathHelper.DegreesToRadians(90f),
                aspect,
                0.01f,
                1000f);

            GL.UseProgram(shader);

            GL.UniformMatrix4(GL.GetUniformLocation(shader, "view"), false, ref view);
            GL.UniformMatrix4(GL.GetUniformLocation(shader, "projection"), false, ref projection);

            GL.BindTexture(TextureTarget.Texture2D, texture);
            GL.BindVertexArray(vao);

            GL.Disable(EnableCap.CullFace);
            GL.DepthFunc(DepthFunction.Lequal);

            GL.DrawElements(PrimitiveType.Triangles, indexCount,
                DrawElementsType.UnsignedInt, 0);
        }

        private int LoadTexture(string path)
        {
            var img = ImageResult.FromStream(File.OpenRead(path), ColorComponents.RedGreenBlue);

            int tex = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, tex);

            GL.TexImage2D(TextureTarget.Texture2D, 0,
                PixelInternalFormat.Rgb,
                img.Width, img.Height,
                0, PixelFormat.Rgb,
                PixelType.UnsignedByte,
                img.Data);

            GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);
            return tex;
        }
    }
}
