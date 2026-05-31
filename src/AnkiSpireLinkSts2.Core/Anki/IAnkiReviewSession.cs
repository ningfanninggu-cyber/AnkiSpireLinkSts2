namespace AnkiSpireLinkSts2.Core.Anki;

public interface IAnkiReviewSession
{
    Task<ReviewSessionResult> RunAsync(CancellationToken cancellationToken = default);
}
