extern alias ModAssembly;

using System.Reflection;
using AnkiSpireLinkSts2.Core.Anki;
using AnkiSpireLinkSts2.Core.Rewards;
using ModAssembly::AnkiSpireLinkSts2.Mod.Adapters;
using ModAssembly::AnkiSpireLinkSts2.Mod.Sts2;

namespace AnkiSpireLinkSts2.Core.Tests.Randomized;

public class RandomizedInvariantTests
{
    [Fact]
    public void RandomRewardPolicyKeepsRewardsWithinExpectedBounds()
    {
        Random random = new(0xA17);
        AnkiEase[] eases = Enum.GetValues<AnkiEase>();

        for (int i = 0; i < 20_000; i++)
        {
            AnkiEase ease = eases[random.Next(eases.Length)];
            int percentRoll = RandomInt32(random);
            int amountRoll = RandomInt32(random);
            int relicTierRoll = RandomInt32(random);
            RewardTuning tuning = new(RandomInt32(random));

            RandomReward reward = RewardPolicy.RandomBonusFor(ease, percentRoll, amountRoll, relicTierRoll, tuning);

            Assert.True(Enum.IsDefined(reward.Type), $"Unexpected random reward type {reward.Type}.");
            switch (reward.Type)
            {
                case RandomRewardType.None:
                    Assert.Equal(RandomReward.None, reward);
                    break;
                case RandomRewardType.Relic:
                    Assert.NotNull(reward.RelicRarity);
                    Assert.True(Enum.IsDefined(reward.RelicRarity.Value));
                    Assert.Equal(0, reward.MaxHp);
                    Assert.Equal(0, reward.Heal);
                    Assert.Equal(0, reward.Gold);
                    break;
                case RandomRewardType.MaxHp:
                    Assert.InRange(reward.MaxHp, 3, 5);
                    Assert.Null(reward.RelicRarity);
                    Assert.Equal(0, reward.Heal);
                    Assert.Equal(0, reward.Gold);
                    break;
                case RandomRewardType.Heal:
                    Assert.InRange(reward.Heal, HealMin(ease), HealMax(ease));
                    Assert.Null(reward.RelicRarity);
                    Assert.Equal(0, reward.MaxHp);
                    Assert.Equal(0, reward.Gold);
                    break;
                case RandomRewardType.Gold:
                    Assert.InRange(reward.Gold, GoldMin(ease), GoldMax(ease));
                    Assert.Null(reward.RelicRarity);
                    Assert.Equal(0, reward.MaxHp);
                    Assert.Equal(0, reward.Heal);
                    break;
                default:
                    throw new InvalidOperationException($"Unhandled reward type {reward.Type}.");
            }
        }
    }

    [Fact]
    public async Task AnkiConnectClientTreatsMalformedAndOddResponsesAsSafeFailures()
    {
        string[] responses =
        [
            "",
            "not json",
            "[]",
            "{}",
            """{"error":"boom","result":{"cardId":42}}""",
            """{"error":null,"result":null}""",
            """{"error":null,"result":false}""",
            """{"error":null,"result":{"cardId":0,"deckName":"Deck"}}""",
            """{"error":null,"result":{"cardId":"42","deckName":"Deck"}}""",
            """{"error":null,"result":{"42":[{"id":1,"ease":99},{"id":"2","ease":3},{"id":3,"ease":"4"}]}}"""
        ];

        foreach (string response in responses)
        {
            AnkiConnectClient client = new(new StaticTransport(response));

            Assert.False(await client.IsAvailableAsync());
            Assert.False(await client.StartDeckReviewAsync("Deck"));
            Assert.Null(await client.CurrentGuiCardAsync());
            Assert.Null(await client.LatestReviewEaseAtOrAfterAsync([42], 0));
        }
    }

