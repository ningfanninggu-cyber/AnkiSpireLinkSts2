using AnkiSpireLinkSts2.Core.Anki;
using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Core.Tests.Anki;

public class ExternalAnkiReviewSessionTests
{
    [Fact]
    public async Task FocusesAnkiStartsConfiguredDeckAndCompletesFromReviewLogEase()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":6,"error":null}""");
        transport.Responses.Enqueue("""{"result":true,"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":42,"deckName":"Daily English"},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"42":[{"id":100,"ease":3},{"id":110,"ease":4}]},"error":null}""");
        AnkiConnectClient client = new(transport);
        client.SetDeckName("Daily English");
        RecordingApplicationController applications = new();
        ExternalAnkiReviewSession session = new(
            client,
            applications,
            pollInterval: TimeSpan.FromMilliseconds(1),
            initialCardWaitTimeout: TimeSpan.FromMilliseconds(500),
            clock: () => 105);

        ReviewSessionResult result = await session.RunAsync();

        Assert.True(result.Successful);
        Assert.Equal(AnkiEase.Easy, result.Ease);
        Assert.Equal(new[] { "anki", "game" }, applications.FocusEvents);
        Assert.Contains("\"action\":\"version\"", transport.Requests[0]);
        Assert.Contains("\"action\":\"guiDeckReview\"", transport.Requests[1]);
    }

    [Fact]
    public async Task BlankDeckNameWaitsForManualReviewWithoutStartingDeck()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":6,"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":42,"deckName":"Manual Deck"},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"42":[{"id":120,"ease":2}]},"error":null}""");
        AnkiConnectClient client = new(transport);
        ExternalAnkiReviewSession session = new(
            client,
            new RecordingApplicationController(),
            pollInterval: TimeSpan.FromMilliseconds(1),
            initialCardWaitTimeout: TimeSpan.FromMilliseconds(500),
            clock: () => 115);

        ReviewSessionResult result = await session.RunAsync();

        Assert.True(result.Successful);
        Assert.Equal(AnkiEase.Hard, result.Ease);
        Assert.DoesNotContain(transport.Requests, request => request.Contains("\"action\":\"guiDeckReview\""));
        Assert.Contains("\"action\":\"version\"", transport.Requests[0]);
        Assert.Contains("\"action\":\"guiCurrentCard\"", transport.Requests[1]);
    }

    [Fact]
    public async Task ConfiguredDeckFailureStopsBeforeWaitingForCurrentCard()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":6,"error":null}""");
        transport.Responses.Enqueue("""{"result":null,"error":"deck was not found"}""");
        AnkiConnectClient client = new(transport);
        client.SetDeckName("Typo Deck");
        RecordingApplicationController applications = new();
        ExternalAnkiReviewSession session = new(
            client,
            applications,
            pollInterval: TimeSpan.FromMilliseconds(1),
            initialCardWaitTimeout: TimeSpan.FromMilliseconds(500));

        ReviewSessionResult result = await session.RunAsync();

        Assert.False(result.Successful);
        Assert.Equal(ReviewFailureReason.DeckUnavailable, result.FailureReason);
        Assert.Contains("Typo Deck", result.FailureMessage);
        Assert.Equal(new[] { "anki", "game" }, applications.FocusEvents);
        Assert.Equal(2, transport.Requests.Count);
        Assert.Contains("\"action\":\"guiDeckReview\"", transport.Requests[1]);
        Assert.DoesNotContain(transport.Requests, request => request.Contains("\"action\":\"guiCurrentCard\""));
    }

    [Fact]
    public async Task FollowsCurrentCardWhenAnkiAdvancesDuringReview()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":6,"error":null}""");
        transport.Responses.Enqueue("""{"result":true,"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":42,"deckName":"Daily English"},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"42":[]},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":43,"deckName":"Daily English"},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"42":[],"43":[{"id":130,"ease":4}]},"error":null}""");
        AnkiConnectClient client = new(transport);
        client.SetDeckName("Daily English");
        ExternalAnkiReviewSession session = new(
            client,
            new RecordingApplicationController(),
            pollInterval: TimeSpan.FromMilliseconds(1),
            initialCardWaitTimeout: TimeSpan.FromMilliseconds(500),
            clock: () => 125);

        ReviewSessionResult result = await session.RunAsync();

        Assert.True(result.Successful);
        Assert.Equal(AnkiEase.Easy, result.Ease);
        Assert.Contains("\"cards\":[42,43]", transport.Requests.Last());
    }

    [Fact]
    public async Task InvalidCurrentCardDoesNotDisableInitialDetectionTimeout()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":6,"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":0,"deckName":""},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":0,"deckName":""},"error":null}""");
        AnkiConnectClient client = new(transport);
        long[] times = { 0, 0, 100, 100, 200 };
        int index = 0;
        RecordingApplicationController applications = new();
        ExternalAnkiReviewSession session = new(
            client,
            applications,
            pollInterval: TimeSpan.FromMilliseconds(1),
            initialCardWaitTimeout: TimeSpan.FromMilliseconds(5),
            clock: () => times[Math.Min(index++, times.Length - 1)]);

        ReviewSessionResult result = await session.RunAsync();

        Assert.False(result.Successful);
        Assert.Equal(ReviewFailureReason.NoActiveCard, result.FailureReason);
        Assert.Equal(new[] { "anki", "game" }, applications.FocusEvents);
    }

    [Fact]
    public async Task DetectedCurrentCardCanBeAnsweredAfterInitialDetectionTimeout()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":6,"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":42,"deckName":"Long Cards"},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"42":[]},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":42,"deckName":"Long Cards"},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"42":[{"id":300000,"ease":3}]},"error":null}""");
        AnkiConnectClient client = new(transport);
        long[] times = { 0, 0, 0, 300000 };
        int index = 0;
        RecordingApplicationController applications = new();
        ExternalAnkiReviewSession session = new(
            client,
            applications,
            pollInterval: TimeSpan.FromMilliseconds(1),
            initialCardWaitTimeout: TimeSpan.FromMilliseconds(5),
            clock: () => times[Math.Min(index++, times.Length - 1)]);

        ReviewSessionResult result = await session.RunAsync();

        Assert.True(result.Successful);
        Assert.Equal(AnkiEase.Good, result.Ease);
        Assert.Equal(new[] { "anki", "game" }, applications.FocusEvents);
        Assert.Equal(5, transport.Requests.Count);
    }

    [Fact]
    public async Task ZeroInitialCardWaitTimeoutKeepsWaitingForFirstManualCard()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":6,"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":0,"deckName":""},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":42,"deckName":"Very Long Cards"},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"42":[]},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"cardId":42,"deckName":"Very Long Cards"},"error":null}""");
        transport.Responses.Enqueue("""{"result":{"42":[{"id":720000,"ease":3}]},"error":null}""");
        AnkiConnectClient client = new(transport);
        long[] times = { 0, 0, 61000, 120000, 720000 };
        int index = 0;
        ExternalAnkiReviewSession session = new(
            client,
            new RecordingApplicationController(),
            pollInterval: TimeSpan.FromMilliseconds(1),
            ankiConnectStartupTimeout: Timeout.InfiniteTimeSpan,
            initialCardWaitTimeout: TimeSpan.Zero,
            clock: () => times[Math.Min(index++, times.Length - 1)]);

        ReviewSessionResult result = await session.RunAsync();

        Assert.True(result.Successful);
        Assert.Equal(AnkiEase.Good, result.Ease);
        Assert.Equal(6, transport.Requests.Count);
    }

    [Fact]
    public async Task UnavailableAnkiConnectFailsBeforeUnlimitedManualCardWait()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":null,"error":"missing AnkiConnect"}""");
        AnkiConnectClient client = new(transport);
        long[] times = { 0, 0, 0, 100 };
        int index = 0;
        RecordingApplicationController applications = new();
        ExternalAnkiReviewSession session = new(
            client,
            applications,
            pollInterval: TimeSpan.FromMilliseconds(1),
            ankiConnectStartupTimeout: TimeSpan.FromMilliseconds(5),
            initialCardWaitTimeout: TimeSpan.Zero,
            clock: () => times[Math.Min(index++, times.Length - 1)]);

        ReviewSessionResult result = await session.RunAsync();

        Assert.False(result.Successful);
        Assert.Equal(ReviewFailureReason.AnkiUnavailable, result.FailureReason);
        Assert.Contains("AnkiConnect", result.FailureMessage);
        Assert.Equal(new[] { "anki", "game" }, applications.FocusEvents);
        Assert.Single(transport.Requests);
        Assert.Contains("\"action\":\"version\"", transport.Requests.Single());
    }

    [Fact]
    public async Task ZeroAnkiConnectStartupTimeoutUsesDefaultFailureWindow()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":null,"error":"missing AnkiConnect"}""");
        AnkiConnectClient client = new(transport);
        long[] times = { 0, 0, 0, 61_000 };
        int index = 0;
        ExternalAnkiReviewSession session = new(
            client,
            new RecordingApplicationController(),
            pollInterval: TimeSpan.FromMilliseconds(1),
            ankiConnectStartupTimeout: TimeSpan.Zero,
            initialCardWaitTimeout: TimeSpan.Zero,
            clock: () => times[Math.Min(index++, times.Length - 1)]);

        ReviewSessionResult result = await session.RunAsync();

        Assert.False(result.Successful);
        Assert.Equal(ReviewFailureReason.AnkiUnavailable, result.FailureReason);
        Assert.Single(transport.Requests);
        Assert.Contains("\"action\":\"version\"", transport.Requests.Single());
    }

    [Fact]
    public async Task CancellationReturnsCancelledResult()
    {
        RecordingTransport transport = new();
        AnkiConnectClient client = new(transport);
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();
        ExternalAnkiReviewSession session = new(
            client,
            new RecordingApplicationController(),
            pollInterval: TimeSpan.FromMilliseconds(1),
            initialCardWaitTimeout: TimeSpan.FromMilliseconds(500));

        ReviewSessionResult result = await session.RunAsync(cancellation.Token);

        Assert.False(result.Successful);
        Assert.Equal(ReviewFailureReason.Cancelled, result.FailureReason);
        Assert.Empty(transport.Requests);
    }

    private sealed class RecordingTransport : IAnkiConnectTransport
    {
        public Queue<string> Responses { get; } = new();
        public List<string> Requests { get; } = new();

        public Task<string> PostAsync(string requestJson, CancellationToken cancellationToken = default)
        {
            Requests.Add(requestJson);
            return Task.FromResult(Responses.Count == 0
                ? """{"result":null,"error":"missing test response"}"""
                : Responses.Dequeue());
        }
    }

    private sealed class RecordingApplicationController : IExternalApplicationController
    {
        public List<string> FocusEvents { get; } = new();

        public bool SwitchesFocus => true;

        public Task FocusAnkiAsync(CancellationToken cancellationToken = default)
        {
            FocusEvents.Add("anki");
            return Task.CompletedTask;
        }

        public Task FocusGameAsync(CancellationToken cancellationToken = default)
        {
            FocusEvents.Add("game");
            return Task.CompletedTask;
        }
    }
}
