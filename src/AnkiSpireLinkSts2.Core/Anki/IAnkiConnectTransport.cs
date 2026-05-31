namespace AnkiSpireLinkSts2.Core.Anki;

public interface IAnkiConnectTransport
{
    Task<string> PostAsync(string requestJson, CancellationToken cancellationToken = default);
}
