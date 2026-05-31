using System.Text.Json;
using AnkiSpireLinkSts2.Core.Anki;
using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Core.Tests.Anki;

public class AnkiConnectClientTests
{
    [Fact]
    public async Task StartDeckReviewSendsGuiDeckReviewRequest()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":true,"error":null}""");
        AnkiConnectClient client = new(transport);

        bool started = await client.StartDeckReviewAsync("Daily English");

        JsonElement request = ParseRequest(transport.Requests.Single());
        Assert.True(started);
        Assert.Equal("guiDeckReview", request.GetProperty("action").GetString());
        Assert.Equal(6, request.GetProperty("version").GetInt32());
        Assert.Equal("Daily English", request.GetProperty("params").GetProperty("name").GetString());
    }

    [Fact]
    public async Task IsAvailableSendsVersionRequest()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":6,"error":null}""");
        AnkiConnectClient client = new(transport);

        bool available = await client.IsAvailableAsync();

        JsonElement request = ParseRequest(transport.Requests.Single());
        Assert.True(available);
        Assert.Equal("version", request.GetProperty("action").GetString());
        Assert.Equal(6, request.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task CurrentGuiCardParsesValidCurrentCard()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":{"cardId":42,"deckName":"Math"},"error":null}""");
        AnkiConnectClient client = new(transport);

        AnkiGuiCard? card = await client.CurrentGuiCardAsync();

        Assert.NotNull(card);
        Assert.Equal(42, card.CardId);
        Assert.Equal("Math", card.DeckName);
    }

    [Fact]
    public async Task CurrentGuiCardIgnoresMissingOrInvalidCardId()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":{"cardId":0,"deckName":"Math"},"error":null}""");
        AnkiConnectClient client = new(transport);

        AnkiGuiCard? card = await client.CurrentGuiCardAsync();

        Assert.Null(card);
    }

    [Fact]
    public async Task CurrentGuiCardTreatsMalformedDeckNameAsEmptyInsteadOfThrowing()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":{"cardId":42,"deckName":123},"error":null}""");
        AnkiConnectClient client = new(transport);

        AnkiGuiCard? card = await client.CurrentGuiCardAsync();

        Assert.NotNull(card);
        Assert.Equal(42, card.CardId);
        Assert.Equal("", card.DeckName);
    }

    [Fact]
    public async Task DeckNamesSendsDeckNamesRequestAndReturnsCleanDistinctNames()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":["Default"," Japanese::Daily ","",123,"Default","医学"],"error":null}""");
        AnkiConnectClient client = new(transport);

        IReadOnlyList<string> deckNames = await client.DeckNamesAsync();

        JsonElement request = ParseRequest(transport.Requests.Single());
        Assert.Equal("deckNames", request.GetProperty("action").GetString());
        Assert.Equal(6, request.GetProperty("version").GetInt32());
        Assert.Equal(new[] { "Default", "Japanese::Daily", "医学" }, deckNames);
    }

    [Fact]
    public async Task DeckNamesReturnsEmptyListWhenAnkiConnectResultIsMalformed()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":{"not":"a list"},"error":null}""");
        AnkiConnectClient client = new(transport);

        IReadOnlyList<string> deckNames = await client.DeckNamesAsync();

        Assert.Empty(deckNames);
    }

    [Fact]
    public async Task LatestReviewEaseAtOrAfterPicksNewestCandidateReview()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue(
            """{"result":{"42":[{"id":1000,"ease":3}],"43":[{"id":999,"ease":2},{"id":1100,"ease":4}]},"error":null}""");
        AnkiConnectClient client = new(transport);

        AnkiEase? ease = await client.LatestReviewEaseAtOrAfterAsync(new long[] { 42, 43 }, baselineReviewId: 1000);

        JsonElement request = ParseRequest(transport.Requests.Single());
        Assert.Equal("getReviewsOfCards", request.GetProperty("action").GetString());
        Assert.Equal(new long[] { 42, 43 },
            request.GetProperty("params").GetProperty("cards").EnumerateArray().Select(item => item.GetInt64()).ToArray());
        Assert.Equal(AnkiEase.Easy, ease);
    }

    [Fact]
    public async Task ApiErrorsReturnEmptyResults()
    {
        RecordingTransport transport = new();
        transport.Responses.Enqueue("""{"result":null,"error":"Anki is not available"}""");
        AnkiConnectClient client = new(transport);

        AnkiGuiCard? card = await client.CurrentGuiCardAsync();

        Assert.Null(card);
    }

    private static JsonElement ParseRequest(string requestJson)
    {
        using JsonDocument document = JsonDocument.Parse(requestJson);
        return document.RootElement.Clone();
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
}
