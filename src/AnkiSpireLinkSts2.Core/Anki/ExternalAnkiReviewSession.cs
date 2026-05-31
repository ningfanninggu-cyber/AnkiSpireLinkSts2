using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Core.Anki;

public sealed class ExternalAnkiReviewSession : IAnkiReviewSession
{
    public static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(500);
    public static readonly TimeSpan DefaultAnkiConnectStartupTimeout = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan DefaultInitialCardWaitTimeout = Timeout.InfiniteTimeSpan;

    private readonly AnkiConnectClient client;
    private readonly IExternalApplicationController applications;
    private readonly TimeSpan pollInterval;
    private readonly TimeSpan ankiConnectStartupTimeout;
    private readonly TimeSpan initialCardWaitTimeout;
    private readonly Func<long> clock;

    public ExternalAnkiReviewSession(
        AnkiConnectClient client,
        IExternalApplicationController applications,
        TimeSpan? pollInterval = null,
        TimeSpan? ankiConnectStartupTimeout = null,
        TimeSpan? initialCardWaitTimeout = null,
        Func<long>? clock = null)
    {
        this.client = client ?? throw new ArgumentNullException(nameof(client));
        this.applications = applications ?? throw new ArgumentNullException(nameof(applications));
        this.pollInterval = PositiveOrDefault(pollInterval, DefaultPollInterval);
        this.ankiConnectStartupTimeout = TimeoutOrDefault(ankiConnectStartupTimeout, DefaultAnkiConnectStartupTimeout);
        this.initialCardWaitTimeout = InitialCardWaitTimeoutOrDefault(initialCardWaitTimeout);
        this.clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    public ReviewSessionStatus Status { get; private set; } = ReviewSessionStatus.Starting;
    public string StatusDetail { get; private set; } = "";

    public async Task<ReviewSessionResult> RunAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return ReviewSessionResult.Failure(ReviewFailureReason.Cancelled);
        }

