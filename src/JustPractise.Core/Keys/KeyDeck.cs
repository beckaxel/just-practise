namespace JustPractise.Core.Keys;

/// <summary>
/// Der Kartenstapel des Grundton-Generators: Auf jeder Karte steht ein Grundton aus dem Quintenzirkel. Man zieht die
/// oberste Karte, bis der Stapel leer ist; dann werden alle gewählten Töne neu gemischt, und der gerade gezogene liegt
/// dabei nie oben. Der neue Stapel liegt erst verdeckt da, so merkt man, dass eine Runde zu Ende ist. Zurück geht es zu
/// den schon gezogenen Karten dieser und der vorherigen Runde und von dort in derselben Reihenfolge wieder nach vorn.
/// Töne sind klingende Tonklassen, 0 = C bis 11 = H.
/// </summary>
public sealed class KeyDeck
{
    public KeyDeck(
        IEnumerable<int> selected,
        int? current,
        IEnumerable<int> deck,
        IEnumerable<int>? drawn = null,
        IEnumerable<int>? previous = null,
        IEnumerable<int>? upcoming = null)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(deck);
        var chosen = selected.Select(PitchClass).ToHashSet();
        Selected = chosen.Count == 0 ? Circle : [.. Circle.Where(chosen.Contains)];
        Current = current is { } key ? PitchClass(key) : null;
        Deck = [.. deck.Select(PitchClass).Distinct().Where(key => key != Current && Selected.Contains(key))];
        Drawn = [.. (drawn ?? []).Select(PitchClass).Distinct().Where(key => key != Current && Selected.Contains(key) && !Deck.Contains(key))];
        Upcoming = Cards(upcoming);
        Previous = IsInPreviousRound ? [] : Cards(previous);
    }

    private List<int> Cards(IEnumerable<int>? keys) => [.. (keys ?? []).Select(PitchClass).Distinct().Where(Selected.Contains)];

    /// <summary>Die zwölf Töne im Quintenzirkel: C, G, D, A, E, H, F♯, D♭, A♭, E♭, B, F.</summary>
    public static IReadOnlyList<int> Circle { get; } = [0, 7, 2, 9, 4, 11, 6, 1, 8, 3, 10, 5];

    /// <summary>Schnellwahl „bis 1 Vorzeichen“: C, G, F.</summary>
    public static IReadOnlyList<int> UpToOneAccidental { get; } = [0, 7, 5];

    /// <summary>Schnellwahl „bis 3 Vorzeichen“: C, G, D, A, E♭, B, F.</summary>
    public static IReadOnlyList<int> UpToThreeAccidentals { get; } = [0, 7, 2, 9, 3, 10, 5];

    /// <summary>Alle zwölf, noch nichts gezogen.</summary>
    public static KeyDeck Fresh { get; } = new([], null, []);

    /// <summary>Die gewählten Töne in der Reihenfolge des Quintenzirkels, mindestens einer.</summary>
    public IReadOnlyList<int> Selected { get; }

    /// <summary>Die offen liegende Karte; <c>null</c>, solange der Stapel verdeckt ist: ganz am Anfang und nach jedem Mischen.</summary>
    public int? Current { get; }

    /// <summary>Der restliche Stapel, von oben nach unten.</summary>
    public IReadOnlyList<int> Deck { get; }

    /// <summary>Die Karten dieser Runde, die vor der offenen lagen, die älteste zuerst.</summary>
    public IReadOnlyList<int> Drawn { get; }

    /// <summary>Alle Karten der vorherigen Runde, die älteste zuerst; weiter zurück geht es nicht.</summary>
    public IReadOnlyList<int> Previous { get; }

    /// <summary>Beim Zurückblättern in der vorherigen Runde: die Karten der laufenden, in ihrer Reihenfolge. Sonst leer.</summary>
    public IReadOnlyList<int> Upcoming { get; }

    /// <summary>Die offene Karte gehört zur vorherigen Runde; die laufende wartet in <see cref="Upcoming"/>.</summary>
    public bool IsInPreviousRound => Upcoming.Count > 0;

    /// <summary>Der Stapel ist neu gemischt und noch verdeckt; beim allerersten Stapel nicht, davor gab es keinen.</summary>
    public bool IsFreshlyShuffled => Current is null && Previous.Count > 0;

    /// <summary>In dieser oder der vorherigen Runde lag schon eine andere Karte offen.</summary>
    public bool CanGoBack => Drawn.Count > 0 || Previous.Count > 0;

    /// <summary>Wie viele Karten im Spiel sind: alle gewählten, in der vorherigen Runde die, die es damals gab.</summary>
    public int Total => IsInPreviousRound ? Drawn.Count + 1 + Deck.Count : Selected.Count;

    /// <summary>Die wievielte Karte offen liegt, z. B. 3 bei „3 / 8“; 0, solange noch keine gezogen ist.</summary>
    public int Position => Current is null ? 0 : Math.Clamp(Total - Deck.Count, 1, Total);

    /// <summary>
    /// Zieht die oberste Karte. Nach der letzten liegt der nächste Stapel verdeckt da: neu gemischt oder, aus der vorherigen
    /// Runde, der laufende, wie er war.
    /// </summary>
    public KeyDeck Draw(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        if (Deck.Count == 0)
        {
            var next = IsInPreviousRound ? Upcoming : Shuffle(Selected, random, Current);
            return Current is null
                ? new KeyDeck(Selected, next[0], next.Skip(1)) // der allererste Stapel lag schon verdeckt da
                : new KeyDeck(Selected, null, next, previous: WithCurrent());
        }

        return new KeyDeck(Selected, Deck[0], Deck.Skip(1), WithCurrent(), Previous, Upcoming);
    }

    private IReadOnlyList<int> WithCurrent() => Current is { } current ? [.. Drawn, current] : Drawn;

    /// <summary>
    /// Zurück zur vorigen Karte; die offene liegt dann wieder oben auf dem Stapel. Von der ersten Karte einer Runde geht es
    /// über den verdeckten Stapel zur letzten der vorherigen.
    /// </summary>
    public KeyDeck Back()
    {
        if (!CanGoBack)
        {
            return this;
        }

        IReadOnlyList<int> rest = Current is { } current ? [current, .. Deck] : Deck;
        if (Drawn.Count > 0)
        {
            return new KeyDeck(Selected, Drawn[^1], rest, Drawn.SkipLast(1), Previous, Upcoming);
        }

        return Current is null
            ? new KeyDeck(Selected, Previous[^1], [], Previous.SkipLast(1), upcoming: rest)
            : new KeyDeck(Selected, null, rest, previous: Previous);
    }

    /// <summary>
    /// Wählt andere Töne: Abgewählte verlassen den Stapel, neu gewählte werden in den restlichen Stapel der laufenden Runde gemischt. Die
    /// offene Karte bleibt liegen, bis man die nächste zieht. Ohne Ton bleibt alles, wie es ist.
    /// </summary>
    public KeyDeck WithSelection(IEnumerable<int> keys, Random random)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(random);
        var chosen = keys.Select(PitchClass).ToHashSet();
        if (chosen.Count == 0)
        {
            return this;
        }

        if (Current is null && Deck.Count == 0)
        {
            return new KeyDeck(chosen, null, []); // noch nie gemischt, das geschieht beim ersten Ziehen mit allen gewählten
        }

        var deck = Deck.Where(chosen.Contains).ToList();
        var upcoming = Upcoming.Where(chosen.Contains).ToList();
        var running = IsInPreviousRound ? upcoming : deck;
        foreach (var key in Circle.Where(key => chosen.Contains(key) && !Selected.Contains(key) && (IsInPreviousRound || key != Current)))
        {
            running.Insert(random.Next(running.Count + 1), key);
        }

        return new KeyDeck(chosen, Current, deck, Drawn, Previous, upcoming);
    }

    private static List<int> Shuffle(IReadOnlyList<int> keys, Random random, int? notOnTop)
    {
        var deck = keys.ToList();
        for (var i = deck.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }

        if (deck.Count > 1 && deck[0] == notOnTop)
        {
            var j = random.Next(1, deck.Count);
            (deck[0], deck[j]) = (deck[j], deck[0]);
        }

        return deck;
    }

    private static int PitchClass(int key) => ((key % 12) + 12) % 12;
}