    [Fact]
    public void ReviewPaceLimiterMatchesAReferenceModelAcrossRandomActionSequences()
    {
        Random random = new(0x5EED);
        ReviewPaceLimiter limiter = new();
        int acceptedThisCombat = 0;
        int acceptedThisTurn = 0;

        for (int i = 0; i < 10_000; i++)
        {
            int maxReviewsPerCombat = random.Next(-5, 55);
            bool oncePerTurn = random.Next(2) == 0;
            ReviewPaceBlockReason? expected = ExpectedBlockReason(
                acceptedThisCombat,
                acceptedThisTurn,
                maxReviewsPerCombat,
                oncePerTurn);

            Assert.Equal(expected, limiter.BlockReason(maxReviewsPerCombat, oncePerTurn));

            switch (random.Next(4))
            {
                case 0:
                    limiter.RecordAcceptedReview();
                    acceptedThisCombat++;
                    acceptedThisTurn++;
                    break;
                case 1:
                    limiter.ResetTurn();
                    acceptedThisTurn = 0;
                    break;
                case 2:
                    limiter.ResetCombat();
                    acceptedThisCombat = 0;
                    acceptedThisTurn = 0;
                    break;
                default:
                    limiter.ForgetAcceptedReview();
                    acceptedThisCombat = Math.Max(0, acceptedThisCombat - 1);
                    acceptedThisTurn = Math.Max(0, acceptedThisTurn - 1);
                    break;
            }
        }
    }

