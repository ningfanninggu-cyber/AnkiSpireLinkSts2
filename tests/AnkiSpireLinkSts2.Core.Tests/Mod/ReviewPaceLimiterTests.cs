extern alias ModAssembly;

using ModAssembly::AnkiSpireLinkSts2.Mod.Adapters;

namespace AnkiSpireLinkSts2.Core.Tests.Mod;

public class ReviewPaceLimiterTests
{
    [Fact]
    public void UnlimitedCombatLimitDoesNotBlockAcceptedReviews()
    {
        ReviewPaceLimiter limiter = new();

        limiter.RecordAcceptedReview();
        limiter.RecordAcceptedReview();

        Assert.Null(limiter.BlockReason(maxReviewsPerCombat: 0, limitToOncePerTurn: false));
    }

    [Fact]
    public void CombatLimitBlocksAfterConfiguredAcceptedReviewsUntilCombatReset()
    {
        ReviewPaceLimiter limiter = new();

        Assert.Null(limiter.BlockReason(maxReviewsPerCombat: 2, limitToOncePerTurn: false));
        limiter.RecordAcceptedReview();
        Assert.Null(limiter.BlockReason(maxReviewsPerCombat: 2, limitToOncePerTurn: false));
        limiter.RecordAcceptedReview();

        Assert.Equal(ReviewPaceBlockReason.CombatLimitReached, limiter.BlockReason(2, false));

        limiter.ResetCombat();

        Assert.Null(limiter.BlockReason(maxReviewsPerCombat: 2, limitToOncePerTurn: false));
    }

    [Fact]
    public void OncePerTurnBlocksSecondAcceptedReviewUntilTurnReset()
    {
        ReviewPaceLimiter limiter = new();

        Assert.Null(limiter.BlockReason(maxReviewsPerCombat: 0, limitToOncePerTurn: true));
        limiter.RecordAcceptedReview();

        Assert.Equal(ReviewPaceBlockReason.TurnLimitReached, limiter.BlockReason(0, true));

        limiter.ResetTurn();

        Assert.Null(limiter.BlockReason(maxReviewsPerCombat: 0, limitToOncePerTurn: true));
    }

    [Fact]
    public void ForgottenAcceptedReviewRestoresCombatAndTurnCapacity()
    {
        ReviewPaceLimiter limiter = new();

        limiter.RecordAcceptedReview();
        Assert.Equal(ReviewPaceBlockReason.CombatLimitReached, limiter.BlockReason(1, false));
        Assert.Equal(ReviewPaceBlockReason.TurnLimitReached, limiter.BlockReason(0, true));

        limiter.ForgetAcceptedReview();

        Assert.Null(limiter.BlockReason(maxReviewsPerCombat: 1, limitToOncePerTurn: false));
        Assert.Null(limiter.BlockReason(maxReviewsPerCombat: 0, limitToOncePerTurn: true));
    }

    [Fact]
    public void ForgetAcceptedReviewIsClampedAtZero()
    {
        ReviewPaceLimiter limiter = new();

        limiter.ForgetAcceptedReview();
        limiter.ForgetAcceptedReview();

        Assert.Null(limiter.BlockReason(maxReviewsPerCombat: 1, limitToOncePerTurn: true));
    }
}
