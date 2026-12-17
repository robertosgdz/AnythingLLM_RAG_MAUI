using AnythingLLM_RAG.Core;
using AnythingLLM_RAG.Core.Models;
using AnythingLLM_RAG_MAUI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Workspace = AnythingLLM_RAG.Core.Models.Workspace;

namespace AnythingLLM_RAG_MAUI.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly AnythingLlmClient _service;
        private readonly ConexionAjustes _ajustes;
        private string _currentSessionId = Guid.NewGuid().ToString();

        [ObservableProperty] public partial string StatusMessage { get; set; }
        [ObservableProperty] public partial ObservableCollection<Workspace> Workspaces { get; set; }
        [ObservableProperty] public partial Workspace? SelectedWorkspace { get; set; }
        [ObservableProperty] public partial string UserMessage { get; set; }
        [ObservableProperty] public partial ObservableCollection<string> ChatHistory { get; set; }
        [ObservableProperty] public partial ObservableCollection<Document> CurrentDocuments { get; set; }
        [ObservableProperty] public partial ObservableCollection<Source> ResponseSources { get; set; }
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TextoModo))]
        public partial string CurrentMode { get; set; }

        public string TextoModo => CurrentMode == "query"
            ? "Modo consulta: cada pregunta va aparte y solo usa los documentos"
            : "Modo conversación: recuerda los mensajes anteriores";
        [ObservableProperty] public partial string EditableSystemPrompt { get; set; }
        [ObservableProperty] public partial double EditableTopN { get; set; }

        // Conexión con AnythingLLM
        [ObservableProperty] public partial string ConexionUrl { get; set; }
        [ObservableProperty] public partial string ConexionClave { get; set; }
        [ObservableProperty] public partial bool Ocupado { get; set; }

        public MainViewModel(AnythingLlmClient cliente, ConexionAjustes ajustes)
        {
            _service = cliente;
            _ajustes = ajustes;
            Workspaces = new();
            UserMessage = "";
            ChatHistory = new();
            CurrentDocuments = new();
            ResponseSources = new();
            CurrentMode = "chat";
            EditableSystemPrompt = "";
            EditableTopN = 4;
            ConexionUrl = AnythingLlmClient.UrlPorDefecto;
            ConexionClave = "";
            StatusMessage = "Conectando...";
            _ = IniciarAsync();
        }

        // Al arrancar se lee la conexión guardada y se intentan cargar los workspaces.
        private async Task IniciarAsync()
        {
            ConexionUrl = _ajustes.Url;
            ConexionClave = await _ajustes.LeerClaveAsync();
            _service.Configurar(ConexionUrl, ConexionClave);

            if (!_service.EstaConfigurado)
            {
                StatusMessage = "Escribe la clave de la API de AnythingLLM en el apartado Conexión.";
                return;
            }
            await LoadWorkspaces();
        }

        // Muestra el error en la barra de estado y, si lo pidió el usuario con un botón, también en un aviso.
        private async Task MostrarErrorAsync(Exception ex, bool aviso = true)
        {
            var mensaje = ex is AnythingLlmException ? ex.Message : $"Error inesperado: {ex.Message}";
            StatusMessage = mensaje;
            if (aviso && Shell.Current != null)
                await Shell.Current.DisplayAlertAsync("AnythingLLM", mensaje, "OK");
        }

        // ============ CONEXIÓN ============
        [RelayCommand]
        public async Task GuardarConexion()
        {
            var url = (ConexionUrl ?? "").Trim();
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
            {
                await Shell.Current.DisplayAlertAsync("Conexión", "La dirección tiene que empezar por http:// o https://", "OK");
                return;
            }

            try
            {
                Ocupado = true;
                _service.Configurar(url, ConexionClave ?? "");
                await _service.ProbarConexionAsync();
                await _ajustes.GuardarAsync(url, ConexionClave ?? "");
                StatusMessage = "Conectado a AnythingLLM.";
                await LoadWorkspaces();
            }
            catch (Exception ex) { await MostrarErrorAsync(ex); }
            finally { Ocupado = false; }
        }

        // ============ WORKSPACES ============
        [RelayCommand]
        public async Task LoadWorkspaces()
        {
            try
            {
                var list = await _service.GetWorkspacesAsync();
                Workspaces.Clear();
                foreach (var ws in list) Workspaces.Add(ws);
                StatusMessage = list.Count == 0
                    ? "Conectado. No hay workspaces: crea uno."
                    : $"Conectado. {list.Count} workspace(s).";
            }
            catch (Exception ex) { await MostrarErrorAsync(ex, aviso: false); }
        }

        [RelayCommand]
        public async Task CreateWorkspace()
        {
            string name = await Shell.Current.DisplayPromptAsync("Nuevo workspace", "Nombre:");
            if (string.IsNullOrWhiteSpace(name)) return;

            try
            {
                var newWs = await _service.CreateWorkspaceAsync(name.Trim());
                Workspaces.Add(newWs);
                SelectedWorkspace = newWs;
            }
            catch (Exception ex) { await MostrarErrorAsync(ex); }
        }

        [RelayCommand]
        public async Task DeleteWorkspace()
        {
            if (SelectedWorkspace == null) return;
            bool confirm = await Shell.Current.DisplayAlertAsync("Borrar workspace",
                $"¿Borrar '{SelectedWorkspace.Name}'? Se pierden su historial y sus embeddings.", "Sí", "No");
            if (!confirm) return;

            try
            {
                await _service.DeleteWorkspaceAsync(SelectedWorkspace.Slug);
                Workspaces.Remove(SelectedWorkspace);
                SelectedWorkspace = null;
                CurrentDocuments.Clear();
                ResponseSources.Clear();
                ChatHistory.Clear();
                StatusMessage = "Workspace borrado.";
            }
            catch (Exception ex) { await MostrarErrorAsync(ex); }
        }

        async partial void OnSelectedWorkspaceChanged(Workspace? value)
        {
            if (value == null) return;

            _currentSessionId = Guid.NewGuid().ToString();
            ChatHistory.Clear();
            ResponseSources.Clear();
            EditableSystemPrompt = value.OpenAiPrompt;
            EditableTopN = value.TopN;

            await LoadDocuments(value.Slug);
        }

        // ============ DOCUMENTOS ============
        [RelayCommand]
        public async Task UploadDocument()
        {
            if (SelectedWorkspace == null) return;

            try
            {
                var result = await FilePicker.PickAsync();
                if (result == null) return;

                Ocupado = true;
                StatusMessage = $"Subiendo {result.FileName}...";
                var doc = await _service.UploadDocumentAsync(result.FullPath);

                StatusMessage = $"Generando embeddings de {result.FileName}...";
                await _service.AddDocumentToWorkspaceAsync(SelectedWorkspace.Slug, doc.Location);

                await LoadDocuments(SelectedWorkspace.Slug);
                StatusMessage = $"{result.FileName} añadido al workspace.";
            }
            catch (Exception ex) { await MostrarErrorAsync(ex); }
            finally { Ocupado = false; }
        }

        [RelayCommand]
        public async Task DeleteDocument(Document doc)
        {
            if (SelectedWorkspace == null || doc == null) return;

            bool confirm = await Shell.Current.DisplayAlertAsync("Quitar documento",
                $"¿Quitar '{doc.Title}' de este workspace?", "Sí", "No");
            if (!confirm) return;

            try
            {
                StatusMessage = $"Quitando {doc.Title}...";
                await _service.RemoveDocumentFromWorkspaceAsync(SelectedWorkspace.Slug, doc.Location);
                await LoadDocuments(SelectedWorkspace.Slug);

                // Sesión nueva para que el chat no siga usando el contexto del documento quitado.
                _currentSessionId = Guid.NewGuid().ToString();
                ChatHistory.Clear();
                ChatHistory.Add("ℹ️ Contexto de chat reiniciado tras quitar el documento.");
                StatusMessage = "Documento quitado del workspace.";
            }
            catch (Exception ex) { await MostrarErrorAsync(ex); }
        }

        // La lista se pide a AnythingLLM, así coincide siempre con lo que tiene el workspace.
        private async Task LoadDocuments(string slug)
        {
            try
            {
                var docs = await _service.GetWorkspaceDocumentsAsync(slug);
                CurrentDocuments.Clear();
                foreach (var d in docs) CurrentDocuments.Add(d);
                StatusMessage = $"{docs.Count} documento(s) en el workspace.";
            }
            catch (Exception ex) { await MostrarErrorAsync(ex, aviso: false); }
        }

        // ============ CHAT / QUERY ============
        [RelayCommand]
        public async Task SendMessage()
        {
            if (string.IsNullOrWhiteSpace(UserMessage) || SelectedWorkspace == null) return;

            string msg = UserMessage;
            ChatHistory.Add($"👤 {msg}");
            UserMessage = "";
            try
            {
                Ocupado = true;
                StatusMessage = "Pensando...";
                // En modo query cada pregunta es independiente, así que se usa una sesión nueva.
                string sessionId = CurrentMode == "query" ? Guid.NewGuid().ToString() : _currentSessionId;
                var response = await _service.SendMessageAsync(SelectedWorkspace.Slug, msg, CurrentMode, sessionId);
                ChatHistory.Add($"🤖 {response.TextResponse}");
                ResponseSources.Clear();
                foreach (var src in response.Sources) ResponseSources.Add(src);
                StatusMessage = response.Sources.Count > 0
                    ? $"Respuesta con {response.Sources.Count} fragmento(s) de los documentos."
                    : "Respuesta recibida (sin fragmentos de los documentos).";
            }
            catch (Exception ex)
            {
                ChatHistory.Add($"❌ {ex.Message}");
                await MostrarErrorAsync(ex, aviso: false);
            }
            finally { Ocupado = false; }
        }

        [RelayCommand]
        public async Task SaveSettings()
        {
            if (SelectedWorkspace == null) return;
            try
            {
                int topN = (int)Math.Round(EditableTopN);
                await _service.UpdateWorkspaceAsync(SelectedWorkspace.Slug, systemPrompt: EditableSystemPrompt, topN: topN);
                SelectedWorkspace.OpenAiPrompt = EditableSystemPrompt;
                SelectedWorkspace.TopN = topN;
                StatusMessage = "Ajustes guardados.";
                await Shell.Current.DisplayAlertAsync("Ajustes", $"Prompt y Top N ({topN}) guardados.", "OK");
            }
            catch (Exception ex) { await MostrarErrorAsync(ex); }
        }
    }
}
