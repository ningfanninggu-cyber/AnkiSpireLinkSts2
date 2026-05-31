namespace AnkiSpireLinkSts2.Mod.Adapters;

public enum ReviewPaceBlockReason
{
    CombatLimitReached,
    TurnLimitReached
}

public sealed class ReviewPaceLimiter
{
    private readonly object gate = new();
    private int reviewsThisCombat;
    private int reviewsThisTurn;

    public ReviewPaceBlockReason? BlockReason(int maxReviewsPerCombat, bool limitToOncePerTurn)
    {
        lock (gate)
        {
            int normalizedMax = Math.Max(0, maxReviewsPerCombat);
            if (normalizedMax > 0 && reviewsThisCombat >= normalizedMax)
            {
                return ReviewPaceBlockReason.CombatLimitReached;
            }

            if (limitToOncePerTurn && reviewsThisTurn >= 1)
            {
                return ReviewPaceBlockReason.TurnLimitReached;
            }

            return null;
        }
    }

    public void RecordAcceptedReview()
    {
        lock (gate)
        {
            reviewsThisCombat++;
            reviewsThisTurn++;
        }
    }

    public void ForgetAcceptedReview()
    {
        lock (gate)
        {
            reviewsThisCombat = Math.Max(0, reviewsThisCombat - 1);
            reviewsThisTurn = Math.Max(0, reviewsThisTurn - 1);
        }
    }

    public void ResetTurn()
    {
        lock (gate)
        {
            reviewsThisTurn = 0;
        }
    }

    public void ResetCombat()
    {
        lock (gate)
        {
            reviewsThisCombat = 0;
            reviewsThisTurn = 0;
        }
    }
}
