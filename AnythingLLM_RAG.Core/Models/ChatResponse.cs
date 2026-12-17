namespace AnythingLLM_RAG.Core.Models
{
    public class ChatResponse
    {
        // Identificador único del mensaje (útil para historiales).
        public string Id { get; set; } = "";

        // Tipo de mensaje (ej: "textResponse", "error").
        public string Type { get; set; } = "";

        // LA RESPUESTA DE LA IA: Es el texto que el usuario lee en el chat.
        // Ej: "Laura gana 50.000€ según el documento..."
        public string TextResponse { get; set; } = "";

        // LISTA DE FUENTES: Aquí está la magia del RAG. 
        // Contiene todos los trozos de texto que la IA leyó para responderte.
        public List<Source> Sources { get; set; } = new();

        // MÉTRICAS: Datos técnicos sobre cuánto "costó" generar la respuesta.
        public ChatMetrics? Metrics { get; set; }
    }

    public class Source
    {
        // Nombre del documento original (ej: "nominas.pdf").
        public string Title { get; set; } = "";

        // El contenido real del fragmento que leyó la IA.
        // Ej: "Salario base: 45.000, variable: 5.000..."
        public string Text { get; set; } = "";

        // A veces la API devuelve metadatos extra aquí.
        public string ChunkSource { get; set; } = "";

        // PUNTUACIÓN DE SIMILITUD (0.0 a 1.0).
        // Indica qué tan segura está la IA de que este texto responde tu duda.
        // Esto es lo que mostramos en verde (ej: Score: 0.85).
        public double Score { get; set; }
    }

    // Aunque ahora mismo no las estamos mostrando todas en la pantalla principal, estos datos son útiles para saber el consumo de la IA.
    public class ChatMetrics
    {
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens { get; set; }
        public double Duration { get; set; }
    }
}
