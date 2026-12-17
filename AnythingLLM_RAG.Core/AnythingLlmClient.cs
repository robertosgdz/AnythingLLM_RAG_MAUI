using System.Net;
using System.Net.Http.Headers;
using System.Text;
using AnythingLLM_RAG.Core.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AnythingLLM_RAG.Core
{
    // Error de AnythingLLM con un mensaje pensado para mostrarlo al usuario.
    public class AnythingLlmException : Exception
    {
        public AnythingLlmException(string message, Exception? inner = null) : base(message, inner) { }
    }

    // Cliente de la API REST de AnythingLLM. No depende de MAUI, así que se puede probar por separado.
    public class AnythingLlmClient
    {
        private readonly HttpClient _httpClient;
        public const string UrlPorDefecto = "http://localhost:3001/api";
        private string _baseUrl = UrlPorDefecto;

        // Se puede pasar un HttpClient propio (en los tests, uno con respuestas simuladas).
        public AnythingLlmClient(HttpClient? httpClient = null)
        {
            _httpClient = httpClient ?? new HttpClient();
            // Un modelo local puede tardar varios minutos en contestar; los 100 s por defecto se quedan cortos.
            _httpClient.Timeout = TimeSpan.FromMinutes(5);
        }

        public bool EstaConfigurado => _httpClient.DefaultRequestHeaders.Authorization != null;

        public void Configurar(string baseUrl, string apiKey)
        {
            _baseUrl = baseUrl.Trim().TrimEnd('/');
            _httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(apiKey)
                ? null
                : new AuthenticationHeaderValue("Bearer", apiKey.Trim());
        }

        // ============ PETICIONES ============

        // Envía la petición y convierte cualquier fallo en un mensaje claro.
        private async Task<JObject> EnviarAsync(HttpMethod metodo, string ruta, HttpContent? contenido = null)
        {
            if (!EstaConfigurado)
                throw new AnythingLlmException("Falta la clave de la API. Escríbela en el apartado Conexión.");

            using var peticion = new HttpRequestMessage(metodo, $"{_baseUrl}{ruta}") { Content = contenido };
            HttpResponseMessage respuesta;
            try
            {
                respuesta = await _httpClient.SendAsync(peticion);
            }
            catch (HttpRequestException ex)
            {
                throw new AnythingLlmException(
                    $"No se puede conectar con AnythingLLM en {_baseUrl}. Comprueba que está abierto y que la dirección es correcta.", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new AnythingLlmException("AnythingLLM ha tardado demasiado en responder.", ex);
            }

            using (respuesta)
            {
                var texto = await respuesta.Content.ReadAsStringAsync();
                if (respuesta.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                    throw new AnythingLlmException("AnythingLLM ha rechazado la clave de la API. Revísala en el apartado Conexión.");
                if (!respuesta.IsSuccessStatusCode)
                    throw new AnythingLlmException(
                        $"AnythingLLM ha devuelto un error ({(int)respuesta.StatusCode}): {ExtraerError(texto) ?? respuesta.ReasonPhrase}");

                // Algunas rutas (por ejemplo, borrar un workspace) responden solo "OK", sin JSON.
                if (string.IsNullOrWhiteSpace(texto) || !texto.TrimStart().StartsWith('{'))
                    return new JObject();
                try
                {
                    return JObject.Parse(texto);
                }
                catch (JsonException ex)
                {
                    throw new AnythingLlmException("La respuesta de AnythingLLM no tiene el formato esperado.", ex);
                }
            }
        }

        private static string? ExtraerError(string texto)
        {
            try
            {
                var json = JObject.Parse(texto);
                return (string?)json["error"] ?? (string?)json["message"];
            }
            catch (JsonException) { return null; }
        }

        private static StringContent Json(object datos) =>
            new(JsonConvert.SerializeObject(datos), Encoding.UTF8, "application/json");

        // Comprueba que la dirección y la clave funcionan.
        public async Task ProbarConexionAsync() => await EnviarAsync(HttpMethod.Get, "/v1/auth");

        // ============ RUTAS DE DOCUMENTOS ============

        // Al subir un archivo, AnythingLLM Desktop devuelve la ruta absoluta de Windows
        // ("C:\\Users\\...\\custom-documents\\archivo.pdf.json"), pero para añadirlo o quitarlo
        // de un workspace hay que mandarle solo "custom-documents/archivo.pdf.json".
        public static string CleanDocumentLocation(string rawLocation)
        {
            if (string.IsNullOrEmpty(rawLocation)) return rawLocation;

            string cleanLocation = rawLocation.Replace("\\\\", "/").Replace("\\", "/");

            int index = cleanLocation.IndexOf("custom-documents/", StringComparison.Ordinal);
            if (index >= 0) return cleanLocation.Substring(index);

            var parts = cleanLocation.Split('/');
            return parts.Length >= 2 ? $"{parts[^2]}/{parts[^1]}" : cleanLocation;
        }

        // ============ WORKSPACES ============

        public async Task<List<Workspace>> GetWorkspacesAsync()
        {
            var json = await EnviarAsync(HttpMethod.Get, "/v1/workspaces");
            return (json["workspaces"] as JArray ?? new JArray())
                .OfType<JObject>()
                .Select(LeerWorkspace)
                .ToList();
        }

        public async Task<Workspace> CreateWorkspaceAsync(string name)
        {
            var json = await EnviarAsync(HttpMethod.Post, "/v1/workspace/new", Json(new { name }));
            if (json["workspace"] is not JObject ws)
                throw new AnythingLlmException("AnythingLLM no ha devuelto el workspace creado.");
            return LeerWorkspace(ws);
        }

        private static Workspace LeerWorkspace(JObject ws) => new()
        {
            Id = (int?)ws["id"] ?? 0,
            Name = (string?)ws["name"] ?? "",
            Slug = (string?)ws["slug"] ?? "",
            ChatMode = (string?)ws["chatMode"] ?? "chat",
            OpenAiPrompt = (string?)ws["openAiPrompt"] ?? "",
            OpenAiHistory = (int?)ws["openAiHistory"] ?? 20,
            TopN = (int?)ws["topN"] ?? 4,
            CreatedAt = (DateTime?)ws["createdAt"] ?? DateTime.Now,
        };

        // Solo se envían los campos que se quieren cambiar.
        public async Task UpdateWorkspaceAsync(string slug, string? newName = null,
            string? systemPrompt = null, string? chatMode = null, int? topN = null)
        {
            var payload = new Dictionary<string, object>();
            if (newName != null) payload["name"] = newName;
            if (systemPrompt != null) payload["openAiPrompt"] = systemPrompt;
            if (chatMode != null) payload["chatMode"] = chatMode;
            if (topN != null) payload["topN"] = topN.Value;

            await EnviarAsync(HttpMethod.Post, $"/v1/workspace/{slug}/update", Json(payload));
        }

        public async Task DeleteWorkspaceAsync(string slug) =>
            await EnviarAsync(HttpMethod.Delete, $"/v1/workspace/{slug}");

        // ============ DOCUMENTOS ============

        // Documentos que tiene el workspace, tal como los guarda AnythingLLM.
        public async Task<List<Document>> GetWorkspaceDocumentsAsync(string slug)
        {
            var json = await EnviarAsync(HttpMethod.Get, $"/v1/workspace/{slug}");
            // Según la versión de AnythingLLM, "workspace" llega como objeto o como lista con un objeto.
            var ws = json["workspace"] is JArray lista ? lista.FirstOrDefault() as JObject : json["workspace"] as JObject;

            return (ws?["documents"] as JArray ?? new JArray())
                .OfType<JObject>()
                .Select(doc =>
                {
                    var ruta = (string?)doc["docpath"] ?? "";
                    return new Document
                    {
                        Id = (string?)doc["docId"] ?? "",
                        Title = TituloDesdeMetadatos((string?)doc["metadata"]) ?? Path.GetFileName(ruta),
                        Location = ruta,
                    };
                })
                .ToList();
        }

        private static string? TituloDesdeMetadatos(string? metadata)
        {
            if (string.IsNullOrWhiteSpace(metadata)) return null;
            try { return (string?)JObject.Parse(metadata)["title"]; }
            catch (JsonException) { return null; }
        }

        public async Task<Document> UploadDocumentAsync(string filePath)
        {
            using var form = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(await File.ReadAllBytesAsync(filePath));
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(fileContent, "file", Path.GetFileName(filePath));

            var json = await EnviarAsync(HttpMethod.Post, "/v1/document/upload", form);
            if (json["documents"] is not JArray docs || docs.FirstOrDefault() is not JObject doc)
                throw new AnythingLlmException("AnythingLLM no ha podido procesar el documento.");

            return new Document
            {
                Id = (string?)doc["id"] ?? "",
                Title = (string?)doc["title"] ?? Path.GetFileName(filePath),
                Location = (string?)doc["location"] ?? "",
                DocSource = (string?)doc["docSource"],
                Published = (string?)doc["published"],
            };
        }

        // Genera los embeddings del documento dentro del workspace.
        public async Task AddDocumentToWorkspaceAsync(string workspaceSlug, string documentLocation) =>
            await EnviarAsync(HttpMethod.Post, $"/v1/workspace/{workspaceSlug}/update-embeddings",
                Json(new { adds = new[] { CleanDocumentLocation(documentLocation) }, deletes = Array.Empty<string>() }));

        // Quita el documento SOLO de este workspace. El archivo sigue en AnythingLLM,
        // así que otros workspaces que lo usen no se ven afectados.
        public async Task RemoveDocumentFromWorkspaceAsync(string workspaceSlug, string documentLocation) =>
            await EnviarAsync(HttpMethod.Post, $"/v1/workspace/{workspaceSlug}/update-embeddings",
                Json(new { adds = Array.Empty<string>(), deletes = new[] { CleanDocumentLocation(documentLocation) } }));

        // ============ CHAT / QUERY ============

        public async Task<ChatResponse> SendMessageAsync(string workspaceSlug,
            string message, string mode, string sessionId)
        {
            var json = await EnviarAsync(HttpMethod.Post, $"/v1/workspace/{workspaceSlug}/chat",
                Json(new { message, mode, sessionId }));

            if ((string?)json["error"] is { Length: > 0 } error)
                throw new AnythingLlmException($"AnythingLLM no ha podido responder: {error}");

            return new ChatResponse
            {
                Id = (string?)json["id"] ?? "",
                Type = (string?)json["type"] ?? "",
                TextResponse = (string?)json["textResponse"] ?? "",
                Sources = (json["sources"] as JArray ?? new JArray())
                    .OfType<JObject>()
                    .Select(src => new Source
                    {
                        Title = (string?)src["title"] ?? "",
                        Text = (string?)src["text"] ?? "",
                        ChunkSource = (string?)src["chunkSource"] ?? "",
                        Score = (double?)src["score"] ?? 0,
                    })
                    .ToList(),
            };
        }
    }
}