    [Fact]
    public void ConfigNormalizationClampsRandomUiValuesIntoSafeRanges()
    {
        Type configType = typeof(AnkiSpireLinkSts2Main).Assembly.GetType(
            "AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkConfig",
            throwOnError: true)!;
        MethodInfo normalize = configType.GetMethod("Normalize", BindingFlags.NonPublic | BindingFlags.Static)!;
        Random random = new(0xC0FFEE);

        for (int i = 0; i < 5_000; i++)
        {
            object config = Activator.CreateInstance(configType, nonPublic: true)!;
            Set(config, "AnkiApplicationName", RandomMaybeBlank(random));
            Set(config, "AnkiProcessName", RandomMaybeBlank(random));
            Set(config, "GameApplicationName", RandomMaybeBlank(random));
            Set(config, "GameProcessName", RandomMaybeBlank(random));
            Set(config, "DeckName", RandomMaybeBlank(random));
            Set(config, "PollIntervalMilliseconds", RandomInt32(random));
            Set(config, "AnkiConnectStartupTimeoutSeconds", RandomInt32(random));
            Set(config, "InitialCardWaitTimeoutSeconds", RandomInt32(random));
            Set(config, "RewardMessageSeconds", RandomInt32(random));
            Set(config, "StatusMessageSeconds", RandomInt32(random));
            Set(config, "RewardDisplayPauseMilliseconds", RandomInt32(random));
            Set(config, "RelicChanceMultiplierPercent", RandomInt32(random));
            Set(config, "RandomRelicChancePercent", RandomInt32(random));
            Set(config, "AnkiAgainRelicChancePercent", RandomInt32(random));
            Set(config, "AnkiHardRelicChancePercent", RandomInt32(random));
            Set(config, "AnkiGoodRelicChancePercent", RandomInt32(random));
            Set(config, "AnkiEasyRelicChancePercent", RandomInt32(random));
            Set(config, "RewardOnlyCustomRelicChancePercent", RandomInt32(random));
            Set(config, "CustomRewardMultiplier", RandomInt32(random));
            Set(config, "CustomRewardBlock", RandomInt32(random));
            Set(config, "CustomRewardMaxHp", RandomInt32(random));
            Set(config, "CustomRewardEnergy", RandomInt32(random));
            Set(config, "CustomRewardDraw", RandomInt32(random));
            Set(config, "CustomRewardTemporaryStrength", RandomInt32(random));
            Set(config, "CustomRewardTemporaryDexterity", RandomInt32(random));
            Set(config, "CustomRewardHeal", RandomInt32(random));
            Set(config, "CustomRewardGold", RandomInt32(random));
            Set(config, "CustomAnkiAgainReward", CreateRandomRewardSettings(configType, "CustomAnkiAgainReward", random));
            Set(config, "CustomAnkiHardReward", CreateRandomRewardSettings(configType, "CustomAnkiHardReward", random));
            Set(config, "CustomAnkiGoodReward", CreateRandomRewardSettings(configType, "CustomAnkiGoodReward", random));
            Set(config, "CustomAnkiEasyReward", CreateRandomRewardSettings(configType, "CustomAnkiEasyReward", random));
            Set(config, "MaxAnkiReviewsPerCombat", RandomInt32(random));

            object normalized = normalize.Invoke(null, [config])!;

            Assert.Equal(4, Get<int>(normalized, "ConfigSchemaVersion"));
            Assert.NotEqual("", Get<string>(normalized, "AnkiApplicationName"));
            Assert.NotEqual("", Get<string>(normalized, "AnkiProcessName"));
            Assert.NotEqual("", Get<string>(normalized, "GameApplicationName"));
            Assert.NotEqual("", Get<string>(normalized, "GameProcessName"));
            string normalizedDeckName = Get<string>(normalized, "DeckName");
            Assert.NotNull(normalizedDeckName);
            Assert.Equal(normalizedDeckName.Trim(), normalizedDeckName);
            Assert.InRange(Get<int>(normalized, "PollIntervalMilliseconds"), 100, int.MaxValue);
            Assert.InRange(Get<int>(normalized, "AnkiConnectStartupTimeoutSeconds"), 1, int.MaxValue);
            Assert.InRange(Get<int>(normalized, "InitialCardWaitTimeoutSeconds"), 0, int.MaxValue);
            Assert.InRange(Get<int>(normalized, "RewardMessageSeconds"), 1, 30);
            Assert.InRange(Get<int>(normalized, "StatusMessageSeconds"), 1, 30);
            Assert.InRange(Get<int>(normalized, "RewardDisplayPauseMilliseconds"), 0, 10_000);
            Assert.Null(Get<int?>(normalized, "RelicChanceMultiplierPercent"));
            Assert.InRange(Get<int>(normalized, "RandomRelicChancePercent"), 0, 100);
            Assert.InRange(Get<int>(normalized, "AnkiAgainRelicChancePercent"), 0, 100);
            Assert.InRange(Get<int>(normalized, "AnkiHardRelicChancePercent"), 0, 100);
            Assert.InRange(Get<int>(normalized, "AnkiGoodRelicChancePercent"), 0, 100);
            Assert.InRange(Get<int>(normalized, "AnkiEasyRelicChancePercent"), 0, 100);
            Assert.InRange(Get<int>(normalized, "RewardOnlyCustomRelicChancePercent"), 0, 100);
            Assert.InRange(Get<int>(normalized, "CustomRewardMultiplier"), 1, 5);
            Assert.InRange(Get<int>(normalized, "CustomRewardBlock"), 0, 99);
            Assert.InRange(Get<int>(normalized, "CustomRewardMaxHp"), 0, 20);
            Assert.InRange(Get<int>(normalized, "CustomRewardEnergy"), 0, 10);
            Assert.InRange(Get<int>(normalized, "CustomRewardDraw"), 0, 10);
            Assert.InRange(Get<int>(normalized, "CustomRewardTemporaryStrength"), 0, 20);
            Assert.InRange(Get<int>(normalized, "CustomRewardTemporaryDexterity"), 0, 20);
            Assert.InRange(Get<int>(normalized, "CustomRewardHeal"), 0, 50);
            Assert.InRange(Get<int>(normalized, "CustomRewardGold"), 0, 999);
            AssertRewardSettingsInRange(Get<object>(normalized, "CustomAnkiAgainReward"));
            AssertRewardSettingsInRange(Get<object>(normalized, "CustomAnkiHardReward"));
            AssertRewardSettingsInRange(Get<object>(normalized, "CustomAnkiGoodReward"));
            AssertRewardSettingsInRange(Get<object>(normalized, "CustomAnkiEasyReward"));
            Assert.InRange(Get<int>(normalized, "MaxAnkiReviewsPerCombat"), 0, 50);
        }

        object zeroStartupTimeoutConfig = Activator.CreateInstance(configType, nonPublic: true)!;
        Set(zeroStartupTimeoutConfig, "AnkiConnectStartupTimeoutSeconds", 0);
        object normalizedZeroStartupTimeout = normalize.Invoke(null, [zeroStartupTimeoutConfig])!;
        Assert.Equal(60, Get<int>(normalizedZeroStartupTimeout, "AnkiConnectStartupTimeoutSeconds"));
    }

