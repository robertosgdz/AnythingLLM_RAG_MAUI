namespace AnythingLLM_RAG_MAUI.Services
{
    // Guarda en el equipo cómo conectarse a AnythingLLM.
    // La dirección va en Preferences; la clave de la API, cifrada en SecureStorage,
    // para que nunca tenga que estar escrita en el código.
    public class ConexionAjustes
    {
                private const string ClaveUrl = "anythingllm_url";
        private const string ClaveApi = "anythingllm_api_key";

        public string Url => Preferences.Get(ClaveUrl, AnythingLLM_RAG.Core.AnythingLlmClient.UrlPorDefecto);

        public async Task<string> LeerClaveAsync()
        {
            try
            {
                return await SecureStorage.GetAsync(ClaveApi) ?? "";
            }
            catch (Exception ex)
            {
                // Si el almacén cifrado no se puede leer, se pide la clave de nuevo.
                System.Diagnostics.Debug.WriteLine($"[SecureStorage] {ex.Message}");
                return "";
            }
        }

        public async Task GuardarAsync(string url, string clave)
        {
            Preferences.Set(ClaveUrl, url);
            await SecureStorage.SetAsync(ClaveApi, clave);
        }
    }
}
