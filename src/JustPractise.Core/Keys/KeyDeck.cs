namespace JustPractise.Core.Keys;

/// <summary>
/// Der Kartenstapel des Grundton-Generators: Auf jeder Karte steht ein Grundton aus dem Quintenzirkel. Man zieht die
/// oberste Karte, bis der Stapel leer ist; dann werden alle gewählten Töne neu gemischt, und der gerade gezogene liegt
/// dabei nie oben. Innerhalb einer Runde geht es auch zurück zu den schon gezogenen Karten. Töne sind klingende Tonklassen, 0 = C bis 11 = H.
/// </summary>
public sealed class KeyDeck
{
    public KeyDeck(IEnumerable<int> selected, int? current, IEnumerable<int> deck, IEnumerable<int>? drawn = null)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(deck);
        var chosen = selected.Select(PitchClass).ToHashSet();
        Selected = chosen.Count == 0 ? Circle : [.. Circle.Where(chosen.Contains)];
        Current = current is { } key ? PitchClass(key) : null;
        Deck = [.. deck.Select(PitchClass).Distinct().Where(key => key != Current && Selected.Contains(key))];
        Drawn = [.. (drawn ?? []).Select(PitchClass).Distinct().Where(key => key != Current && Selected.Contains(key) && !Deck.Contains(key))];
    }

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

    /// <summary>Die offen liegende Karte; <c>null</c>, bevor man zum allerersten Mal zieht.</summary>
    public int? Current { get; }

    /// <summary>Der restliche Stapel, von oben nach unten.</summary>
    public IReadOnlyList<int> Deck { get; }

    /// <summary>Die Karten dieser Runde, die vor der offenen lagen, die älteste zuerst.</summary>
    public IReadOnlyList<int> Drawn { get; }

    /// <summary>In dieser Runde lag schon eine andere Karte offen.</summary>
    public bool CanGoBack => Drawn.Count > 0;

    /// <summary>Wie viele Karten im Spiel sind: alle gewählten.</summary>
    public int Total => Selected.Count;

    /// <summary>Die wievielte Karte offen liegt, z. B. 3 bei „3 / 8“; 0, solange noch keine gezogen ist.</summary>
    public int Position => Current is null ? 0 : Math.Clamp(Total - Deck.Count, 1, Total);

    /// <summary>Zieht die oberste Karte; ist der Stapel leer, werden vorher alle gewählten Töne gemischt.</summary>
    public KeyDeck Draw(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        if (Deck.Count == 0)
        {
            var shuffled = Shuffle(Selected, random, Current);
            return new KeyDeck(Selected, shuffled[0], shuffled.Skip(1));
        }

        return new KeyDeck(Selected, Deck[0], Deck.Skip(1), Current is { } current ? [.. Drawn, current] : Drawn);
    }

    /// <summary>Zurück zur vorigen Karte dieser Runde; die offene liegt dann wieder oben auf dem Stapel.</summary>
    public KeyDeck Back() =>
        CanGoBack ? new KeyDeck(Selected, Drawn[^1], Current is { } current ? [current, .. Deck] : Deck, Drawn.SkipLast(1)) : this;

    /// <summary>
    /// Wählt andere Töne: Abgewählte verlassen den Stapel, neu gewählte werden in den restlichen Stapel gemischt. Die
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

        var deck = Deck.Where(chosen.Contains).ToList();
        foreach (var key in Circle.Where(key => chosen.Contains(key) && !Selected.Contains(key) && key != Current))
        {
            deck.Insert(random.Next(deck.Count + 1), key);
        }

        return new KeyDeck(chosen, Current, deck, Drawn);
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
