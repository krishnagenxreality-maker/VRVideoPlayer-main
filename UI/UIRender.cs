using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.GraphicsLibraryFramework;
using OpenTK.Mathematics;
using System;

namespace VREducation.UI
{
    public class UIRenderer : IDisposable
    {
        private int width, height;
        private int shaderProgram;
        private int vao, vbo;
        private Vector2 mousePos;
        private bool mouseClicked;
        
        private float[] hoveredButton = null;

        public UIRenderer(int w, int h)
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
out vec2 fragPos;
void main()
{
    fragPos = aPos;
    gl_Position = projection * vec4(aPos, 0.0, 1.0);
}";

            string fragmentShader = @"
#version 330 core
in vec2 fragPos;
out vec4 FragColor;
uniform vec4 color;
uniform vec2 size;
uniform float cornerRadius;
void main()
{
    vec2 pos = fragPos;
    vec2 halfSize = size * 0.5;
    vec2 dist = abs(pos) - halfSize + cornerRadius;
    float d = length(max(dist, 0.0)) - cornerRadius;
    float alpha = 1.0 - smoothstep(-1.0, 1.0, d);
    FragColor = vec4(color.rgb, color.a * alpha);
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

        public void BeginFrame()
        {
            GL.Disable(EnableCap.DepthTest);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
        }

        public void EndFrame()
        {
            GL.Enable(EnableCap.DepthTest);
        }

        public bool DrawButton(string text, float x, float y, float w, float h)
        {
            bool isHovered = mousePos.X >= x && mousePos.X <= x + w && 
                           mousePos.Y >= y && mousePos.Y <= y + h;
            
            float[] baseColor = isHovered ? 
                new float[] { 0.3f, 0.4f, 0.6f, 0.7f } : 
                new float[] { 0.15f, 0.2f, 0.3f, 0.5f };

            DrawRoundedRect(x, y, w, h, 15, baseColor);
            
            DrawRoundedRect(x + 2, y + 2, w - 4, h - 4, 13, 
                new float[] { 1f, 1f, 1f, 0.05f });

            // Use ImGui for text rendering with proper font
            DrawText(text, x + w / 2 - text.Length * 6, y + h / 2 - 12, 24, 
                new float[] { 0.9f, 0.95f, 1f, 1f });

            bool clicked = isHovered && mouseClicked;
            mouseClicked = false;
            return clicked;
        }

        public void DrawRoundedRect(float x, float y, float w, float h, float radius, float[] color)
        {
            GL.UseProgram(shaderProgram);

            Matrix4 projection = Matrix4.CreateOrthographicOffCenter(0, width, height, 0, -1, 1);
            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "projection"), false, ref projection);

            Matrix4 model = Matrix4.CreateScale(w / 2, h / 2, 1) * 
                          Matrix4.CreateTranslation(x + w / 2, y + h / 2, 0);
            
            Vector2 size = new Vector2(w, h);
            GL.Uniform2(GL.GetUniformLocation(shaderProgram, "size"), ref size);
            GL.Uniform1(GL.GetUniformLocation(shaderProgram, "cornerRadius"), radius);
            GL.Uniform4(GL.GetUniformLocation(shaderProgram, "color"), color[0], color[1], color[2], color[3]);

