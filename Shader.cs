using OpenTK.Graphics.OpenGL4;
using System.IO;

namespace SimpleVRTest
{
    public static class Shader
    {
        public static int Load(string vert, string frag)
        {
            int v = GL.CreateShader(ShaderType.VertexShader);
            GL.ShaderSource(v, File.ReadAllText(vert));
            GL.CompileShader(v);

            int f = GL.CreateShader(ShaderType.FragmentShader);
            GL.ShaderSource(f, File.ReadAllText(frag));
            GL.CompileShader(f);

            int p = GL.CreateProgram();
            GL.AttachShader(p, v);
            GL.AttachShader(p, f);
            GL.LinkProgram(p);

            return p;
        }
    }
}
