namespace JustPractise.Audio.Midi;

/// <summary>
/// Macht aus den Kanalnachrichten eines Geräts Noten: Note-on mit Anschlagstärke 0 ist Note-off, Pedal, Controller und
/// alles andere wird übergangen. Rohe Bytes liest <see cref="Feed(byte)"/> mit Running Status; System-Realtime (Clock,
/// Active Sensing) darf mitten in einer Nachricht stehen. Merkt sich die gehaltenen Tasten: Zieht man das Gerät ab,
/// gibt <see cref="ReleaseAll"/> sie frei, denn ihr Note-off kommt nie mehr.
/// </summary>
/// <remarks>Gehört zu genau einem Gerät und wird nur von dessen Empfangs-Thread benutzt. Legt keinen Speicher an.</remarks>
public sealed class MidiParser(Action<MidiNote> note)
{
    private readonly bool[] _held = new bool[128];
    private byte _status;
    private byte _first;
    private bool _haveFirst;

    public void Feed(byte value)
    {
        if (value >= 0xF8)
        {
            return; // System-Realtime
        }

        if (value >= 0x80)
        {
            // Statusbyte; System Common (0xF0 bis 0xF7, auch SysEx) beendet den Running Status.
            _status = value < 0xF0 ? value : (byte)0;
            _haveFirst = false;
            return;
        }

        if (_status == 0)
        {
            return; // Daten von SysEx oder ohne Status
        }

        var length = (_status & 0xF0) is 0xC0 or 0xD0 ? 1 : 2;
        if (length == 2 && !_haveFirst)
        {
            _first = value;
            _haveFirst = true;
            return;
        }

        _haveFirst = false; // der Status bleibt: Running Status
        Message(_status, length == 2 ? _first : value, length == 2 ? value : (byte)0);
    }

    /// <summary>Eine ganze Kanalnachricht, wie sie ALSA und WinMM schon zerlegt liefern.</summary>
    public void Message(byte status, byte data1, byte data2)
    {
        var key = data1 & 0x7F;
        switch (status & 0xF0)
        {
            case 0x90 when data2 > 0:
                _held[key] = true;
                note(new MidiNote(key, data2, On: true));
                break;
            case 0x90 or 0x80:
                _held[key] = false;
                note(new MidiNote(key, 0, On: false));
                break;
            default:
                break; // Pedal (Controller 64), andere Controller, Pitch Bend, Aftertouch ...
        }
    }

    /// <summary>Das Gerät ist weg: Alle gehaltenen Tasten gelten als losgelassen.</summary>
    public void ReleaseAll()
    {
        for (var key = 0; key < _held.Length; key++)
        {
            if (_held[key])
            {
                _held[key] = false;
                note(new MidiNote(key, 0, On: false));
            }
        }

        _status = 0;
        _haveFirst = false;
    }
}