            Matrix4 finalTransform = model * projection;
            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "projection"), false, ref finalTransform);

            GL.BindVertexArray(vao);
            GL.DrawArrays(PrimitiveType.Triangles, 0, 6);
        }

        public void DrawText(string text, float x, float y, float size, float[] color)
        {
            // Draw text using improved bitmap-style font
            float charWidth = size * 0.6f;
            float charHeight = size;
            
            for (int i = 0; i < text.Length; i++)
            {
                char c = char.ToUpper(text[i]);
                if (c == ' ')
                {
                    x += charWidth * 0.5f;
                    continue;
                }
                
                DrawBitmapCharacter(c, x, y, size, color);
                x += charWidth;
            }
        }
        
        private void DrawBitmapCharacter(char c, float x, float y, float size, float[] color)
        {
            float w = size * 0.6f;
            float h = size;
            float bar = size * 0.12f;
            float[] fg = color ?? new float[] { 1f, 1f, 1f, 1f };
            
            switch (c)
            {
                // Uppercase letters - solid/bold style
                case 'A': // Triangle with bar
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.5f, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h * 0.5f, bar, h * 0.5f, 1, fg);
                    DrawRoundedRect(x + w * 0.75f, y + h * 0.5f, bar, h * 0.5f, 1, fg);
                    DrawRoundedRect(x + w * 0.35f, y, bar, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.55f, y, bar, bar, 1, fg);
                    break;
                case 'B':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.75f, y + bar, bar, h * 0.35f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.75f, y + h * 0.5f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case 'C':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case 'D':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, w * 0.65f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.7f, y + bar, bar, h * 0.8f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h - bar, w * 0.65f, bar, 1, fg);
                    break;
                case 'E':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, w * 0.75f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.65f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h - bar, w * 0.75f, bar, 1, fg);
                    break;
                case 'F':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, w * 0.75f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.65f, bar, 1, fg);
                    break;
                case 'G':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.7f, y + h * 0.45f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.4f, y + h * 0.45f, w * 0.3f, bar, 1, fg);
                    break;
                case 'H':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.75f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    break;
                case 'I':
                    DrawRoundedRect(x + w * 0.4f, y, bar, h, 1, fg);
                    break;
                case 'J':
                    DrawRoundedRect(x + w * 0.65f, y, bar, h * 0.85f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h - bar, w * 0.65f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.7f, bar, bar * 2, 1, fg);
                    break;
                case 'K':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.7f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.7f, y + h * 0.55f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.4f, y + h * 0.45f, w * 0.35f, bar, 1, fg);
                    break;
                case 'L':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h - bar, w * 0.75f, bar, 1, fg);
                    break;
                case 'M':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.35f, y, bar, h * 0.55f, 1, fg);
                    DrawRoundedRect(x + w * 0.55f, y, bar, h * 0.55f, 1, fg);
                    break;
                case 'N':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.45f, y, bar, h, 1, fg);
                    break;
                case 'O':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case 'P':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y + bar, bar, h * 0.35f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.7f, bar, 1, fg);
                    break;
                case 'Q':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.65f, y + h * 0.6f, bar, h * 0.35f, 1, fg);
                    break;
                case 'R':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y + bar, bar, h * 0.35f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.65f, y + h * 0.5f, bar, h * 0.5f, 1, fg);
                    break;
                case 'S':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h * 0.4f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y + h * 0.5f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case 'T':
                    DrawRoundedRect(x + w * 0.1f, y, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.4f, y, bar, h, 1, fg);
                    break;
                case 'U':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h * 0.85f, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h * 0.85f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h - bar, w * 0.8f, bar, 1, fg);
                    break;
                case 'V':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h * 0.7f, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h * 0.7f, 1, fg);
                    DrawRoundedRect(x + w * 0.4f, y + h * 0.6f, bar, h * 0.4f, 1, fg);
                    break;
                case 'W':
                    DrawRoundedRect(x + w * 0.05f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.3f, y, bar, h * 0.65f, 1, fg);
                    DrawRoundedRect(x + w * 0.55f, y, bar, h * 0.65f, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    break;
                case 'X':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.35f, y + h * 0.4f, w * 0.3f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.55f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y + h * 0.55f, bar, h * 0.45f, 1, fg);
                    break;
                case 'Y':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.4f, y + h * 0.4f, bar, h * 0.6f, 1, fg);
                    break;
                case 'Z':
                    DrawRoundedRect(x + w * 0.1f, y, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.55f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h - bar, w * 0.8f, bar, 1, fg);
                    break;
                    
                // Numbers
                case '0':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case '1':
                    DrawRoundedRect(x + w * 0.4f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.2f, y, bar, bar, 1, fg);
                    break;
                case '2':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.5f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case '3':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h * 0.45f, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case '4':
                    DrawRoundedRect(x + w * 0.1f, y, bar, h * 0.55f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    break;
                case '5':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y + h * 0.5f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case '6':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y + h * 0.5f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case '7':
                    DrawRoundedRect(x + w * 0.1f, y, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    break;
                case '8':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.5f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y + h * 0.5f, bar, h * 0.45f, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case '9':
                    DrawRoundedRect(x + w * 0.15f, y, w * 0.7f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y, bar, h * 0.5f, 1, fg);
                    DrawRoundedRect(x + w * 0.8f, y, bar, h, 1, fg);
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.15f, y + h - bar, w * 0.7f, bar, 1, fg);
                    break;
                case ':':
                    DrawRoundedRect(x + w * 0.35f, y + h * 0.25f, bar, bar, 1, fg);
                    DrawRoundedRect(x + w * 0.35f, y + h * 0.7f, bar, bar, 1, fg);
                    break;
                case '.':
                    DrawRoundedRect(x + w * 0.35f, y + h - bar * 2, bar, bar, 1, fg);
                    break;
                case '-':
                    DrawRoundedRect(x + w * 0.1f, y + h * 0.45f, w * 0.8f, bar, 1, fg);
                    break;
                default:
                    // Placeholder
                    DrawRoundedRect(x, y, w, h, 2, fg);
                    break;
            }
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
