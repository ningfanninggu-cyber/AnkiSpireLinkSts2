namespace AnkiSpireLinkSts2.Mod.Adapters;

public sealed class RewardHistoryLog
{
    private readonly int capacity;
    private readonly object gate = new();
    private readonly List<string> latestFirst = new();

    public RewardHistoryLog(int capacity = 5)
    {
        this.capacity = Math.Max(1, capacity);
    }

    public IReadOnlyList<string> LatestFirst
    {
        get
        {
            lock (gate)
            {
                return latestFirst.ToArray();
            }
        }
    }

    public IReadOnlyList<string> Add(string entry)
    {
        string trimmed = entry.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return LatestFirst;
        }

        lock (gate)
        {
            latestFirst.Insert(0, trimmed);
            if (latestFirst.Count > capacity)
            {
                latestFirst.RemoveRange(capacity, latestFirst.Count - capacity);
            }

            return latestFirst.ToArray();
        }
    }
}
