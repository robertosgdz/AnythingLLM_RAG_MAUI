namespace AnythingLLM_RAG_MAUI
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState) =>
            new(new AppShell())
            {
                Title = "AnythingLLM RAG Client",
                Width = 1400,
                Height = 900,
                // Por debajo de este tamaño la lista de workspaces se quedaría sin sitio.
                MinimumWidth = 1100,
                MinimumHeight = 760,
            };
    }
}
