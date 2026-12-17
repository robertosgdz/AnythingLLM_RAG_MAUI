namespace AnythingLLM_RAG.Core.Models
{
    public class Document
    {
        // ID ÚNICO: Clave interna que usa AnythingLLM para diferenciar archivos.
        // Ej: "doc-12345-abcde"
        public string Id { get; set; } = "";

        // TÍTULO: El nombre real del archivo que tú ves.
        // Ej: "nominas_enero.pdf"
        public string Title { get; set; } = "";

        // RUTA INTERNA: Dónde guardó AnythingLLM el archivo físicamente.
        // Es CRUCIAL para que luego pueda leerlo y generar vectores (embeddings).
        // Ej: "/storage/workspaces/ws-1/uploads/nominas_enero.pdf"
        public string Location { get; set; } = "";

        // FUENTE ORIGINAL: A veces indica de dónde vino (web, upload local, etc.).
        // Ej: "local_upload"
        public string? DocSource { get; set; }

        // FECHA DE SUBIDA: Cuándo agregaste este documento al sistema.
        // Ej: "2026-02-18 10:30:00"
        public string? Published { get; set; }

        // CONTEO DE PALABRAS: Cuánto pesa el documento en texto.
        // Útil para saber si es un documento enorme (que tarda más en procesar).
        // Ej: 1500 palabras.
        public int WordCount { get; set; }
    }
}
