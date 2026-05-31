namespace AnkiSpireLinkSts2.Core.Anki;

public interface IExternalApplicationController
{
    bool SwitchesFocus { get; }

    Task FocusAnkiAsync(CancellationToken cancellationToken = default);

    Task FocusGameAsync(CancellationToken cancellationToken = default);
}
