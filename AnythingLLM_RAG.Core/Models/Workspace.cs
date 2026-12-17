namespace AnythingLLM_RAG.Core.Models
{
    public class Workspace
    {
        // Identificador numérico interno del workspace en el backend (AnythingLLM).
        // Lo usa el servidor para distinguir cada workspace de forma única.
        public int Id { get; set; }

        // Nombre legible del workspace, es lo que se muestra en la lista lateral
        // y en la cabecera del chat (ej: "RRHH", "Demo empleados").
        public string Name { get; set; } = "";

        // Slug del workspace: versión simplificada del nombre para usar en URLs o rutas.
        // Es lo que enviamos en las llamadas a la API: /v1/workspace/{slug}
        public string Slug { get; set; } = "";

        // Modo de interacción por defecto asociado a este workspace.
        public string ChatMode { get; set; } = ""; // "chat" o "query"

        // System Prompt específico de este workspace.
        // Define la "personalidad" y las reglas con las que el modelo debe responder
        public string OpenAiPrompt { get; set; } = ""; // System Prompt

        // Tamaño de la ventana de contexto o historial que se envía al modelo.
        // Indica cuántos mensajes anteriores se tienen en cuenta durante la conversación.
        public int OpenAiHistory { get; set; } // Ventana de contexto
        // Cuántos fragmentos de los documentos se pasan al modelo en cada respuesta (Top N).
        public int TopN { get; set; } = 4;

        // Momento en el que se creó este workspace.
        // Útil si queremos mostrar u ordenar por fecha de creación.
        public DateTime CreatedAt { get; set; }
    }
}
