using System.Net;
using AnythingLLM_RAG.Core;
using Newtonsoft.Json.Linq;

namespace AnythingLLM_RAG.Tests;

public class AnythingLlmClientTests
{
    private readonly ServidorFalso _servidor = new();
    private readonly AnythingLlmClient _cliente;

    public AnythingLlmClientTests()
    {
        _cliente = new AnythingLlmClient(new HttpClient(_servidor));
        _cliente.Configurar("http://localhost:3001/api/", "clave-de-prueba");
    }

    private JObject UltimoCuerpo() => JObject.Parse(_servidor.Peticiones.Last().Cuerpo!);

    // ---------- Conexión y errores ----------

    [Fact]
    public async Task SinClave_NoLlamaAlServidorYAvisa()
    {
        var cliente = new AnythingLlmClient(new HttpClient(_servidor));
        var error = await Assert.ThrowsAsync<AnythingLlmException>(() => cliente.GetWorkspacesAsync());
        Assert.Contains("Falta la clave", error.Message);
        Assert.Empty(_servidor.Peticiones);
    }

    [Fact]
    public async Task EnviaLaClaveComoBearerYQuitaLaBarraFinal()
    {
        await _cliente.ProbarConexionAsync();
        var (metodo, url, _, auth) = _servidor.Peticiones.Single();
        Assert.Equal(HttpMethod.Get, metodo);
        Assert.Equal("http://localhost:3001/api/v1/auth", url);
        Assert.Equal("Bearer clave-de-prueba", auth);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task ClaveRechazada_DaUnMensajeClaro(HttpStatusCode estado)
    {
        _servidor.Estado = estado;
        _servidor.Respuesta = "{\"error\":\"No valid api key found.\"}";
        var error = await Assert.ThrowsAsync<AnythingLlmException>(() => _cliente.ProbarConexionAsync());
        Assert.Contains("rechazado la clave", error.Message);
    }

    [Fact]
    public async Task ServidorApagado_DiceQueNoSePuedeConectar()
    {
        _servidor.Fallo = new HttpRequestException("Connection refused");
        var error = await Assert.ThrowsAsync<AnythingLlmException>(() => _cliente.GetWorkspacesAsync());
        Assert.Contains("No se puede conectar", error.Message);
        Assert.Contains("http://localhost:3001/api", error.Message);
    }

    [Fact]
    public async Task ErrorDelServidor_IncluyeElMensajeDeAnythingLLM()
    {
        _servidor.Estado = HttpStatusCode.InternalServerError;
        _servidor.Respuesta = "{\"error\":\"Algo ha fallado\"}";
        var error = await Assert.ThrowsAsync<AnythingLlmException>(() => _cliente.GetWorkspacesAsync());
        Assert.Contains("500", error.Message);
        Assert.Contains("Algo ha fallado", error.Message);
    }

    [Fact]
    public async Task RespuestaOkSinJson_NoEsUnError()
    {
        // Borrar un workspace devuelve solo "OK".
        _servidor.Respuesta = "OK";
        await _cliente.DeleteWorkspaceAsync("pruebas");
        Assert.Equal(HttpMethod.Delete, _servidor.Peticiones.Single().Metodo);
        Assert.EndsWith("/v1/workspace/pruebas", _servidor.Peticiones.Single().Url);
    }

    // ---------- Workspaces ----------

    [Fact]
    public async Task GetWorkspaces_LeeLosCampos()
    {
        _servidor.Respuesta = """
            {"workspaces":[{"id":3,"name":"RRHH","slug":"rrhh","topN":6,"chatMode":"query",
              "openAiPrompt":"Responde en español","openAiHistory":10,"createdAt":"2026-02-18T10:30:00.000Z"}]}
            """;
        var ws = Assert.Single(await _cliente.GetWorkspacesAsync());
        Assert.Equal(3, ws.Id);
        Assert.Equal("RRHH", ws.Name);
        Assert.Equal("rrhh", ws.Slug);
        Assert.Equal(6, ws.TopN);
        Assert.Equal("query", ws.ChatMode);
        Assert.Equal("Responde en español", ws.OpenAiPrompt);
    }

    [Fact]
    public async Task GetWorkspaces_CamposVaciosUsanValoresPorDefecto()
    {
        _servidor.Respuesta = """{"workspaces":[{"id":1,"name":"A","slug":"a","openAiPrompt":null}]}""";
        var ws = Assert.Single(await _cliente.GetWorkspacesAsync());
        Assert.Equal("", ws.OpenAiPrompt);
        Assert.Equal(4, ws.TopN);
        Assert.Equal("chat", ws.ChatMode);
    }

    [Fact]
    public async Task UpdateWorkspace_SoloEnviaLoQueCambia()
    {
        await _cliente.UpdateWorkspaceAsync("rrhh", systemPrompt: "Sé breve", topN: 8);
        Assert.EndsWith("/v1/workspace/rrhh/update", _servidor.Peticiones.Single().Url);
        var cuerpo = UltimoCuerpo();
        Assert.Equal("Sé breve", (string?)cuerpo["openAiPrompt"]);
        Assert.Equal(8, (int?)cuerpo["topN"]);
        Assert.Null(cuerpo["name"]);
        Assert.Null(cuerpo["chatMode"]);
    }

    // ---------- Documentos ----------

    [Fact]
    public async Task GetWorkspaceDocuments_LeeTituloYRuta()
    {
        // AnythingLLM devuelve "workspace" como una lista con un objeto.
        _servidor.Respuesta = """
            {"workspace":[{"slug":"rrhh","documents":[
              {"docId":"d1","docpath":"custom-documents/empleados.csv-123.json","metadata":"{\"title\":\"empleados.csv\"}"},
              {"docId":"d2","docpath":"custom-documents/otro.pdf-456.json","metadata":"no es json"}]}]}
            """;
        var docs = await _cliente.GetWorkspaceDocumentsAsync("rrhh");
        Assert.Equal(2, docs.Count);
        Assert.Equal("empleados.csv", docs[0].Title);
        Assert.Equal("custom-documents/empleados.csv-123.json", docs[0].Location);
        Assert.Equal("otro.pdf-456.json", docs[1].Title);
    }

    [Fact]
    public async Task GetWorkspaceDocuments_TambienAceptaUnObjeto()
    {
        _servidor.Respuesta = """{"workspace":{"documents":[{"docId":"d1","docpath":"custom-documents/a.txt-1.json"}]}}""";
        Assert.Single(await _cliente.GetWorkspaceDocumentsAsync("rrhh"));
    }

    [Fact]
    public async Task QuitarDocumento_SoloLoQuitaDelWorkspace()
    {
        await _cliente.RemoveDocumentFromWorkspaceAsync("rrhh", @"C:\Users\x\storage\documents\custom-documents\a.pdf-1.json");
        var peticion = _servidor.Peticiones.Single();
        Assert.EndsWith("/v1/workspace/rrhh/update-embeddings", peticion.Url);
        Assert.DoesNotContain(_servidor.Peticiones, p => p.Url.Contains("remove-documents"));
        var cuerpo = UltimoCuerpo();
        Assert.Empty((JArray)cuerpo["adds"]!);
        Assert.Equal("custom-documents/a.pdf-1.json", (string?)cuerpo["deletes"]![0]);
    }

    [Fact]
    public async Task AnadirDocumento_MandaLaRutaRelativa()
    {
        await _cliente.AddDocumentToWorkspaceAsync("rrhh", "custom-documents/a.pdf-1.json");
        var cuerpo = UltimoCuerpo();
        Assert.Equal("custom-documents/a.pdf-1.json", (string?)cuerpo["adds"]![0]);
        Assert.Empty((JArray)cuerpo["deletes"]!);
    }

    [Theory]
    [InlineData(@"C:\Users\x\AppData\Roaming\anythingllm-desktop\storage\documents\custom-documents\nomina.pdf-1.json", "custom-documents/nomina.pdf-1.json")]
    [InlineData("custom-documents/nomina.pdf-1.json", "custom-documents/nomina.pdf-1.json")]
    [InlineData("/app/storage/documents/otra-carpeta/nomina.pdf-1.json", "otra-carpeta/nomina.pdf-1.json")]
    [InlineData("", "")]
    public void CleanDocumentLocation_DejaLaRutaQueEsperaLaApi(string entrada, string esperado) =>
        Assert.Equal(esperado, AnythingLlmClient.CleanDocumentLocation(entrada));

    [Fact]
    public async Task UploadDocument_SinDocumentosEnLaRespuesta_Avisa()
    {
        var archivo = Path.GetTempFileName();
        try
        {
            _servidor.Respuesta = """{"success":false,"documents":[]}""";
            var error = await Assert.ThrowsAsync<AnythingLlmException>(() => _cliente.UploadDocumentAsync(archivo));
            Assert.Contains("no ha podido procesar", error.Message);
        }
        finally { File.Delete(archivo); }
    }

    // ---------- Chat ----------

    [Fact]
    public async Task SendMessage_DevuelveRespuestaYFuentes()
    {
        _servidor.Respuesta = """
            {"id":"m1","type":"textResponse","textResponse":"Se permiten 2 días.",
             "sources":[{"title":"politica.txt","text":"Hasta 2 días por semana","chunkSource":"","score":0.64}]}
            """;
        var r = await _cliente.SendMessageAsync("rrhh", "¿Cuántos días?", "query", "sesion-1");

        Assert.Equal("Se permiten 2 días.", r.TextResponse);
        var fuente = Assert.Single(r.Sources);
        Assert.Equal("politica.txt", fuente.Title);
        Assert.Equal(0.64, fuente.Score, 2);

        var cuerpo = UltimoCuerpo();
        Assert.Equal("query", (string?)cuerpo["mode"]);
        Assert.Equal("sesion-1", (string?)cuerpo["sessionId"]);
    }

    [Fact]
    public async Task SendMessage_ConErrorEnLaRespuesta_Avisa()
    {
        _servidor.Respuesta = """{"id":"m1","type":"abort","textResponse":null,"sources":[],"error":"No se pudo contactar con el LLM"}""";
        var error = await Assert.ThrowsAsync<AnythingLlmException>(() => _cliente.SendMessageAsync("rrhh", "hola", "chat", "s"));
        Assert.Contains("No se pudo contactar con el LLM", error.Message);
    }
}
