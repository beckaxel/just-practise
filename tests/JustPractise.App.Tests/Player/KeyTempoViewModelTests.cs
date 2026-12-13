using System.Globalization;
using JustPractise.App.Localization;
using JustPractise.App.Player;
using JustPractise.Core.Analysis;
using JustPractise.Core.Pieces;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Player;

public sealed class KeyTempoViewModelTests : IAsyncDisposable
{
    private static readonly PieceAnalysis Detected = new(new PieceKey(7, false), new PieceKey(4, true), 132, 20);

    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;
    private readonly KeyTempoViewModel _viewModel;
    private FileSettings _saved = FileSettings.Default;

    public KeyTempoViewModelTests()
    {
        _settings = new DataFileKeeper<AppSettings>(new AppDataLocation(_directory.Path).Settings());
        _translator = new Translator(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("de-DE"));
        _viewModel = new KeyTempoViewModel(_translator, _settings, TimeProvider.System);
    }

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        _directory.Dispose();
    }

    private void Show(string fileName = "Blues.mp3", PieceAnalysis? detected = null) =>
        _viewModel.Show(NameHints.Read(fileName), _saved, detected, change => _saved = change(_saved));

    [Fact]
    public void ShowsWhatIsDetectedPaler()
    {
        Show();
        Assert.Equal("Tonart –", _viewModel.KeyText);
        Assert.Equal("Tempo –", _viewModel.BpmText);

        _viewModel.ShowDetected(Detected);

        Assert.Equal("G-Dur", _viewModel.KeyText);
        Assert.Equal("132 BPM", _viewModel.BpmText);
        Assert.Equal("+20 Cent", _viewModel.CentsText);
        Assert.True(_viewModel.IsKeyPale);
        Assert.True(_viewModel.IsBpmPale);
        Assert.True(_saved.IsDefault);
    }

    [Fact]
    public void TheNameWinsOverTheDetection()
    {
        Show("Blues in Eb 100bpm.mp3", Detected);

        Assert.Equal("E♭-Dur", _viewModel.KeyText);
        Assert.Equal("100 BPM", _viewModel.BpmText);
        Assert.False(_viewModel.IsKeyPale);
        Assert.False(_viewModel.IsBpmPale);
    }

    [Fact]
    public void ASmallDeviationInTuningIsNotShown()
    {
        Show(detected: Detected with { Cents = -9 });
        Assert.False(_viewModel.HasCents);

        Show(detected: Detected with { Cents = -10 });
        Assert.Equal("−10 Cent", _viewModel.CentsText);
    }

    [Fact]
    public void TheSecondKeyIsTwoTapsAway()
    {
        Show(detected: Detected);

        _viewModel.ToggleKeyCommand.Execute(null);
        Assert.True(_viewModel.IsKeyOpen);
        Assert.Equal("e-Moll", Assert.Single(_viewModel.Suggestions).Label);
        _viewModel.UseKeyCommand.Execute(_viewModel.Suggestions[0]);

        Assert.False(_viewModel.IsOpen);
        Assert.Equal("e-Moll", _viewModel.KeyText);
        Assert.False(_viewModel.IsKeyPale);
        Assert.Equal("Em", _saved.Key);
        Assert.Equal("G-Dur", Assert.Single(_viewModel.Suggestions).Label);

        _viewModel.ResetKeyCommand.Execute(null);
        Assert.Equal("G-Dur", _viewModel.KeyText);
        Assert.True(_saved.IsDefault);
    }

    [Fact]
    public void OffersAll24KeysWithTheCurrentOneSelected()
    {
        Show(detected: Detected);

        Assert.Equal(24, _viewModel.MajorKeys.Concat(_viewModel.MinorKeys).Select(choice => choice.Key).Distinct().Count());
        Assert.Equal("G-Dur", Assert.Single(_viewModel.MajorKeys.Concat(_viewModel.MinorKeys), choice => choice.IsSelected).Label);
        Assert.Equal("e-Moll", _viewModel.MinorKeys[1].Label); // unter G-Dur
    }

    [Fact]
    public void HalvesAndDoublesWithinTheLimits()
    {
        Show(detected: Detected);

        _viewModel.DoubleCommand.Execute(null);
        Assert.Equal(264, _saved.Bpm);
        Assert.False(_viewModel.HasDouble); // 528 wäre zu schnell

        _viewModel.HalveCommand.Execute(null);
        _viewModel.HalveCommand.Execute(null);
        _viewModel.HalveCommand.Execute(null);
        Assert.Equal(33, _saved.Bpm);
        Assert.False(_viewModel.HasHalf);
    }

    [Fact]
    public void EntersATempoWhenNoneIsDetected()
    {
        Show(detected: Detected with { Bpm = null });
        Assert.Equal("Tempo –", _viewModel.BpmText);
        Assert.False(_viewModel.HasHalf);

        _viewModel.BpmInput = null;
        Assert.Null(_saved.Bpm);
        _viewModel.BpmInput = 88;
        _viewModel.FasterCommand.Execute(null);

        Assert.Equal(89, _saved.Bpm);
        _viewModel.ResetBpmCommand.Execute(null);
        Assert.Null(_viewModel.Bpm);
    }

    [Fact]
    public void ShowsTheKeyAlsoAsATransposingInstrumentReadsIt()
    {
        Show(detected: Detected with { Key = new PieceKey(5, false) });

        _settings.Update(settings => settings with { Tuner = settings.Tuner.WithTransposeSemitones(9) });
        _viewModel.OnTranspositionChanged();
        Assert.Equal("klingt F-Dur · für dich D-Dur", _viewModel.KeyText);

        _translator.SetLanguage("en");
        Assert.Equal("sounds in F major · for you D major", _viewModel.KeyText);
    }

    [Fact]
    public void OpensNothingWithoutAPiece()
    {
        _viewModel.ToggleKeyCommand.Execute(null);
        Assert.False(_viewModel.IsOpen);

        Show(detected: Detected);
        _viewModel.ToggleBpmCommand.Execute(null);
        _viewModel.Reset();
        Assert.False(_viewModel.IsOpen);
        Assert.Null(_viewModel.Key);
    }
}
