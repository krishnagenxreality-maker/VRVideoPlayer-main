using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace VREducation.Controllers
{
    public class StereoRenderer
    {
        private int width, height;
        private int shaderProgram;
        private int vao, vbo;

        public StereoRenderer(int w, int h)
        {
            width = w;
            height = h;
            InitializeShaders();
            InitializeQuad();
        }

        private void InitializeShaders()
        {
            string vertexShader = @"
#version 330 core
layout (location = 0) in vec2 aPos;
out vec2 TexCoord;
void main()
{
    TexCoord = aPos * 0.5 + 0.5;
    gl_Position = vec4(aPos, 0.0, 1.0);
}";

            string fragmentShader = @"
#version 330 core
in vec2 TexCoord;
out vec4 FragColor;
void main()
{
    vec3 color1 = vec3(0.05, 0.1, 0.15);
    vec3 color2 = vec3(0.1, 0.15, 0.25);
    vec3 finalColor = mix(color1, color2, TexCoord.y);
    FragColor = vec4(finalColor, 1.0);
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

        private void InitializeQuad()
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

        public void RenderBackground()
        {
            GL.UseProgram(shaderProgram);
            GL.BindVertexArray(vao);
            GL.DrawArrays(PrimitiveType.Triangles, 0, 6);
        }

        public void Resize(int w, int h)
        {
            width = w;
            height = h;
        }
    }
}