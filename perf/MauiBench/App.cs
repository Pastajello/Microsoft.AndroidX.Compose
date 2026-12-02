namespace MauiBench;

/// <summary>One window showing the scenario page named by the launch intent.</summary>
public sealed class App : Application
{
    /// <inheritdoc/>
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(Scenario.CreatePage(Scenario.Name));
}
