namespace AnkiSpireLinkSts2.Core.Rewards;

public sealed record ReviewReward(
    int Multiplier,
    int Block,
    int MaxHp,
    int Energy,
    int Draw,
    int TemporaryStrength,
    int TemporaryDexterity,
    string FallbackMessage,
    int Heal = 0,
    int Gold = 0);
