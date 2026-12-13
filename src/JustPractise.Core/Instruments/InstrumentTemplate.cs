namespace JustPractise.Core.Instruments;

/// <summary>Wonach die Vorlagen in der Auswahl gruppiert sind, in dieser Reihenfolge.</summary>
public enum InstrumentGroup
{
    Woodwinds,
    Brass,
    Strings,
    Plucked,
    Keys,
    Percussion,
    Voices,
}

/// <summary>Instrumente derselben Bauart in verschiedenen Lagen; in der Auswahl stehen sie zusammen.</summary>
public enum InstrumentFamily
{
    Flutes,
    Recorders,
    Clarinets,
    Oboes,
    Bassoons,
    Saxophones,
    Trumpets,
    SaxHorns,
    Trombones,
    Violins,
    Viols,
    Guitars,
    Mallets,
    VoiceTypes,
}

/// <summary>
/// Eine Vorlage für ein Instrument. Der Tonumfang steht so, wie er in den Noten des Instruments steht (MIDI-Nummern,
/// 60 = C4), und ist der übliche, nicht der äußerste; man passt ihn am eigenen Instrument an.
/// </summary>
/// <param name="Id">steht in den Einstellungen und im Schlüssel des übersetzten Namens, ändert sich also nie</param>
/// <param name="Family"><c>null</c>, wenn es für sich steht</param>
/// <param name="TransposeSemitones">Halbtöne, die der notierte Ton über dem klingenden liegt (ohne Oktaven)</param>
/// <param name="IsPitched">Spielt Tonhöhen; ein Schlagzeug hat weder Stimmung noch Tonumfang.</param>
public sealed record InstrumentTemplate(
    string Id, InstrumentGroup Group, InstrumentFamily? Family, int TransposeSemitones, int Lowest, int Highest, bool IsPitched = true)
{
    private const int InC = 0;
    private const int InCFlat = 1;
    private const int InBFlat = 2;
    private const int InA = 3;
    private const int InG = 5;
    private const int InF = 7;
    private const int InEFlat = 9;

    /// <summary>Alle Vorlagen, innerhalb einer Familie von hoch nach tief.</summary>
    public static IReadOnlyList<InstrumentTemplate> All { get; } =
    [
        new("piccolo", InstrumentGroup.Woodwinds, InstrumentFamily.Flutes, InC, 62, 96),
        new("flute", InstrumentGroup.Woodwinds, InstrumentFamily.Flutes, InC, 60, 96),
        new("marchingFlute", InstrumentGroup.Woodwinds, InstrumentFamily.Flutes, InCFlat, 62, 93),
        new("altoFlute", InstrumentGroup.Woodwinds, InstrumentFamily.Flutes, InG, 60, 91),
        new("bassFlute", InstrumentGroup.Woodwinds, InstrumentFamily.Flutes, InC, 60, 91),
        new("sopraninoRecorder", InstrumentGroup.Woodwinds, InstrumentFamily.Recorders, InC, 65, 91),
        new("sopranoRecorder", InstrumentGroup.Woodwinds, InstrumentFamily.Recorders, InC, 60, 86),
        new("altoRecorder", InstrumentGroup.Woodwinds, InstrumentFamily.Recorders, InC, 65, 91),
        new("tenorRecorder", InstrumentGroup.Woodwinds, InstrumentFamily.Recorders, InC, 60, 86),
        new("bassRecorder", InstrumentGroup.Woodwinds, InstrumentFamily.Recorders, InC, 53, 79),
        new("eFlatClarinet", InstrumentGroup.Woodwinds, InstrumentFamily.Clarinets, InEFlat, 52, 91),
        new("clarinet", InstrumentGroup.Woodwinds, InstrumentFamily.Clarinets, InBFlat, 52, 91),
        new("aClarinet", InstrumentGroup.Woodwinds, InstrumentFamily.Clarinets, InA, 52, 91),
        new("bassetHorn", InstrumentGroup.Woodwinds, InstrumentFamily.Clarinets, InF, 48, 84),
        new("altoClarinet", InstrumentGroup.Woodwinds, InstrumentFamily.Clarinets, InEFlat, 51, 84),
        new("bassClarinet", InstrumentGroup.Woodwinds, InstrumentFamily.Clarinets, InBFlat, 51, 84),
        new("oboe", InstrumentGroup.Woodwinds, InstrumentFamily.Oboes, InC, 58, 89),
        new("oboeDamore", InstrumentGroup.Woodwinds, InstrumentFamily.Oboes, InA, 59, 86),
        new("englishHorn", InstrumentGroup.Woodwinds, InstrumentFamily.Oboes, InF, 59, 84),
        new("bassoon", InstrumentGroup.Woodwinds, InstrumentFamily.Bassoons, InC, 34, 72),
        new("contrabassoon", InstrumentGroup.Woodwinds, InstrumentFamily.Bassoons, InC, 34, 65),
        new("sopraninoSax", InstrumentGroup.Woodwinds, InstrumentFamily.Saxophones, InEFlat, 58, 89),
        new("sopranoSax", InstrumentGroup.Woodwinds, InstrumentFamily.Saxophones, InBFlat, 58, 89),
        new("altoSax", InstrumentGroup.Woodwinds, InstrumentFamily.Saxophones, InEFlat, 58, 89),
        new("tenorSax", InstrumentGroup.Woodwinds, InstrumentFamily.Saxophones, InBFlat, 58, 89),
        new("baritoneSax", InstrumentGroup.Woodwinds, InstrumentFamily.Saxophones, InEFlat, 57, 89),
        new("bassSax", InstrumentGroup.Woodwinds, InstrumentFamily.Saxophones, InBFlat, 58, 89),
        new("panFlute", InstrumentGroup.Woodwinds, null, InC, 67, 91),
        new("tinWhistle", InstrumentGroup.Woodwinds, null, InC, 62, 86),
        new("piccoloTrumpet", InstrumentGroup.Brass, InstrumentFamily.Trumpets, InBFlat, 54, 79),
        new("cTrumpet", InstrumentGroup.Brass, InstrumentFamily.Trumpets, InC, 54, 84),
        new("trumpet", InstrumentGroup.Brass, InstrumentFamily.Trumpets, InBFlat, 54, 84),
        new("cornet", InstrumentGroup.Brass, InstrumentFamily.Trumpets, InBFlat, 54, 82),
        new("flugelhorn", InstrumentGroup.Brass, InstrumentFamily.SaxHorns, InBFlat, 54, 82),
        new("tenorHornEFlat", InstrumentGroup.Brass, InstrumentFamily.SaxHorns, InEFlat, 54, 82),
        new("tenorHorn", InstrumentGroup.Brass, InstrumentFamily.SaxHorns, InBFlat, 54, 82),
        new("baritoneHorn", InstrumentGroup.Brass, InstrumentFamily.SaxHorns, InBFlat, 54, 82),
        new("euphonium", InstrumentGroup.Brass, InstrumentFamily.SaxHorns, InC, 40, 70),
        new("altoTrombone", InstrumentGroup.Brass, InstrumentFamily.Trombones, InC, 45, 75),
        new("trombone", InstrumentGroup.Brass, InstrumentFamily.Trombones, InC, 40, 70),
        new("bassTrombone", InstrumentGroup.Brass, InstrumentFamily.Trombones, InC, 34, 67),
        new("horn", InstrumentGroup.Brass, null, InF, 48, 84),
        new("sousaphone", InstrumentGroup.Brass, null, InC, 28, 65),
        new("tuba", InstrumentGroup.Brass, null, InC, 28, 65),
        new("violin", InstrumentGroup.Strings, InstrumentFamily.Violins, InC, 55, 100),
        new("viola", InstrumentGroup.Strings, InstrumentFamily.Violins, InC, 48, 88),
        new("cello", InstrumentGroup.Strings, InstrumentFamily.Violins, InC, 36, 81),
        new("doubleBass", InstrumentGroup.Strings, InstrumentFamily.Violins, InC, 40, 67),
        new("trebleViol", InstrumentGroup.Strings, InstrumentFamily.Viols, InC, 50, 86),
        new("tenorViol", InstrumentGroup.Strings, InstrumentFamily.Viols, InC, 43, 79),
        new("bassViol", InstrumentGroup.Strings, InstrumentFamily.Viols, InC, 38, 74),
        new("guitar", InstrumentGroup.Plucked, InstrumentFamily.Guitars, InC, 52, 88),
        new("electricGuitar", InstrumentGroup.Plucked, InstrumentFamily.Guitars, InC, 52, 88),
        new("bassGuitar", InstrumentGroup.Plucked, InstrumentFamily.Guitars, InC, 40, 75),
        new("banjo", InstrumentGroup.Plucked, null, InC, 62, 96),
        new("harp", InstrumentGroup.Plucked, null, InC, 24, 103),
        new("lute", InstrumentGroup.Plucked, null, InC, 43, 79),
        new("mandolin", InstrumentGroup.Plucked, null, InC, 55, 93),
        new("ukulele", InstrumentGroup.Plucked, null, InC, 60, 81),
        new("accordion", InstrumentGroup.Keys, null, InC, 53, 93),
        new("celesta", InstrumentGroup.Keys, null, InC, 48, 89),
        new("harpsichord", InstrumentGroup.Keys, null, InC, 29, 89),
        new("keyboard", InstrumentGroup.Keys, null, InC, 36, 96),
        new("piano", InstrumentGroup.Keys, null, InC, 21, 108),
        new("organ", InstrumentGroup.Keys, null, InC, 36, 96),
        new("glockenspiel", InstrumentGroup.Percussion, InstrumentFamily.Mallets, InC, 55, 84),
        new("marimba", InstrumentGroup.Percussion, InstrumentFamily.Mallets, InC, 36, 96),
        new("vibraphone", InstrumentGroup.Percussion, InstrumentFamily.Mallets, InC, 53, 89),
        new("xylophone", InstrumentGroup.Percussion, InstrumentFamily.Mallets, InC, 53, 96),
        new("timpani", InstrumentGroup.Percussion, null, InC, 38, 60),
        new("tubularBells", InstrumentGroup.Percussion, null, InC, 60, 77),
        new("drums", InstrumentGroup.Percussion, null, InC, Instrument.MinNote, Instrument.MaxNote, IsPitched: false),
        new("steelpan", InstrumentGroup.Percussion, null, InC, 60, 88),
        new("soprano", InstrumentGroup.Voices, InstrumentFamily.VoiceTypes, InC, 60, 81),
        new("mezzoSoprano", InstrumentGroup.Voices, InstrumentFamily.VoiceTypes, InC, 57, 79),
        new("alto", InstrumentGroup.Voices, InstrumentFamily.VoiceTypes, InC, 55, 76),
        new("tenor", InstrumentGroup.Voices, InstrumentFamily.VoiceTypes, InC, 48, 69),
        new("baritone", InstrumentGroup.Voices, InstrumentFamily.VoiceTypes, InC, 43, 67),
        new("bass", InstrumentGroup.Voices, InstrumentFamily.VoiceTypes, InC, 40, 64),
    ];
}
