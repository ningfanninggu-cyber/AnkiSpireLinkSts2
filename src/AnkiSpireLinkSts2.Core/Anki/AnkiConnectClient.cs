using System.Text.Json;
using System.Text.Json.Nodes;
using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Core.Anki;

public sealed class AnkiConnectClient
{
    private const int ApiVersion = 6;
    private readonly IAnkiConnectTransport transport;

    public AnkiConnectClient(IAnkiConnectTransport transport)
    {
        this.transport = transport ?? throw new ArgumentNullException(nameof(transport));
    }

    public string DeckName { get; private set; } = "";

    public void SetDeckName(string? deckName)
    {
        DeckName = (deckName ?? "").Trim();
    }

    public async Task<bool> StartDeckReviewAsync(string? deckName, CancellationToken cancellationToken = default)
    {
        string cleaned = (deckName ?? "").Trim();
        if (cleaned.Length == 0)
        {
            return false;
        }

        JsonObject parameters = new()
        {
            ["name"] = cleaned
        };

        JsonElement? result = await InvokeAsync("guiDeckReview", parameters, cancellationToken).ConfigureAwait(false);
        return result.HasValue && result.Value.ValueKind == JsonValueKind.True;
    }

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        JsonElement? result = await InvokeAsync("version", null, cancellationToken).ConfigureAwait(false);
        return result.HasValue && result.Value.ValueKind == JsonValueKind.Number;
    }

    public async Task<AnkiGuiCard?> CurrentGuiCardAsync(CancellationToken cancellationToken = default)
    {
        JsonElement? result = await InvokeAsync("guiCurrentCard", null, cancellationToken).ConfigureAwait(false);
        if (!result.HasValue || result.Value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        long? cardId = GetLong(result.Value, "cardId");
        if (!cardId.HasValue || cardId.Value <= 0)
        {
            return null;
        }

        return new AnkiGuiCard(cardId.Value, GetString(result.Value, "deckName"));
    }

    public async Task<IReadOnlyList<string>> DeckNamesAsync(CancellationToken cancellationToken = default)
    {
        JsonElement? result = await InvokeAsync("deckNames", null, cancellationToken).ConfigureAwait(false);
        if (!result.HasValue || result.Value.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<string>();
        }

        HashSet<string> seen = new(StringComparer.Ordinal);
        List<string> deckNames = new();
        foreach (JsonElement item in result.Value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            string cleaned = (item.GetString() ?? "").Trim();
            if (cleaned.Length > 0 && seen.Add(cleaned))
            {
                deckNames.Add(cleaned);
            }
        }

        return deckNames;
    }

    public async Task<AnkiEase?> LatestReviewEaseAtOrAfterAsync(
        IEnumerable<long> cardIds,
        long baselineReviewId,
        CancellationToken cancellationToken = default)
    {
        List<long> uniqueCardIds = UniquePositiveCardIds(cardIds);
        if (uniqueCardIds.Count == 0)
        {
            return null;
        }

        JsonArray cards = new(uniqueCardIds.Select(id => JsonValue.Create(id)).ToArray<JsonNode?>());
        JsonObject parameters = new()
        {
            ["cards"] = cards
        };

        JsonElement? result = await InvokeAsync("getReviewsOfCards", parameters, cancellationToken).ConfigureAwait(false);
        if (!result.HasValue || result.Value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        ReviewLogEntry? latest = null;
        foreach (long cardId in uniqueCardIds)
        {
            if (!result.Value.TryGetProperty(cardId.ToString(), out JsonElement entries)
                || entries.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (JsonElement entry in entries.EnumerateArray())
            {
                ReviewLogEntry? parsed = ParseReviewLogEntry(entry);
                if (parsed is null || parsed.ReviewId < baselineReviewId)
                {
                    continue;
                }

                if (latest is null || parsed.ReviewId > latest.ReviewId)
                {
                    latest = parsed;
                }
            }
        }

        return latest?.Ease;
    }

    private async Task<JsonElement?> InvokeAsync(
        string action,
        JsonObject? parameters,
        CancellationToken cancellationToken)
    {
        JsonObject request = new()
        {
            ["action"] = action,
            ["version"] = ApiVersion,
            ["params"] = parameters ?? new JsonObject()
        };

        try
        {
            string responseJson = await transport.PostAsync(request.ToJsonString(), cancellationToken).ConfigureAwait(false);
            using JsonDocument response = JsonDocument.Parse(responseJson);
            JsonElement root = response.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (root.TryGetProperty("error", out JsonElement error) && error.ValueKind != JsonValueKind.Null)
            {
                return null;
            }

            return root.TryGetProperty("result", out JsonElement result) ? result.Clone() : null;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static ReviewLogEntry? ParseReviewLogEntry(JsonElement entry)
    {
        if (entry.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        long? reviewId = GetLong(entry, "id");
        int? easeValue = GetInt(entry, "ease");
        if (!reviewId.HasValue || reviewId.Value <= 0 || !easeValue.HasValue)
        {
            return null;
        }

        AnkiEase? ease = EaseFromAnkiValue(easeValue.Value);
        return ease.HasValue ? new ReviewLogEntry(reviewId.Value, ease.Value) : null;
    }

    private static AnkiEase? EaseFromAnkiValue(int value) =>
        value switch
        {
            1 => AnkiEase.Again,
            2 => AnkiEase.Hard,
            3 => AnkiEase.Good,
            4 => AnkiEase.Easy,
            _ => null
        };

    private static List<long> UniquePositiveCardIds(IEnumerable<long> cardIds)
    {
        HashSet<long> seen = new();
        List<long> result = new();
        foreach (long cardId in cardIds)
        {
            if (cardId > 0 && seen.Add(cardId))
            {
                result.Add(cardId);
            }
        }

        return result;
    }

    private static long? GetLong(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Number)
        {
            return null;
        }

        return value.TryGetInt64(out long parsed) ? parsed : null;
    }

    private static int? GetInt(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Number)
        {
            return null;
        }

        return value.TryGetInt32(out int parsed) ? parsed : null;
    }

    private static string GetString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
        {
            return "";
        }

        return value.GetString() ?? "";
    }

    private sealed record ReviewLogEntry(long ReviewId, AnkiEase Ease);
}
