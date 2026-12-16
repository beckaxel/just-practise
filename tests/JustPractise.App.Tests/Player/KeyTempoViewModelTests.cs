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

    private CircleKey Field(PieceKey key) => _viewModel.Circle.Single(field => field.Key == key);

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
        Assert.False(_viewModel.Transpose.HasDeviation);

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

        Assert.Equal(24, _viewModel.Circle.Select(field => field.Key).Distinct().Count());
        Assert.Equal("G-Dur", Assert.Single(_viewModel.Circle, field => field.IsSelected).Name);
        Assert.Equal(["G-Dur", "e-Moll"], _viewModel.Circle.Where(field => field.Position == 1).Select(field => field.Name)); // nebeneinander
        Assert.Equal(
            ["", "1♯", "2♯", "3♯", "4♯", "5♯", "6♯", "5♭", "4♭", "3♭", "2♭", "1♭"],
            _viewModel.Circle.Where(field => !field.IsMinor).Select(field => field.Signature));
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
        _viewModel.OnTunerChanged();
        Assert.Equal("D-Dur · klingend F-Dur", _viewModel.KeyText);

        _translator.SetLanguage("en");
        Assert.Equal("D major · sounding F major", _viewModel.KeyText);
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

    [Fact]
    public void TransposesAndShowsTheNewKey()
    {
        Show(detected: Detected);
        _viewModel.ToggleKeyCommand.Execute(null);
        _viewModel.ChooseKeyCommand.Execute(Field(new PieceKey(10, false)));

        Assert.Equal("B-Dur", _viewModel.KeyText);
        Assert.Equal("G-Dur", Assert.Single(_viewModel.Circle, field => field.IsOriginal).Name);
        Assert.Equal(3, _viewModel.Transpose.Pitch);
        Assert.Equal(3, _saved.Transpose);
        Assert.Null(_saved.Key);

        _viewModel.UseOriginalCommand.Execute(null);

        Assert.Equal("G-Dur", _viewModel.KeyText);
        Assert.True(_saved.IsDefault);
    }

    [Theory]
    [InlineData(10, 3)] // B♭
    [InlineData(4, -3)] // E
    [InlineData(1, -6)] // D♭, gleich weit in beide Richtungen
    [InlineData(7, 0)]
    public void TransposesToAKeyOnTheShortestWay(int root, int semitones)
    {
        Show(detected: Detected);
        _viewModel.ToggleKeyCommand.Execute(null);
        Assert.True(_viewModel.IsChoosingTarget);

        Assert.All(_viewModel.Circle, field => Assert.Equal(!field.IsMinor, field.IsAvailable)); // ein Stück in Dur bleibt in Dur
        _viewModel.ChooseKeyCommand.Execute(Field(new PieceKey(root, false)));

        Assert.Equal(semitones, _viewModel.Transpose.Semitones);
        Assert.Equal(root, _viewModel.Circle.Single(field => field.IsSelected).Key.Root);
        Assert.False(_viewModel.IsOpen);
    }

    [Fact]
    public void WithoutAKeyTheChoiceStartsWithCorrecting()
    {
        Show();
        _viewModel.ToggleKeyCommand.Execute(null);

        Assert.True(_viewModel.IsCorrectingKey);
        Assert.All(_viewModel.Circle, field => Assert.True(field.IsAvailable));
        Assert.Equal("–", _viewModel.CenterText);

        _viewModel.ChooseKeyCommand.Execute(Field(new PieceKey(9, true)));
        Assert.Equal(("a-Moll", "Am"), (_viewModel.KeyText, _saved.Key));
    }

    [Fact]
    public void FineTuningEvensOutTheDeviation()
    {
        Show(detected: Detected);
        _viewModel.Transpose.TransposeTo(7, 8);
        _viewModel.Transpose.ToggleFineTuneCommand.Execute(null);

        Assert.Equal(0.8, _viewModel.Transpose.Pitch, 6);
        Assert.True(_saved.FineTune);

        _viewModel.Transpose.ToggleFineTuneCommand.Execute(null);

        Assert.Equal(1, _viewModel.Transpose.Pitch);
        Assert.Null(_saved.FineTune);
    }

    [Fact]
    public void FineTuningFollowsTheConcertPitchOfTheTuner()
    {
        Show(detected: Detected); // +20 Cent über 440 Hz
        _settings.Update(settings => settings with { Tuner = settings.Tuner.WithReferenceHz(445) }); // 445 Hz liegen 19,6 Cent höher
        _viewModel.OnTunerChanged();

        Assert.False(_viewModel.Transpose.HasDeviation);

        _settings.Update(settings => settings with { Tuner = settings.Tuner.WithReferenceHz(415) }); // 101,3 Cent tiefer
        _viewModel.OnTunerChanged();

        Assert.Equal(21.3, _viewModel.Transpose.DeviationCents, 1); // zum nächsten Halbton, nicht 121
    }

    [Fact]
    public void ATransposingInstrumentReadsTheTransposedKey()
    {
        Show(detected: Detected);
        _settings.Update(settings => settings with { Tuner = settings.Tuner with { TransposeSemitones = 9 } });
        _viewModel.OnTunerChanged();
        _viewModel.ToggleKeyCommand.Execute(null);
        Assert.Equal(("E-Dur", "klingend G-Dur"), (_viewModel.CenterText, _viewModel.CenterHint));

        _viewModel.ChooseKeyCommand.Execute(Field(new PieceKey(2, false))); // gewählt wird, was man liest

        Assert.Equal("D-Dur · klingend F-Dur", _viewModel.KeyText);
        Assert.Equal(-2, _saved.Transpose);

        _viewModel.CorrectKeyCommand.Execute(null);
        Assert.Equal(("G-Dur", "klingend"), (_viewModel.CenterText, _viewModel.CenterHint)); // korrigiert wird die Aufnahme
    }
}