    [Fact]
    public void ConfigSupportsRewardOnlyRelicChancePerMode()
    {
        Type configType = typeof(AnkiSpireLinkSts2Main).Assembly.GetType(
            "AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkConfig",
            throwOnError: true)!;
        MethodInfo normalize = configType.GetMethod("Normalize", BindingFlags.NonPublic | BindingFlags.Static)!;
        MethodInfo chanceForMode = configType.GetMethod(
            "RelicChanceForRewardOnlyMode",
            BindingFlags.Instance | BindingFlags.Public)!;

        object config = Activator.CreateInstance(configType, nonPublic: true)!;
        Set(config, "RewardOnlyRelicChancePercent", 42);
        Set(config, "RewardOnlyLightPracticeRelicChancePercent", -1);
        Set(config, "RewardOnlyStableResourcesRelicChancePercent", 12);
        Set(config, "RewardOnlyCardBurstRelicChancePercent", 34);
        Set(config, "RewardOnlyTreasureRushRelicChancePercent", 100);
        Set(config, "RewardOnlyCustomRelicChancePercent", 77);

        object normalized = normalize.Invoke(null, [config])!;

        Assert.Equal(42, Get<int>(normalized, "RewardOnlyLightPracticeRelicChancePercent"));
        Assert.Equal(12, Get<int>(normalized, "RewardOnlyStableResourcesRelicChancePercent"));
        Assert.Equal(34, Get<int>(normalized, "RewardOnlyCardBurstRelicChancePercent"));
        Assert.Equal(100, Get<int>(normalized, "RewardOnlyTreasureRushRelicChancePercent"));
        Assert.Equal(77, Get<int>(normalized, "RewardOnlyCustomRelicChancePercent"));
        Assert.Equal(42, chanceForMode.Invoke(normalized, [RewardOnlyMode.LightPractice]));
        Assert.Equal(12, chanceForMode.Invoke(normalized, [RewardOnlyMode.StableResources]));
        Assert.Equal(34, chanceForMode.Invoke(normalized, [RewardOnlyMode.CardBurst]));
        Assert.Equal(100, chanceForMode.Invoke(normalized, [RewardOnlyMode.TreasureRush]));
        Assert.Equal(77, chanceForMode.Invoke(normalized, [RewardOnlyMode.Custom]));
    }

    [Fact]
    public void ConfigSupportsAnkiRelicChancePerEase()
    {
        Type configType = typeof(AnkiSpireLinkSts2Main).Assembly.GetType(
            "AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkConfig",
            throwOnError: true)!;
        MethodInfo normalize = configType.GetMethod("Normalize", BindingFlags.NonPublic | BindingFlags.Static)!;
        MethodInfo chanceForEase = configType.GetMethod(
            "RelicChanceForAnkiEase",
            BindingFlags.Instance | BindingFlags.Public)!;

        object config = Activator.CreateInstance(configType, nonPublic: true)!;
        Set(config, "AnkiReviewRelicChancePercent", 42);
        Set(config, "AnkiAgainRelicChancePercent", -1);
        Set(config, "AnkiHardRelicChancePercent", 12);
        Set(config, "AnkiGoodRelicChancePercent", 34);
        Set(config, "AnkiEasyRelicChancePercent", 100);

        object normalized = normalize.Invoke(null, [config])!;

        Assert.Equal(42, Get<int>(normalized, "AnkiAgainRelicChancePercent"));
        Assert.Equal(12, Get<int>(normalized, "AnkiHardRelicChancePercent"));
        Assert.Equal(34, Get<int>(normalized, "AnkiGoodRelicChancePercent"));
        Assert.Equal(100, Get<int>(normalized, "AnkiEasyRelicChancePercent"));
        Assert.Equal(42, chanceForEase.Invoke(normalized, [AnkiEase.Again]));
        Assert.Equal(12, chanceForEase.Invoke(normalized, [AnkiEase.Hard]));
        Assert.Equal(34, chanceForEase.Invoke(normalized, [AnkiEase.Good]));
        Assert.Equal(100, chanceForEase.Invoke(normalized, [AnkiEase.Easy]));
    }

