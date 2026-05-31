using AnkiSpireLinkSts2.Core.Rewards;
using AnkiSpireLinkSts2.Mod.Adapters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace AnkiSpireLinkSts2.Mod.Sts2;

internal sealed class Sts2GameRewardGateway : IGameRewardGateway
{
    private readonly Player player;
    private readonly PlayerChoiceContext choiceContext;
    private readonly CardPlay cardPlay;
    private bool queuedPostCombatReward;

    public Sts2GameRewardGateway(Player player, PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        this.player = player ?? throw new ArgumentNullException(nameof(player));
        this.choiceContext = choiceContext ?? throw new ArgumentNullException(nameof(choiceContext));
        this.cardPlay = cardPlay ?? throw new ArgumentNullException(nameof(cardPlay));
    }

    public Task GainBlockAsync(int amount, CancellationToken cancellationToken = default) =>
        CreatureCmd.GainBlock(player.Creature, amount, ValueProp.Unpowered, cardPlay);

    public Task GainMaxHpAsync(int amount, CancellationToken cancellationToken = default) =>
        CreatureCmd.GainMaxHp(player.Creature, amount);

    public Task GainEnergyAsync(int amount, CancellationToken cancellationToken = default) =>
        PlayerCmd.GainEnergy(amount, player);

    public Task DrawCardsAsync(int count, CancellationToken cancellationToken = default) =>
        CardPileCmd.Draw(choiceContext, count, player);

    public async Task ApplyTemporaryStrengthAsync(int amount, CancellationToken cancellationToken = default)
    {
        await PowerCmd.Apply<AnkiTemporaryStrengthPower>(player.Creature, amount, player.Creature, cardPlay.Card);
    }

    public async Task ApplyTemporaryDexterityAsync(int amount, CancellationToken cancellationToken = default)
    {
        await PowerCmd.Apply<AnkiTemporaryDexterityPower>(player.Creature, amount, player.Creature, cardPlay.Card);
    }

    public Task HealAsync(int amount, CancellationToken cancellationToken = default) =>
        CreatureCmd.Heal(player.Creature, amount);

    public Task GainGoldAsync(int amount, CancellationToken cancellationToken = default)
    {
        if (TryQueuePostCombatReward(new GoldReward(amount, player), $"gold {amount}"))
        {
            return Task.CompletedTask;
        }

        return PlayerCmd.GainGold(amount, player);
    }

