using AnythingLLM_RAG_MAUI.ViewModels;

namespace AnythingLLM_RAG_MAUI.Views
{
    // Página principal que contiene toda la interfaz: workspaces, chat, documentos, configuración.
    public partial class MainPage : ContentPage
    {

        // Constructor recibe el ViewModel ya preparado (por inyección de dependencias).
        // MAUI lo llama automáticamente resolviendo el ViewModel desde el contenedor DI.
        public MainPage(MainViewModel vm)
        {
            InitializeComponent(); // Carga el XAML (botones, listas, etc.).

            // Establece el BindingContext: hace que TODOS los {Binding ...} del XAML
            // puedan acceder a las propiedades del ViewModel (Workspaces, ChatHistory, etc.).
            BindingContext = vm;
        }

        // Se dispara cuando el usuario marca uno de los dos.
        private void OnModeChanged(object sender, CheckedChangedEventArgs e)
        {
            if (e.Value && BindingContext is MainViewModel vm && sender is RadioButton rb)
            {
                vm.CurrentMode = rb.Value?.ToString() ?? "chat";
            }
        }

    }
}