    [Fact]
    public void ConfigBuildsCustomRewardOnlySettingsFromNormalizedValues()
    {
        Type configType = typeof(AnkiSpireLinkSts2Main).Assembly.GetType(
            "AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkConfig",
            throwOnError: true)!;
        MethodInfo normalize = configType.GetMethod("Normalize", BindingFlags.NonPublic | BindingFlags.Static)!;
        MethodInfo customSettings = configType.GetMethod(
            "CustomRewardOnlySettings",
            BindingFlags.Instance | BindingFlags.Public)!;

        object config = Activator.CreateInstance(configType, nonPublic: true)!;
        Set(config, "CustomRewardMultiplier", 4);
        Set(config, "CustomRewardBlock", 12);
        Set(config, "CustomRewardMaxHp", 3);
        Set(config, "CustomRewardEnergy", 2);
        Set(config, "CustomRewardDraw", 5);
        Set(config, "CustomRewardTemporaryStrength", 6);
        Set(config, "CustomRewardTemporaryDexterity", 7);
        Set(config, "CustomRewardHeal", 8);
        Set(config, "CustomRewardGold", 90);

        object normalized = normalize.Invoke(null, [config])!;
        object settings = customSettings.Invoke(normalized, [])!;

        Assert.Equal(4, Get<int>(settings, "Multiplier"));
        Assert.Equal(12, Get<int>(settings, "Block"));
        Assert.Equal(3, Get<int>(settings, "MaxHp"));
        Assert.Equal(2, Get<int>(settings, "Energy"));
        Assert.Equal(5, Get<int>(settings, "Draw"));
        Assert.Equal(6, Get<int>(settings, "TemporaryStrength"));
        Assert.Equal(7, Get<int>(settings, "TemporaryDexterity"));
        Assert.Equal(8, Get<int>(settings, "Heal"));
        Assert.Equal(90, Get<int>(settings, "Gold"));
    }

    [Fact]
    public void ConfigCanOverrideEachAnkiEaseFixedRewardIndependently()
    {
        Type configType = typeof(AnkiSpireLinkSts2Main).Assembly.GetType(
            "AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkConfig",
            throwOnError: true)!;
        MethodInfo normalize = configType.GetMethod("Normalize", BindingFlags.NonPublic | BindingFlags.Static)!;
        MethodInfo rewardForAnkiEase = configType.GetMethod(
            "RewardForAnkiEase",
            BindingFlags.Instance | BindingFlags.Public)!;

        object config = Activator.CreateInstance(configType, nonPublic: true)!;
        Set(config, "UseCustomAnkiReviewRewards", true);
        Set(config, "CustomAnkiAgainReward", CreateRewardSettings(configType, "CustomAnkiAgainReward", 1, 1, 2, 3, 4, 5, 6, 7, 8));
        Set(config, "CustomAnkiHardReward", CreateRewardSettings(configType, "CustomAnkiHardReward", 2, 2, 3, 4, 5, 6, 7, 8, 9));
        Set(config, "CustomAnkiGoodReward", CreateRewardSettings(configType, "CustomAnkiGoodReward", 3, 3, 4, 5, 6, 7, 8, 9, 10));
        Set(config, "CustomAnkiEasyReward", CreateRewardSettings(configType, "CustomAnkiEasyReward", 4, 4, 5, 6, 7, 8, 9, 10, 11));

        object normalized = normalize.Invoke(null, [config])!;

        AssertCustomReward(rewardForAnkiEase.Invoke(normalized, [AnkiEase.Again])!, 1, 1, 2, 3, 4, 5, 6, 7, 8);
        AssertCustomReward(rewardForAnkiEase.Invoke(normalized, [AnkiEase.Hard])!, 2, 2, 3, 4, 5, 6, 7, 8, 9);
        AssertCustomReward(rewardForAnkiEase.Invoke(normalized, [AnkiEase.Good])!, 3, 3, 4, 5, 6, 7, 8, 9, 10);
        AssertCustomReward(rewardForAnkiEase.Invoke(normalized, [AnkiEase.Easy])!, 4, 4, 5, 6, 7, 8, 9, 10, 11);

        Set(config, "UseCustomAnkiReviewRewards", false);
        object normalizedDefaults = normalize.Invoke(null, [config])!;
        object defaultAgain = rewardForAnkiEase.Invoke(normalizedDefaults, [AnkiEase.Again])!;
        Assert.Equal(1, Get<int>(defaultAgain, "MaxHp"));
        Assert.Equal(0, Get<int>(defaultAgain, "Block"));
    }