    public async Task<bool> TryGrantRandomRelicAsync(
        RandomRelicRarity rarity,
        RelicPoolRules relicPoolRules,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (player.RunState is null || player.RelicGrabBag is null)
            {
                return SetRelicFailure("遗物未发放：当前没有可用的玩家遗物池。");
            }

            RelicPoolRules rules = relicPoolRules ?? RelicPoolRules.Empty;
            return rules.HasForcedIds
                ? await TryGrantForcedRelicAsync(rules)
                : await TryGrantFilteredRandomRelicAsync(rarity, rules);
        }
        catch (Exception exception)
        {
            return SetRelicFailure($"遗物未发放：随机遗物奖励异常，{exception.Message}");
        }
    }

    private async Task<bool> TryGrantFilteredRandomRelicAsync(RandomRelicRarity rarity, RelicPoolRules rules)
    {
        RelicRarity sts2Rarity = ToSts2Rarity(rarity);
        bool hasFilter = rules.HasAllowList || rules.HasBlockList;
        RelicModel relic = hasFilter
            ? RelicFactory.PullNextRelicFromFront(
                player,
                sts2Rarity,
                candidate => rules.AllowsNormalRandom(candidate.Id.Entry)).ToMutable()
            : RelicFactory.PullNextRelicFromFront(player, sts2Rarity).ToMutable();

        if (hasFilter && !rules.AllowsNormalRandom(relic.Id.Entry))
        {
            return SetRelicFailure($"遗物未发放：候选遗物被白名单/黑名单过滤（{relic.Id.Entry}）。");
        }

        return await ObtainRelicAsync(relic);
    }

    private async Task<bool> TryGrantForcedRelicAsync(RelicPoolRules rules)
    {
        foreach (string relicId in rules.ForcedRelicIds)
        {
            if (!rules.AllowsForcedCandidate(relicId))
            {
                SetRelicFailure($"遗物未发放：指定遗物 {relicId} 被白名单/黑名单过滤。");
                continue;
            }

            RelicModel? model = FindRelicById(relicId);
            if (model is null)
            {
                SetRelicFailure($"遗物未发放：指定遗物 {relicId} 不存在于当前 STS2 遗物数据库。");
                continue;
            }

            try
            {
                RelicModel relic = RelicFactory.PullNextRelicFromFront(
                    player,
                    model.Rarity,
                    candidate => SameRelicId(candidate.Id.Entry, model.Id.Entry)).ToMutable();

                if (!SameRelicId(relic.Id.Entry, model.Id.Entry))
                {
                    SetRelicFailure($"遗物未发放：指定遗物 {model.Id.Entry} 当前不在可用遗物池。");
                    continue;
                }

                return await ObtainRelicAsync(relic);
            }
            catch (Exception exception)
            {
                SetRelicFailure($"遗物未发放：指定遗物 {model.Id.Entry} 无法从当前遗物池取出，{exception.Message}");
            }
        }

        return SetRelicFailure("遗物未发放：指定遗物都不可用。请检查强制遗物 ID、白名单/黑名单和当前遗物池。");
    }

    private bool SetRelicFailure(string message)
    {
        RandomRelicAwardedMessage = message;
        AnkiSpireLinkSts2Main.Logger.Warn(message);
        return false;
    }

    private async Task<bool> ObtainRelicAsync(RelicModel relic)
    {
        if (TryQueuePostCombatReward(new RelicReward(relic, player), $"relic {relic.Id.Entry}"))
        {
            RandomRelicAwardedMessage = $"relic {relic.Id.Entry} (战斗后领取)";
            AnkiSpireLinkSts2Main.Logger.Info($"Queued Anki random reward {RandomRelicAwardedMessage}.");
            return true;
        }

        RelicModel obtained = await RelicCmd.Obtain(relic, player);
        RandomRelicAwardedMessage = $"relic {obtained.Id.Entry}";
        AnkiSpireLinkSts2Main.Logger.Info($"Obtained Anki random reward {RandomRelicAwardedMessage}.");
        return true;
    }

    private bool TryQueuePostCombatReward(Reward reward, string description)
    {
        if (AnkiSpireLinkConfig.Current.RewardDeliveryTiming is not RewardDeliveryTiming.PostCombat)
        {
            return false;
        }

        if (player.RunState?.CurrentRoom is not CombatRoom combatRoom)
        {
            AnkiSpireLinkSts2Main.Logger.Warn(
                $"Could not queue Anki post-combat reward {description}: current room is not combat.");
            return false;
        }

        combatRoom.AddExtraReward(player, reward);
        queuedPostCombatReward = true;
        AnkiSpireLinkSts2Main.Logger.Info($"Queued Anki post-combat reward {description}.");
        return true;
    }

    private static RelicModel? FindRelicById(string relicId) =>
        ModelDb.AllRelics.FirstOrDefault(relic => SameRelicId(relic.Id.Entry, relicId));

    private static bool SameRelicId(string left, string right) =>
        string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

    private static RelicRarity ToSts2Rarity(RandomRelicRarity rarity) =>
        rarity switch
        {
            RandomRelicRarity.Common => RelicRarity.Common,
            RandomRelicRarity.Uncommon => RelicRarity.Uncommon,
            RandomRelicRarity.Rare => RelicRarity.Rare,
            _ => RelicRarity.Common
        };

    public void ShowRewardMessage(string message)
    {
        string trimmed = message.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return;
        }

        if (queuedPostCombatReward && !trimmed.Contains("战斗结束奖励界面", StringComparison.Ordinal))
        {
            trimmed = $"{trimmed}；金币/遗物将在战斗结束奖励界面领取";
        }

        AnkiSpireLinkSts2Main.Logger.Info(trimmed);
        if (!AnkiSpireLinkConfig.Current.ShowRewardMessages)
        {
            return;
        }

        Sts2SpeechBubbleGateway.TryShow(
            player.Creature,
            trimmed,
            AnkiSpireLinkConfig.Current.RewardMessageSeconds,
            "reward");
    }

    public string? RandomRelicAwardedMessage { get; private set; }
}
