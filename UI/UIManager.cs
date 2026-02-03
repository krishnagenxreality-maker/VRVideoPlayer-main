using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.GraphicsLibraryFramework;
using System;
using System.Collections.Generic;
using System.IO;

namespace VREducation.UI
{
    public class UIManager : IDisposable
    {
        private int width, height;
        private UIRenderer renderer;
        private UIState currentState = UIState.MainMenu;
        private string selectedSubject = "";
        
        private List<string> subjects = new List<string>
        {
            "Biology", "Physics", "Chemistry", "Mathematics",
            "History", "Geography", "Astronomy", "Anatomy"
        };

        private Dictionary<string, List<string>> subjectModels = new Dictionary<string, List<string>>
        {
            { "Biology", new List<string> { "Human Heart", "Cell Structure", "DNA Helix", "Brain Model" } },
            { "Physics", new List<string> { "Atom Model", "Solar System", "Electromagnetic Waves", "Pendulum" } },
            { "Chemistry", new List<string> { "Molecule H2O", "Carbon Structure", "Periodic Table 3D", "Chemical Bonds" } },
            { "Mathematics", new List<string> { "3D Geometry", "Fractal Patterns", "Coordinate System", "Graph Functions" } },
            { "History", new List<string> { "Ancient Pyramids", "Colosseum", "Great Wall", "Parthenon" } },
            { "Geography", new List<string> { "Earth Layers", "Volcano Model", "Tectonic Plates", "Mountain Formation" } },
            { "Astronomy", new List<string> { "Solar System", "Galaxy Model", "Black Hole", "Moon Phases" } },
            { "Anatomy", new List<string> { "Skeleton", "Muscular System", "Digestive System", "Respiratory System" } }
        };

        public event Action<string> OnSubjectSelected;
        public event Action<string> On360VideoSelected;
        public event Action<string> OnModelSelected;
        public event Action OnBackToMenu;

        public UIManager(int w, int h)
        {
            width = w;
            height = h;
            renderer = new UIRenderer(w, h);
        }

        public void Update(float deltaTime, MouseState mouse, KeyboardState keyboard)
        {
            renderer.Update(mouse);
        }

        public void Render()
        {
            renderer.BeginFrame();

            switch (currentState)
            {
                case UIState.MainMenu:
                    RenderMainMenu();
                    break;
                case UIState.SubjectMenu:
                    RenderSubjectMenu();
                    break;
                case UIState.ModelSelection:
                    RenderModelSelection();
                    break;
                case UIState.Video360Menu:
                    Render360Menu();
                    break;
            }

            renderer.EndFrame();
        }

        private void RenderMainMenu()
        {
            float centerX = width / 2f;
            float centerY = height / 2f;
            float buttonWidth = 400;
            float buttonHeight = 80;
            float spacing = 20;

            renderer.DrawText("VR EDUCATION PLATFORM", centerX - 250, centerY - 200, 48, new float[] { 1, 1, 1, 1 });

            if (renderer.DrawButton("SUBJECTS", centerX - buttonWidth / 2, centerY - 50, buttonWidth, buttonHeight))
            {
                currentState = UIState.SubjectMenu;
            }

            if (renderer.DrawButton("360° VIDEO VIEWING", centerX - buttonWidth / 2, centerY + 50, buttonWidth, buttonHeight))
            {
                currentState = UIState.Video360Menu;
            }
        }

        private void RenderSubjectMenu()
        {
            float centerX = width / 2f;
            float startY = 200;
            float buttonWidth = 350;
            float buttonHeight = 70;
            float spacing = 20;
            int columns = 2;

            renderer.DrawText("SELECT SUBJECT", centerX - 150, 100, 40, new float[] { 1, 1, 1, 1 });

            for (int i = 0; i < subjects.Count; i++)
            {
                int row = i / columns;
                int col = i % columns;
                
                float x = centerX - (columns * buttonWidth + spacing) / 2 + col * (buttonWidth + spacing);
                float y = startY + row * (buttonHeight + spacing);

                if (renderer.DrawButton(subjects[i], x, y, buttonWidth, buttonHeight))
                {
                    OnSubjectSelected?.Invoke(subjects[i]);
                    selectedSubject = subjects[i];
                }
            }

            if (renderer.DrawButton("← BACK", 50, height - 100, 150, 60))
            {
                currentState = UIState.MainMenu;
            }
        }

