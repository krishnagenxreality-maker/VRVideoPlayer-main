using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.GraphicsLibraryFramework;
using OpenTK.Mathematics;
using System;

namespace VREducation.Controllers
{
    public class ModelControlPanel : IDisposable
    {
        private int width, height;
        private int shaderProgram;
        private int vao, vbo;
        private Vector2 mousePos;
        private bool mouseClicked;

        public event Action<float, float> OnRotateModel;

        public ModelControlPanel(int w, int h)
        {
            width = w;
            height = h;
            InitializeShaders();
            InitializeBuffers();
        }

        private void InitializeShaders()
        {
            string vertexShader = @"
#version 330 core
layout (location = 0) in vec2 aPos;
uniform mat4 projection;
void main()
{
    gl_Position = projection * vec4(aPos, 0.0, 1.0);
}";

            string fragmentShader = @"
#version 330 core
out vec4 FragColor;
uniform vec4 color;
void main()
{
    FragColor = color;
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

        private void InitializeBuffers()
        {
            float[] vertices = {
                -1, -1,
                 1, -1,
                 1,  1,
                -1, -1,
                 1,  1,
                -1,  1
            };

            vao = GL.GenVertexArray();
            vbo = GL.GenBuffer();

            GL.BindVertexArray(vao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
            GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.StaticDraw);
            
            GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);
        }

        public void Update(MouseState mouse)
        {
            mousePos = new Vector2(mouse.X, mouse.Y);
            mouseClicked = mouse.IsButtonPressed(MouseButton.Left);
        }

        public void Render()
        {
            GL.Disable(EnableCap.DepthTest);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            float buttonSize = 60;
            float centerX = width / 2f;
            float centerY = height - 150f;
            float spacing = 80;

            if (DrawArrowButton(centerX, centerY - spacing, 0, buttonSize))
            {
                OnRotateModel?.Invoke(0, -0.05f);
            }

            if (DrawArrowButton(centerX, centerY + spacing, 180, buttonSize))
            {
                OnRotateModel?.Invoke(0, 0.05f);
            }

            if (DrawArrowButton(centerX - spacing, centerY, 270, buttonSize))
            {
                OnRotateModel?.Invoke(-0.05f, 0);
            }

            if (DrawArrowButton(centerX + spacing, centerY, 90, buttonSize))
            {
                OnRotateModel?.Invoke(0.05f, 0);
            }

            GL.Enable(EnableCap.DepthTest);
        }

        private bool DrawArrowButton(float x, float y, float rotation, float size)
        {
            bool isHovered = Vector2.Distance(mousePos, new Vector2(x, y)) < size / 2;
            
            float[] color = isHovered ? 
                new float[] { 0.4f, 0.6f, 0.9f, 0.9f } : 
                new float[] { 0.3f, 0.4f, 0.6f, 0.7f };

            DrawCircle(x, y, size / 2, color);

            bool clicked = isHovered && mouseClicked;
            mouseClicked = false;
            return clicked;
        }

        private void DrawCircle(float x, float y, float radius, float[] color)
        {
            GL.UseProgram(shaderProgram);

            Matrix4 projection = Matrix4.CreateOrthographicOffCenter(0, width, height, 0, -1, 1);
            Matrix4 model = Matrix4.CreateScale(radius, radius, 1) * 
                          Matrix4.CreateTranslation(x, y, 0);
            
            Matrix4 finalTransform = model * projection;
            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "projection"), false, ref finalTransform);
            GL.Uniform4(GL.GetUniformLocation(shaderProgram, "color"), color[0], color[1], color[2], color[3]);

            GL.BindVertexArray(vao);
            GL.DrawArrays(PrimitiveType.Triangles, 0, 6);
        }

        public void Resize(int w, int h)
        {
            width = w;
            height = h;
        }

        public void Dispose()
        {
            GL.DeleteProgram(shaderProgram);
            GL.DeleteVertexArray(vao);
            GL.DeleteBuffer(vbo);
        }
    }
}