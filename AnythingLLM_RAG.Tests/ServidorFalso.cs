using System.Net;
using System.Text;

namespace AnythingLLM_RAG.Tests;

// Sustituye a AnythingLLM en los tests: guarda las peticiones que recibe
// y contesta con la respuesta que se le haya preparado.
public class ServidorFalso : HttpMessageHandler
{
    public List<(HttpMethod Metodo, string Url, string? Cuerpo, string? Auth)> Peticiones { get; } = new();
    public HttpStatusCode Estado { get; set; } = HttpStatusCode.OK;
    public string Respuesta { get; set; } = "{}";
    public Exception? Fallo { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var cuerpo = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Peticiones.Add((request.Method, request.RequestUri!.ToString(), cuerpo, request.Headers.Authorization?.ToString()));
        if (Fallo != null) throw Fallo;
        return new HttpResponseMessage(Estado) { Content = new StringContent(Respuesta, Encoding.UTF8, "application/json") };
    }
}