        bool shouldReturnFocus = applications.SwitchesFocus;
        try
        {
            long sessionStartedAt = Math.Max(0, clock());
            if (shouldReturnFocus)
            {
                SetStatus(ReviewSessionStatus.OpeningAnki, "");
                await applications.FocusAnkiAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                SetStatus(ReviewSessionStatus.ConnectingToAnki, "");
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return ReviewSessionResult.Failure(ReviewFailureReason.Cancelled);
            }

            SetStatus(ReviewSessionStatus.ConnectingToAnki, "");
            bool ankiConnectAvailable = await WaitForAnkiConnectAvailableAsync(cancellationToken).ConfigureAwait(false);
            if (!ankiConnectAvailable)
            {
                SetStatus(ReviewSessionStatus.Failed, "");
                return ReviewSessionResult.Failure(
                    ReviewFailureReason.AnkiUnavailable,
                    "AnkiConnect did not respond. Confirm Anki is open and the AnkiConnect add-on is installed.");
            }

            if (!string.IsNullOrWhiteSpace(client.DeckName))
            {
                SetStatus(ReviewSessionStatus.StartingDeckReview, client.DeckName);
                bool deckStarted = await client.StartDeckReviewAsync(client.DeckName, cancellationToken).ConfigureAwait(false);
                if (!deckStarted)
                {
                    SetStatus(ReviewSessionStatus.Failed, client.DeckName);
                    return ReviewSessionResult.Failure(
                        ReviewFailureReason.DeckUnavailable,
                        $"Could not start Anki deck review for '{client.DeckName}'. Check the deck name, or leave DeckName blank and choose the deck in Anki yourself.");
                }
            }
            else
            {
                SetStatus(ReviewSessionStatus.WaitingForManualReview, "");
            }

            AnkiEase? ease = await WaitForReviewedCardAsync(sessionStartedAt, cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                return ReviewSessionResult.Failure(ReviewFailureReason.Cancelled);
            }

            if (!ease.HasValue)
            {
                SetStatus(ReviewSessionStatus.Failed, "");
                return ReviewSessionResult.Failure(ReviewFailureReason.NoActiveCard);
            }

            SetStatus(ReviewSessionStatus.Complete, "");
            return ReviewSessionResult.Success(ease.Value);
        }
        catch (OperationCanceledException)
        {
            SetStatus(ReviewSessionStatus.Failed, "");
            return ReviewSessionResult.Failure(ReviewFailureReason.Cancelled);
        }
        catch (Exception exception)
        {
            SetStatus(ReviewSessionStatus.Failed, "");
            return ReviewSessionResult.Failure(ReviewFailureReason.Exception, exception.Message);
        }
        finally
        {
            if (shouldReturnFocus)
            {
                await TryReturnFocusToGameAsync().ConfigureAwait(false);
            }
        }
    }

    private async Task<bool> WaitForAnkiConnectAvailableAsync(CancellationToken cancellationToken)
    {
        bool waitForever = ankiConnectStartupTimeout == Timeout.InfiniteTimeSpan;
        long deadline = waitForever
            ? long.MaxValue
            : clock() + (long)ankiConnectStartupTimeout.TotalMilliseconds;

        while (!cancellationToken.IsCancellationRequested && (waitForever || clock() <= deadline))
        {
            if (await client.IsAvailableAsync(cancellationToken).ConfigureAwait(false))
            {
                return true;
            }

            await Task.Delay(pollInterval, cancellationToken).ConfigureAwait(false);
        }

        return false;
    }

    private async Task<AnkiEase?> WaitForReviewedCardAsync(long sessionStartedAt, CancellationToken cancellationToken)
    {
        bool waitForeverForInitialCard = initialCardWaitTimeout == Timeout.InfiniteTimeSpan;
        long deadline = waitForeverForInitialCard
            ? long.MaxValue
            : clock() + (long)initialCardWaitTimeout.TotalMilliseconds;
        List<long> candidateCardIds = new();
        HashSet<long> seenCardIds = new();
        bool sawReviewCard = false;

        while (!cancellationToken.IsCancellationRequested
            && (sawReviewCard || waitForeverForInitialCard || clock() <= deadline))
        {
            AnkiGuiCard? card = await client.CurrentGuiCardAsync(cancellationToken).ConfigureAwait(false);
            if (card is { CardId: > 0 })
            {
                sawReviewCard = true;
                if (seenCardIds.Add(card.CardId))
                {
                    candidateCardIds.Add(card.CardId);
                }

                SetStatus(ReviewSessionStatus.AnswerCurrentCard, card.DeckName);
            }

            AnkiEase? reviewedEase = await client
                .LatestReviewEaseAtOrAfterAsync(candidateCardIds, sessionStartedAt, cancellationToken)
                .ConfigureAwait(false);
            if (reviewedEase.HasValue)
            {
                return reviewedEase.Value;
            }

            await Task.Delay(pollInterval, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }

    private void SetStatus(ReviewSessionStatus status, string detail)
    {
        Status = status;
        StatusDetail = detail;
    }

    private async Task TryReturnFocusToGameAsync()
    {
        try
        {
            await applications.FocusGameAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // A failed focus handoff should not turn a completed review into a failed one.
        }
    }

    private static TimeSpan PositiveOrDefault(TimeSpan? value, TimeSpan fallback) =>
        value.HasValue && value.Value > TimeSpan.Zero ? value.Value : fallback;

    private static TimeSpan TimeoutOrDefault(TimeSpan? value, TimeSpan fallback)
    {
        if (!value.HasValue)
        {
            return fallback;
        }

        if (value.Value == Timeout.InfiniteTimeSpan)
        {
            return Timeout.InfiniteTimeSpan;
        }

        return value.Value <= TimeSpan.Zero
            ? fallback
            : value.Value;
    }

    private static TimeSpan InitialCardWaitTimeoutOrDefault(TimeSpan? value)
    {
        if (!value.HasValue || value.Value <= TimeSpan.Zero || value.Value == Timeout.InfiniteTimeSpan)
        {
            return Timeout.InfiniteTimeSpan;
        }

        return value.Value;
    }
}

public enum ReviewSessionStatus
{
    Starting,
    ConnectingToAnki,
    OpeningAnki,
    StartingDeckReview,
    WaitingForManualReview,
    AnswerCurrentCard,
    Complete,
    Failed
}
