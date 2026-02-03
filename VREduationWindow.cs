using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using OpenTK.Mathematics;
using VREducation.UI;
using VREducation.Controllers;

namespace VREducation
{
    public class VREducationWindow : GameWindow
    {
        private UIManager uiManager;
        private StereoRenderer stereoRenderer;
        private ModelViewer modelViewer;
        private VideoPlayer360 videoPlayer;
        
        private AppState currentState = AppState.MainMenu;
        private float yaw, pitch;
        private bool isUIMode = true;

        public VREducationWindow(GameWindowSettings gws, NativeWindowSettings nws)
            : base(gws, nws) { }

        protected override void OnLoad()
        {
            GL.ClearColor(0.05f, 0.05f, 0.05f, 1f);
            GL.Enable(EnableCap.DepthTest);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            uiManager = new UIManager(Size.X, Size.Y);
            stereoRenderer = new StereoRenderer(Size.X, Size.Y);
            modelViewer = new ModelViewer(Size.X, Size.Y);
            videoPlayer = new VideoPlayer360(Size.X, Size.Y);

            uiManager.OnSubjectSelected += HandleSubjectSelected;
            uiManager.On360VideoSelected += Handle360VideoSelected;
            uiManager.OnModelSelected += HandleModelSelected;
            uiManager.OnBackToMenu += HandleBackToMenu;
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            var keyboard = KeyboardState;
            var mouse = MouseState;

            if (keyboard.IsKeyPressed(Keys.Escape))
            {
                isUIMode = !isUIMode;
                CursorState = isUIMode ? CursorState.Normal : CursorState.Grabbed;
            }

            if (!isUIMode)
            {
                yaw += mouse.Delta.X * 0.002f;
                pitch -= mouse.Delta.Y * 0.002f;
                pitch = MathHelper.Clamp(pitch, -1.5f, 1.5f);

                if (currentState == AppState.Viewing360)
                {
                    videoPlayer.SetRotation(yaw, pitch);
                }
                else if (currentState == AppState.ViewingModel)
                {
                    modelViewer.SetRotation(yaw, pitch);
                    
                    // Model rotation controls - rotate on its own axes
                    float modelRotSpeed = 2.0f * (float)args.Time;
                    float rotX = 0f, rotY = 0f, rotZ = 0f;
                    
                    // Arrow keys for X and Y rotation
                    if (keyboard.IsKeyPressed(Keys.Left))
                        rotY -= modelRotSpeed;
                    if (keyboard.IsKeyPressed(Keys.Right))
                        rotY += modelRotSpeed;
                    if (keyboard.IsKeyPressed(Keys.Up))
                        rotX -= modelRotSpeed;
                    if (keyboard.IsKeyPressed(Keys.Down))
                        rotX += modelRotSpeed;
                    
                    // WASD for Z rotation
                    if (keyboard.IsKeyPressed(Keys.W))
                        rotZ += modelRotSpeed;
                    if (keyboard.IsKeyPressed(Keys.S))
                        rotZ -= modelRotSpeed;
                    
                    if (rotX != 0 || rotY != 0 || rotZ != 0)
                        modelViewer.RotateModelAxis(rotX, rotY, rotZ);
                }
            }

            uiManager.Update((float)args.Time, mouse, keyboard);
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            switch (currentState)
            {
                case AppState.MainMenu:
                case AppState.SubjectMenu:
                case AppState.ModelSelection:
                    stereoRenderer.RenderBackground();
                    break;
                case AppState.Viewing360:
                    videoPlayer.Render();
                    break;
                case AppState.ViewingModel:
                    modelViewer.Render();
                    break;
            }

            if (isUIMode)
            {
                uiManager.Render();
            }

            SwapBuffers();
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            GL.Viewport(0, 0, e.Width, e.Height);
            uiManager.Resize(e.Width, e.Height);
            stereoRenderer.Resize(e.Width, e.Height);
            modelViewer.Resize(e.Width, e.Height);
            videoPlayer.Resize(e.Width, e.Height);
        }

        private void HandleSubjectSelected(string subject)
        {
            currentState = AppState.ModelSelection;
            uiManager.ShowModelSelectionMenu(subject);
        }

        private void Handle360VideoSelected(string filePath)
        {
            currentState = AppState.Viewing360;
            videoPlayer.LoadMedia(filePath);
            isUIMode = false;
            CursorState = CursorState.Grabbed;
        }

        private void HandleModelSelected(string modelPath)
        {
            currentState = AppState.ViewingModel;
            modelViewer.LoadModel(modelPath);
            isUIMode = false;
            CursorState = CursorState.Grabbed;
        }

        private void HandleBackToMenu()
        {
            currentState = AppState.MainMenu;
            isUIMode = true;
            CursorState = CursorState.Normal;
            yaw = 0;
            pitch = 0;
            modelViewer.ResetRotation();
        }

        protected override void OnUnload()
        {
            uiManager?.Dispose();
            modelViewer?.Dispose();
            videoPlayer?.Dispose();
        }
    }

    public enum AppState
    {
        MainMenu,
        SubjectMenu,
        ModelSelection,
        Viewing360,
        ViewingModel
    }
}