using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Core.Anki;

public enum ReviewFailureReason
{
    None,
    AnkiUnavailable,
    DeckUnavailable,
    NoActiveCard,
    Cancelled,
    Exception
}

public sealed record ReviewSessionResult(
    bool Successful,
    AnkiEase Ease,
    ReviewFailureReason FailureReason,
    string FailureMessage)
{
    public static ReviewSessionResult Success(AnkiEase ease) =>
        new(Successful: true, Ease: ease, FailureReason: ReviewFailureReason.None, FailureMessage: "");

    public static ReviewSessionResult Failure(ReviewFailureReason reason, string? message = null) =>
        new(Successful: false, Ease: AnkiEase.Good, FailureReason: reason, FailureMessage: message?.Trim() ?? "");
}
