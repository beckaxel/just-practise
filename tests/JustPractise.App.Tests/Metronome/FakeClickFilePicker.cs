using JustPractise.App.Metronome;

namespace JustPractise.App.Tests.Metronome;

/// <summary>Ein Dateidialog ohne Fenster: Er liefert, was der Test vorgibt.</summary>
internal sealed class FakeClickFilePicker : IClickFilePicker
{
    public string? Next { get; set; }

    public Task<string?> PickAsync() => Task.FromResult(Next);
}
