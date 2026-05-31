using System.Text;

namespace AnkiSpireLinkSts2.Core.Anki;

public sealed class HttpAnkiConnectTransport : IAnkiConnectTransport, IDisposable
{
    private readonly HttpClient httpClient;
    private readonly bool ownsClient;

    public HttpAnkiConnectTransport()
        : this(new HttpClient
        {
            BaseAddress = new Uri("http://127.0.0.1:8765"),
            Timeout = TimeSpan.FromSeconds(10)
        }, ownsClient: true)
    {
    }

    public HttpAnkiConnectTransport(HttpClient httpClient, bool ownsClient = false)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        this.ownsClient = ownsClient;
    }

    public async Task<string> PostAsync(string requestJson, CancellationToken cancellationToken = default)
    {
        using StringContent content = new(requestJson, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await httpClient.PostAsync("", content, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }

    public void Dispose()
    {
        if (ownsClient)
        {
            httpClient.Dispose();
        }
    }
}
