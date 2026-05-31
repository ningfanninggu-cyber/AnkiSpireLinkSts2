namespace AnkiSpireLinkSts2.Core.Anki;

public sealed class NoOpApplicationController : IExternalApplicationController
{
    public bool SwitchesFocus => false;

    public Task FocusAnkiAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task FocusGameAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