    [Fact]
    public void RuntimeStatusMatrixKeepsEveryModeCombinationConsistent()
    {
        Type diagnosticsType = typeof(AnkiSpireLinkSts2Main).Assembly.GetType(
            "AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkDiagnostics",
            throwOnError: true)!;
        MethodInfo build = diagnosticsType
            .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Single(method => method.Name == "BuildSelfCheckStatus" && method.GetParameters().Length == 29);

        (bool Reward, bool Status, bool Power)[] displayPresets =
        [
            (true, true, true),
            (false, true, true),
            (false, false, false)
        ];
        (int AnkiChance, int RewardOnlyChance)[] relicChancePresets =
        [
            (0, 0),
            (8, 34),
            (100, 100)
        ];

        int checkedCombinations = 0;
        foreach (AnkiTriggerMode triggerMode in Enum.GetValues<AnkiTriggerMode>())
            foreach (RewardOnlyMode rewardOnlyMode in Enum.GetValues<RewardOnlyMode>())
                foreach (RewardDeliveryTiming deliveryTiming in Enum.GetValues<RewardDeliveryTiming>())
                    foreach (RelicRewardMode relicMode in Enum.GetValues<RelicRewardMode>())
                        foreach ((bool showRewards, bool showStatus, bool showPower) in displayPresets)
                            foreach ((int ankiRelicChance, int rewardOnlyRelicChance) in relicChancePresets)
                            {
                                ParameterInfo[] parameters = build.GetParameters();
                                string status = (string)build.Invoke(
                                    null,
                                    [
                                        true,
                                        Enum.Parse(parameters[1].ParameterType, triggerMode.ToString()),
                                        "",
                                        true,
                                        Enum.Parse(parameters[4].ParameterType, rewardOnlyMode.ToString()),
                                        Activator.CreateInstance(parameters[5].ParameterType, [2, 3, 1, 1, 2, 1, 1, 4, 10]),
                                        Enum.Parse(parameters[6].ParameterType, deliveryTiming.ToString()),
                                        8,
                                        ankiRelicChance,
                                        rewardOnlyRelicChance,
                                        Enum.Parse(parameters[10].ParameterType, relicMode.ToString()),
                                        "Vajra",
                                        "",
                                        "",
                                        "遗物 ID 校验：全部有效。",
                                        showRewards,
                                        showStatus,
                                        showPower,
                                        1800,
                                        2,
                                        true,
                                        true,
                                        1,
                                        1,
                                        "暂无",
                                        "暂无",
                                        true,
                                        "Again=最大生命+1",
                                        $"Again={ankiRelicChance}%; Hard={ankiRelicChance}%; Good={ankiRelicChance}%; Easy={ankiRelicChance}%"
                                    ])!;

                                int activeChance = triggerMode is AnkiTriggerMode.RewardOnly
                                    ? rewardOnlyRelicChance
                                    : ankiRelicChance;
                                Assert.Contains(
                                    triggerMode is AnkiTriggerMode.RewardOnly ? "当前模式：仅奖励" : "当前模式：Anki 答题",
                                    status,
                                    StringComparison.Ordinal);
                                Assert.Contains($"仅奖励玩法：{RewardOnlyPolicy.DisplayName(rewardOnlyMode)}", status, StringComparison.Ordinal);
                                Assert.Contains("牌效结算方式：回响式多次结算", status, StringComparison.Ordinal);
                                Assert.Contains(
                                    deliveryTiming is RewardDeliveryTiming.PostCombat ? "金币/遗物领取时机：战斗结束奖励界面" : "金币/遗物领取时机：战斗中立即获得",
                                    status,
                                    StringComparison.Ordinal);
                                Assert.Contains($"当前生效遗物概率：{activeChance}%", status, StringComparison.Ordinal);
                                Assert.Contains("Anki 自定义奖励：Again=最大生命+1", status, StringComparison.Ordinal);

                                if (!showRewards && !showStatus && !showPower)
                                {
                                    Assert.Contains("奖励气泡、状态提示、角色状态栏记录都已关闭", status, StringComparison.Ordinal);
                                }

                                if (relicMode is RelicRewardMode.Disabled)
                                {
                                    Assert.Contains("遗物奖励模式已关闭，自定义遗物 ID 不会触发", status, StringComparison.Ordinal);
                                }
                                else if (activeChance <= 0)
                                {
                                    Assert.Contains("当前模式遗物概率为 0%，自定义遗物 ID 不会触发", status, StringComparison.Ordinal);
                                }
                                else
                                {
                                    Assert.Contains("自定义遗物 ID 会在随机遗物奖励触发时生效", status, StringComparison.Ordinal);
                                }

                                checkedCombinations++;
                            }

        Assert.Equal(900, checkedCombinations);
    }

    private static ReviewPaceBlockReason? ExpectedBlockReason(
        int acceptedThisCombat,
        int acceptedThisTurn,
        int maxReviewsPerCombat,
        bool oncePerTurn)
    {
        int normalizedMax = Math.Max(0, maxReviewsPerCombat);
        if (normalizedMax > 0 && acceptedThisCombat >= normalizedMax)
        {
            return ReviewPaceBlockReason.CombatLimitReached;
        }

        return oncePerTurn && acceptedThisTurn >= 1 ? ReviewPaceBlockReason.TurnLimitReached : null;
    }