        private void RenderModelSelection()
        {
            float centerX = width / 2f;
            float startY = 200;
            float buttonWidth = 350;
            float buttonHeight = 70;
            float spacing = 20;
            int columns = 2;

            renderer.DrawText(selectedSubject + " - 3D MODELS", centerX - 200, 100, 40, new float[] { 1, 1, 1, 1 });

            if (subjectModels.ContainsKey(selectedSubject))
            {
                var models = subjectModels[selectedSubject];
                
                for (int i = 0; i < models.Count; i++)
                {
                    int row = i / columns;
                    int col = i % columns;
                    
                    float x = centerX - (columns * buttonWidth + spacing) / 2 + col * (buttonWidth + spacing);
                    float y = startY + row * (buttonHeight + spacing);

                    if (renderer.DrawButton(models[i], x, y, buttonWidth, buttonHeight))
                    {
                        string modelPath = ResolveModelPath(selectedSubject, models[i]);
                        if (!string.IsNullOrEmpty(modelPath))
                        {
                            OnModelSelected?.Invoke(modelPath);
                        }
                    }
                }
            }

            if (renderer.DrawButton("← BACK", 50, height - 100, 150, 60))
            {
                currentState = UIState.SubjectMenu;
            }
        }

        private void Render360Menu()
        {
            float centerX = width / 2f;
            float centerY = height / 2f;
            float buttonWidth = 400;
            float buttonHeight = 80;

            renderer.DrawText("360° MEDIA VIEWER", centerX - 180, centerY - 150, 40, new float[] { 1, 1, 1, 1 });

            if (renderer.DrawButton("UPLOAD 360° VIDEO", centerX - buttonWidth / 2, centerY, buttonWidth, buttonHeight))
            {
                string filePath = OpenFileDialog("video");
                if (!string.IsNullOrEmpty(filePath))
                {
                    On360VideoSelected?.Invoke(filePath);
                }
            }

            if (renderer.DrawButton("UPLOAD 360° PHOTO", centerX - buttonWidth / 2, centerY + 100, buttonWidth, buttonHeight))
            {
                string filePath = OpenFileDialog("image");
                if (!string.IsNullOrEmpty(filePath))
                {
                    On360VideoSelected?.Invoke(filePath);
                }
            }

            if (renderer.DrawButton("← BACK", 50, height - 100, 150, 60))
            {
                currentState = UIState.MainMenu;
            }
        }

        public void ShowModelSelectionMenu(string subject)
        {
            selectedSubject = subject;
            currentState = UIState.ModelSelection;
        }

        public void Resize(int w, int h)
        {
            width = w;
            height = h;
            renderer.Resize(w, h);
        }

        private string OpenFileDialog(string type)
        {
            return type == "video" ? "Assets/test360.mp4" : "Assets/test360.jpg";
        }

        private string ResolveModelPath(string subject, string modelName)
        {
            // First try direct conversion
            string modelFileName = modelName.ToLower().Replace(" ", "_");
            string subjectFolder = subject.ToLower();
            string modelPath = $"Assets/Models/{subjectFolder}/{modelFileName}.obj";
            
            if (System.IO.File.Exists(modelPath))
            {
                return modelPath;
            }
            
            // If not found, look for any .obj file in the subject folder
            string folderPath = $"Assets/Models/{subjectFolder}";
            if (System.IO.Directory.Exists(folderPath))
            {
                string[] objFiles = System.IO.Directory.GetFiles(folderPath, "*.obj");
                if (objFiles.Length > 0)
                {
                    return objFiles[0]; // Return the first .obj file found
                }
            }
            
            // Return empty string if nothing found
            return "";
        }

        public void Dispose()
        {
            renderer?.Dispose();
        }
    }

    public enum UIState
    {
        MainMenu,
        SubjectMenu,
        ModelSelection,
        Video360Menu
    }
}