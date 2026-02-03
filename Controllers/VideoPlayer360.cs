using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using StbImageSharp;
using System;
using System.Collections.Generic;
using System.IO;

namespace VREducation.Controllers
{
    public class VideoPlayer360 : IDisposable
    {
        private int width, height;
        private int vao, vbo, ebo;
        private int shaderProgram, texture;
        private int indexCount;
        private float yaw, pitch;
        private const float IPD = 0.064f;

        public VideoPlayer360(int w, int h)
        {
            width = w;
            height = h;
            InitializeShaders();
            CreateSphere(64, 64);
        }

        private void InitializeShaders()
        {
            string vertexShader = @"
#version 330 core
layout (location = 0) in vec3 aPos;
layout (location = 1) in vec2 aTexCoord;

uniform mat4 view;
uniform mat4 projection;

out vec2 TexCoord;

void main()
{
    TexCoord = aTexCoord;
    gl_Position = projection * view * vec4(aPos, 1.0);
}";

            string fragmentShader = @"
#version 330 core
in vec2 TexCoord;
out vec4 FragColor;

uniform sampler2D texture1;

void main()
{
    FragColor = texture(texture1, TexCoord);
}";

            int vs = GL.CreateShader(ShaderType.VertexShader);
            GL.ShaderSource(vs, vertexShader);
            GL.CompileShader(vs);

            int fs = GL.CreateShader(ShaderType.FragmentShader);
            GL.ShaderSource(fs, fragmentShader);
            GL.CompileShader(fs);

            shaderProgram = GL.CreateProgram();
            GL.AttachShader(shaderProgram, vs);
            GL.AttachShader(shaderProgram, fs);
            GL.LinkProgram(shaderProgram);

            GL.DeleteShader(vs);
            GL.DeleteShader(fs);
        }

        private void CreateSphere(int lon, int lat)
        {
            List<float> vertices = new List<float>();
            List<uint> indices = new List<uint>();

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
            GL.BufferData(BufferTarget.ArrayBuffer, vertices.Count * sizeof(float),
                vertices.ToArray(), BufferUsageHint.StaticDraw);

            GL.BindBuffer(BufferTarget.ElementArrayBuffer, ebo);
            GL.BufferData(BufferTarget.ElementArrayBuffer, indices.Count * sizeof(uint),
                indices.ToArray(), BufferUsageHint.StaticDraw);

            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);

            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);
        }

        public void LoadMedia(string path)
        {
            if (File.Exists(path))
            {
                var img = ImageResult.FromStream(File.OpenRead(path), ColorComponents.RedGreenBlue);
                
                if (texture != 0)
                {
                    GL.DeleteTexture(texture);
                }

                texture = GL.GenTexture();
                GL.BindTexture(TextureTarget.Texture2D, texture);

                GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb,
                    img.Width, img.Height, 0, PixelFormat.Rgb, PixelType.UnsignedByte, img.Data);

                GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
            }
        }

        public void SetRotation(float y, float p)
        {
            yaw = y;
            pitch = p;
        }

        public void Render()
        {
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
            GL.Enable(EnableCap.DepthTest);

            Matrix4 rotation = Matrix4.CreateRotationX(pitch) * Matrix4.CreateRotationY(yaw);
            float aspect = (width / 2f) / height;

            Matrix4 projection = Matrix4.CreatePerspectiveFieldOfView(
                MathHelper.DegreesToRadians(90f), aspect, 0.01f, 1000f);

            GL.UseProgram(shaderProgram);
            GL.BindTexture(TextureTarget.Texture2D, texture);
            GL.BindVertexArray(vao);

            GL.Disable(EnableCap.CullFace);
            GL.DepthFunc(DepthFunction.Lequal);

            GL.Viewport(0, 0, width / 2, height);
            Matrix4 leftView = Matrix4.CreateTranslation(-IPD / 2, 0, 0) * rotation;
            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "view"), false, ref leftView);
            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "projection"), false, ref projection);
            GL.DrawElements(PrimitiveType.Triangles, indexCount, DrawElementsType.UnsignedInt, 0);

            GL.Viewport(width / 2, 0, width / 2, height);
            Matrix4 rightView = Matrix4.CreateTranslation(IPD / 2, 0, 0) * rotation;
            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "view"), false, ref rightView);
            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "projection"), false, ref projection);
            GL.DrawElements(PrimitiveType.Triangles, indexCount, DrawElementsType.UnsignedInt, 0);
        }

        public void Resize(int w, int h)
        {
            width = w;
            height = h;
        }

        public void Dispose()
        {
            GL.DeleteVertexArray(vao);
            GL.DeleteBuffer(vbo);
            GL.DeleteBuffer(ebo);
            GL.DeleteProgram(shaderProgram);
            if (texture != 0)
            {
                GL.DeleteTexture(texture);
            }
        }
    }
}