    private static int HealMin(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => 5,
            AnkiEase.Good => 4,
            AnkiEase.Hard => 3,
            _ => 2
        };

    private static int HealMax(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => 8,
            AnkiEase.Good => 6,
            AnkiEase.Hard => 5,
            _ => 3
        };

    private static int GoldMin(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => 12,
            AnkiEase.Good => 10,
            AnkiEase.Hard => 8,
            _ => 6
        };

    private static int GoldMax(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => 22,
            AnkiEase.Good => 18,
            AnkiEase.Hard => 14,
            _ => 10
        };

    private static int RandomInt32(Random random) =>
        random.NextInt64(int.MinValue, (long)int.MaxValue + 1) switch
        {
            long value => (int)value
        };

    private static string? RandomMaybeBlank(Random random) =>
        random.Next(5) switch
        {
            0 => null,
            1 => "",
            2 => "   ",
            _ => $" value {random.Next()} "
        };

    private static void Set(object instance, string propertyName, object? value) =>
        instance.GetType().GetProperty(propertyName)!.SetValue(instance, value);

    private static T Get<T>(object instance, string propertyName) =>
        (T)instance.GetType().GetProperty(propertyName)!.GetValue(instance)!;

    private static object CreateRewardSettings(
        Type configType,
        string propertyName,
        int multiplier,
        int block,
        int maxHp,
        int energy,
        int draw,
        int temporaryStrength,
        int temporaryDexterity,
        int heal,
        int gold)
    {
        Type settingsType = configType.GetProperty(propertyName)!.PropertyType;
        return Activator.CreateInstance(
            settingsType,
            [multiplier, block, maxHp, energy, draw, temporaryStrength, temporaryDexterity, heal, gold])!;
    }

    private static object CreateRandomRewardSettings(Type configType, string propertyName, Random random) =>
        CreateRewardSettings(
            configType,
            propertyName,
            RandomInt32(random),
            RandomInt32(random),
            RandomInt32(random),
            RandomInt32(random),
            RandomInt32(random),
            RandomInt32(random),
            RandomInt32(random),
            RandomInt32(random),
            RandomInt32(random));

    private static void AssertRewardSettingsInRange(object settings)
    {
        Assert.InRange(Get<int>(settings, "Multiplier"), 1, 5);
        Assert.InRange(Get<int>(settings, "Block"), 0, 99);
        Assert.InRange(Get<int>(settings, "MaxHp"), 0, 20);
        Assert.InRange(Get<int>(settings, "Energy"), 0, 10);
        Assert.InRange(Get<int>(settings, "Draw"), 0, 10);
        Assert.InRange(Get<int>(settings, "TemporaryStrength"), 0, 20);
        Assert.InRange(Get<int>(settings, "TemporaryDexterity"), 0, 20);
        Assert.InRange(Get<int>(settings, "Heal"), 0, 50);
        Assert.InRange(Get<int>(settings, "Gold"), 0, 999);
    }

    private static void AssertCustomReward(
        object reward,
        int multiplier,
        int block,
        int maxHp,
        int energy,
        int draw,
        int temporaryStrength,
        int temporaryDexterity,
        int heal,
        int gold)
    {
        Assert.Equal(multiplier, Get<int>(reward, "Multiplier"));
        Assert.Equal(block, Get<int>(reward, "Block"));
        Assert.Equal(maxHp, Get<int>(reward, "MaxHp"));
        Assert.Equal(energy, Get<int>(reward, "Energy"));
        Assert.Equal(draw, Get<int>(reward, "Draw"));
        Assert.Equal(temporaryStrength, Get<int>(reward, "TemporaryStrength"));
        Assert.Equal(temporaryDexterity, Get<int>(reward, "TemporaryDexterity"));
        Assert.Equal(heal, Get<int>(reward, "Heal"));
        Assert.Equal(gold, Get<int>(reward, "Gold"));
    }

    private sealed class StaticTransport(string responseJson) : IAnkiConnectTransport
    {
        public Task<string> PostAsync(string requestJson, CancellationToken cancellationToken = default) =>
            Task.FromResult(responseJson);
    }
}
