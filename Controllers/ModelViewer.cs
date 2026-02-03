using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using StbImageSharp;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace VREducation.Controllers
{
    public class ModelViewer : IDisposable
    {
        private int width, height;
        private int shaderProgram;
        private int vao, vbo, ebo;
        private int indexCount;
        private int texture;
        private bool hasTexture;
        private Vector3 modelColor = new Vector3(0.3f, 0.6f, 0.9f);
        
        private float yaw, pitch;
        private float modelRotationX, modelRotationY, modelRotationZ;
        private const float IPD = 0.064f;
        private string currentModel;

        public ModelViewer(int w, int h)
        {
            width = w;
            height = h;
            InitializeShaders();
            LoadDefaultModel();
        }

        private void InitializeShaders()
        {
            string vertexShader = @"
#version 330 core
layout (location = 0) in vec3 aPos;
layout (location = 1) in vec3 aNormal;
layout (location = 2) in vec2 aTexCoord;

uniform mat4 model;
uniform mat4 view;
uniform mat4 projection;

out vec3 Normal;
out vec3 FragPos;
out vec2 TexCoord;

void main()
{
    FragPos = vec3(model * vec4(aPos, 1.0));
    Normal = mat3(transpose(inverse(model))) * aNormal;
    TexCoord = aTexCoord;
    gl_Position = projection * view * vec4(FragPos, 1.0);
}";

            string fragmentShader = @"
#version 330 core
in vec3 Normal;
in vec3 FragPos;
in vec2 TexCoord;
out vec4 FragColor;

uniform vec3 lightPos;
uniform vec3 viewPos;
uniform vec3 objectColor;
uniform sampler2D texture1;
uniform bool useTexture;

void main()
{
    vec3 norm = normalize(Normal);
    vec3 lightDir = normalize(lightPos - FragPos);
    
    float diff = max(dot(norm, lightDir), 0.0);
    vec3 diffuse = diff * vec3(1.0);
    
    vec3 ambient = 0.3 * vec3(1.0);

    vec3 baseColor = objectColor;
    if (useTexture)
    {
        baseColor *= texture(texture1, TexCoord).rgb;
    }
    
    vec3 result = (ambient + diffuse) * baseColor;
    FragColor = vec4(result, 1.0);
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

        private void LoadDefaultModel()
        {
            List<float> vertices = new List<float>();
            List<uint> indices = new List<uint>();

            float size = 1.0f;
            float[] cubeVertices = {
                -size, -size, -size,  0, 0, -1, 0, 0,
                 size, -size, -size,  0, 0, -1, 0, 0,
                 size,  size, -size,  0, 0, -1, 0, 0,
                -size,  size, -size,  0, 0, -1, 0, 0,
                
                -size, -size,  size,  0, 0, 1, 0, 0,
                 size, -size,  size,  0, 0, 1, 0, 0,
                 size,  size,  size,  0, 0, 1, 0, 0,
                -size,  size,  size,  0, 0, 1, 0, 0,
            };

            uint[] cubeIndices = {
                0, 1, 2, 2, 3, 0,
                4, 5, 6, 6, 7, 4,
                0, 1, 5, 5, 4, 0,
                2, 3, 7, 7, 6, 2,
                0, 3, 7, 7, 4, 0,
                1, 2, 6, 6, 5, 1
            };

            vertices.AddRange(cubeVertices);
            indices.AddRange(cubeIndices);

            UploadMesh(vertices, indices);
        }

        public void LoadModel(string path)
        {
            string resolved = ResolvePath(path);
            if (!File.Exists(resolved))
            {
                Console.WriteLine($"Model not found: {path}");
                return;
            }

            if (LoadObj(resolved))
            {
                currentModel = resolved;
            }
        }

        private static string ResolvePath(string path)
        {
            if (File.Exists(path))
            {
                return path;
            }

            string baseDir = AppContext.BaseDirectory;
            string candidate = Path.Combine(baseDir, path);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            string projectCandidate = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", path));
            if (File.Exists(projectCandidate))
            {
                return projectCandidate;
            }

            return path;
        }

        private bool LoadObj(string path)
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var texCoords = new List<Vector2>();
            var faces = new List<string[]>();
            string materialFile = null;

            try
            {
                foreach (string rawLine in File.ReadLines(path))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line[0] == '#')
                    {
                        continue;
                    }

                    if (line.StartsWith("mtllib "))
                    {
                        materialFile = line.Substring(7).Trim();
                    }
                    else if (line.StartsWith("v "))
                    {
                        string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length < 4)
                        {
                            continue;
                        }

                        positions.Add(new Vector3(
                            ParseFloat(parts[1]),
                            ParseFloat(parts[2]),
                            ParseFloat(parts[3])));
                    }
                    else if (line.StartsWith("vn "))
                    {
                        string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length < 4)
                        {
                            continue;
                        }

                        normals.Add(new Vector3(
                            ParseFloat(parts[1]),
                            ParseFloat(parts[2]),
                            ParseFloat(parts[3])));
                    }
                    else if (line.StartsWith("vt "))
                    {
                        string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length < 3)
                        {
                            continue;
                        }

                        texCoords.Add(new Vector2(
                            ParseFloat(parts[1]),
                            ParseFloat(parts[2])));
                    }
                    else if (line.StartsWith("f "))
                    {
                        string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length < 4)
                        {
                            continue;
                        }

                        string[] tokens = new string[parts.Length - 1];
                        Array.Copy(parts, 1, tokens, 0, tokens.Length);
                        faces.Add(tokens);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load model '{path}': {ex.Message}");
                return false;
            }

            if (positions.Count == 0 || faces.Count == 0)
            {
                Console.WriteLine($"No geometry found in '{path}'.");
                return false;
            }

            Vector3 min = positions[0];
            Vector3 max = positions[0];
            for (int i = 1; i < positions.Count; i++)
            {
                min = Vector3.ComponentMin(min, positions[i]);
                max = Vector3.ComponentMax(max, positions[i]);
            }

            Vector3 center = (min + max) * 0.5f;
            float maxExtent = MathF.Max(max.X - min.X, MathF.Max(max.Y - min.Y, max.Z - min.Z));
            float scale = maxExtent > 0.00001f ? 2.0f / maxExtent : 1.0f;

            LoadMaterial(path, materialFile);

            var vertices = new List<float>();
            var indices = new List<uint>();
            var vertexMap = new Dictionary<VertexKey, uint>();

            foreach (string[] tokens in faces)
            {
                var faceIndices = new List<uint>(tokens.Length);
                Vector3 faceNormal = Vector3.UnitZ;
                bool needsFaceNormal = false;

                for (int i = 0; i < tokens.Length; i++)
                {
                    if (TryParseFaceToken(tokens[i], positions.Count, texCoords.Count, normals.Count,
                        out int posIndex, out int texIndex, out int normalIndex))
                    {
                        if (normalIndex < 0)
                        {
                            needsFaceNormal = true;
                        }
                    }
                }

                if (needsFaceNormal && tokens.Length >= 3)
                {
                    if (TryParseFaceToken(tokens[0], positions.Count, texCoords.Count, normals.Count,
                            out int i0, out _, out _) &&
                        TryParseFaceToken(tokens[1], positions.Count, texCoords.Count, normals.Count,
                            out int i1, out _, out _) &&
                        TryParseFaceToken(tokens[2], positions.Count, texCoords.Count, normals.Count,
                            out int i2, out _, out _))
                    {
                        Vector3 p0 = (positions[i0] - center) * scale;
                        Vector3 p1 = (positions[i1] - center) * scale;
                        Vector3 p2 = (positions[i2] - center) * scale;
                        Vector3 cross = Vector3.Cross(p1 - p0, p2 - p0);
                        if (cross.LengthSquared > 0.000001f)
                        {
                            faceNormal = Vector3.Normalize(cross);
                        }
                    }
                }

                foreach (string token in tokens)
                {
                    if (!TryParseFaceToken(token, positions.Count, texCoords.Count, normals.Count,
                        out int posIndex, out int texIndex, out int normalIndex))
                    {
                        continue;
                    }

                    Vector3 pos = (positions[posIndex] - center) * scale;
                    Vector3 normal = (normalIndex >= 0 && normalIndex < normals.Count)
                        ? normals[normalIndex]
                        : faceNormal;
                    Vector2 uv = (texIndex >= 0 && texIndex < texCoords.Count)
                        ? texCoords[texIndex]
                        : Vector2.Zero;

                    uint vertexIndex;
                    if (normalIndex >= 0)
                    {
                        var key = new VertexKey(posIndex, normalIndex, texIndex);
                        if (!vertexMap.TryGetValue(key, out vertexIndex))
                        {
                            vertexIndex = (uint)(vertices.Count / 8);
                            vertices.Add(pos.X);
                            vertices.Add(pos.Y);
                            vertices.Add(pos.Z);
                            vertices.Add(normal.X);
                            vertices.Add(normal.Y);
                            vertices.Add(normal.Z);
                            vertices.Add(uv.X);
                            vertices.Add(uv.Y);

                            vertexMap[key] = vertexIndex;
                        }
                    }
                    else
                    {
                        vertexIndex = (uint)(vertices.Count / 8);
                        vertices.Add(pos.X);
                        vertices.Add(pos.Y);
                        vertices.Add(pos.Z);
                        vertices.Add(normal.X);
                        vertices.Add(normal.Y);
                        vertices.Add(normal.Z);
                        vertices.Add(uv.X);
                        vertices.Add(uv.Y);
                    }

                    faceIndices.Add(vertexIndex);
                }

                for (int i = 1; i + 1 < faceIndices.Count; i++)
                {
                    indices.Add(faceIndices[0]);
                    indices.Add(faceIndices[i]);
                    indices.Add(faceIndices[i + 1]);
                }
            }

            if (vertices.Count == 0 || indices.Count == 0)
            {
                Console.WriteLine($"No drawable geometry found in '{path}'.");
                return false;
            }

            UploadMesh(vertices, indices);
            return true;
        }

        private void LoadMaterial(string objPath, string materialFile)
        {
            modelColor = new Vector3(0.3f, 0.6f, 0.9f);
            hasTexture = false;

            if (texture != 0)
            {
                GL.DeleteTexture(texture);
                texture = 0;
            }

            if (string.IsNullOrWhiteSpace(materialFile))
            {
                return;
            }

            string objDir = Path.GetDirectoryName(objPath) ?? string.Empty;
            string mtlPath = Path.Combine(objDir, materialFile);
            if (!File.Exists(mtlPath))
            {
                return;
            }

            string texturePath = null;
            try
            {
                foreach (string rawLine in File.ReadLines(mtlPath))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line[0] == '#')
                    {
                        continue;
                    }

                    if (line.StartsWith("Kd "))
                    {
                        string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 4)
                        {
                            modelColor = new Vector3(
                                ParseFloat(parts[1]),
                                ParseFloat(parts[2]),
                                ParseFloat(parts[3]));
                        }
                    }
                    else if (line.StartsWith("map_Kd "))
                    {
                        texturePath = line.Substring(7).Trim();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to parse material '{mtlPath}': {ex.Message}");
                return;
            }

            if (!string.IsNullOrWhiteSpace(texturePath))
            {
                string resolved = Path.GetFullPath(Path.Combine(objDir, texturePath));
                if (File.Exists(resolved))
                {
                    texture = LoadTexture(resolved);
                    hasTexture = texture != 0;
                }
            }
        }

        private int LoadTexture(string path)
        {
            using var stream = File.OpenRead(path);
            var img = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);

            int tex = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, tex);

            GL.TexImage2D(TextureTarget.Texture2D, 0,
                PixelInternalFormat.Rgba,
                img.Width, img.Height,
                0, PixelFormat.Rgba,
                PixelType.UnsignedByte,
                img.Data);

            GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.LinearMipmapLinear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);

            return tex;
        }

        private void UploadMesh(List<float> vertices, List<uint> indices)
        {
            indexCount = indices.Count;
            ClearMesh();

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

            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 8 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);

            GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, 8 * sizeof(float), 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);

            GL.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, 8 * sizeof(float), 6 * sizeof(float));
            GL.EnableVertexAttribArray(2);
        }

        private void ClearMesh()
        {
            if (vao != 0)
            {
                GL.DeleteVertexArray(vao);
                vao = 0;
            }

            if (vbo != 0)
            {
                GL.DeleteBuffer(vbo);
                vbo = 0;
            }

            if (ebo != 0)
            {
                GL.DeleteBuffer(ebo);
                ebo = 0;
            }
        }

        private static float ParseFloat(string value)
        {
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        private static int ParseIndex(string value, int count)
        {
            if (count == 0)
            {
                return -1;
            }

            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index))
            {
                return -1;
            }

            if (index < 0)
            {
                index = count + index;
            }
            else
            {
                index -= 1;
            }

            return index;
        }

        private static bool TryParseFaceToken(string token, int positionCount, int texCoordCount, int normalCount,
            out int positionIndex, out int texCoordIndex, out int normalIndex)
        {
            positionIndex = -1;
            texCoordIndex = -1;
            normalIndex = -1;

            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            string[] parts = token.Split('/');
            if (parts.Length == 0 || string.IsNullOrEmpty(parts[0]))
            {
                return false;
            }

            positionIndex = ParseIndex(parts[0], positionCount);
            if (positionIndex < 0 || positionIndex >= positionCount)
            {
                return false;
            }

            if (parts.Length >= 2 && !string.IsNullOrEmpty(parts[1]))
            {
                texCoordIndex = ParseIndex(parts[1], texCoordCount);
                if (texCoordIndex < 0 || texCoordIndex >= texCoordCount)
                {
                    texCoordIndex = -1;
                }
            }

            if (parts.Length >= 3 && !string.IsNullOrEmpty(parts[2]))
            {
                normalIndex = ParseIndex(parts[2], normalCount);
                if (normalIndex < 0 || normalIndex >= normalCount)
                {
                    normalIndex = -1;
                }
            }

            return true;
        }

        public void SetRotation(float y, float p)
        {
            yaw = y;
            pitch = p;
        }

        public void RotateModel(float deltaX, float deltaY)
        {
            modelRotationX += deltaX;
            modelRotationY += deltaY;
        }

        public void RotateModelAxis(float deltaX, float deltaY, float deltaZ)
        {
            modelRotationX += deltaX;
            modelRotationY += deltaY;
            modelRotationZ += deltaZ;
        }

        public void ResetRotation()
        {
            modelRotationX = 0;
            modelRotationY = 0;
            modelRotationZ = 0;
        }

        public void Render()
        {
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
            GL.Enable(EnableCap.DepthTest);

            Matrix4 cameraRotation = Matrix4.CreateRotationX(pitch) * Matrix4.CreateRotationY(yaw);
            Matrix4 modelRotation = Matrix4.CreateRotationZ(modelRotationZ) * Matrix4.CreateRotationX(modelRotationY) * Matrix4.CreateRotationY(modelRotationX);
            Matrix4 modelMatrix = modelRotation * Matrix4.CreateTranslation(0, 0, -5);

            float aspect = (width / 2f) / height;
            Matrix4 projection = Matrix4.CreatePerspectiveFieldOfView(
                MathHelper.DegreesToRadians(90f), aspect, 0.1f, 100f);

            GL.UseProgram(shaderProgram);
            
            Vector3 lightPos = new Vector3(5, 5, 5);
            GL.Uniform3(GL.GetUniformLocation(shaderProgram, "lightPos"), ref lightPos);
            
            GL.Uniform3(GL.GetUniformLocation(shaderProgram, "objectColor"), ref modelColor);
            GL.Uniform1(GL.GetUniformLocation(shaderProgram, "useTexture"), hasTexture ? 1 : 0);

            if (hasTexture && texture != 0)
            {
                GL.ActiveTexture(TextureUnit.Texture0);
                GL.BindTexture(TextureTarget.Texture2D, texture);
                GL.Uniform1(GL.GetUniformLocation(shaderProgram, "texture1"), 0);
            }

            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "model"), false, ref modelMatrix);

            GL.Viewport(0, 0, width / 2, height);
            Matrix4 leftView = Matrix4.CreateTranslation(-IPD / 2, 0, 0) * cameraRotation;
            Vector3 leftViewPos = (Matrix4.Invert(leftView)).ExtractTranslation();
            GL.Uniform3(GL.GetUniformLocation(shaderProgram, "viewPos"), ref leftViewPos);
            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "view"), false, ref leftView);
            GL.UniformMatrix4(GL.GetUniformLocation(shaderProgram, "projection"), false, ref projection);
            
            GL.BindVertexArray(vao);
            GL.DrawElements(PrimitiveType.Triangles, indexCount, DrawElementsType.UnsignedInt, 0);

            GL.Viewport(width / 2, 0, width / 2, height);
            Matrix4 rightView = Matrix4.CreateTranslation(IPD / 2, 0, 0) * cameraRotation;
            Vector3 rightViewPos = (Matrix4.Invert(rightView)).ExtractTranslation();
            GL.Uniform3(GL.GetUniformLocation(shaderProgram, "viewPos"), ref rightViewPos);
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
            ClearMesh();
            if (shaderProgram != 0)
            {
                GL.DeleteProgram(shaderProgram);
                shaderProgram = 0;
            }

            if (texture != 0)
            {
                GL.DeleteTexture(texture);
                texture = 0;
            }
        }

        private readonly struct VertexKey : IEquatable<VertexKey>
        {
            public readonly int Position;
            public readonly int Normal;
            public readonly int TexCoord;

            public VertexKey(int position, int normal, int texCoord)
            {
                Position = position;
                Normal = normal;
                TexCoord = texCoord;
            }

            public bool Equals(VertexKey other)
            {
                return Position == other.Position && Normal == other.Normal && TexCoord == other.TexCoord;
            }

            public override bool Equals(object obj)
            {
                return obj is VertexKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(Position, Normal, TexCoord);
            }
        }
    }
}
