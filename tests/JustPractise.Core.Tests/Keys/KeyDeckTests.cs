using JustPractise.Core.Keys;

namespace JustPractise.Core.Tests.Keys;

public sealed class KeyDeckTests
{
    [Fact]
    public void StartsWithAllTwelveKeysAndNoCard()
    {
        var deck = KeyDeck.Fresh;

        Assert.Equal(KeyDeck.Circle, deck.Selected);
        Assert.Null(deck.Current);
        Assert.Equal(0, deck.Position);
        Assert.Equal(12, deck.Total);
    }

    [Fact]
    public void DrawsEverySelectedKeyOnceBeforeReshuffling()
    {
        var random = new Random(7);
        var deck = new KeyDeck([0, 7, 2, 5, 10], null, []);
        var drawn = new List<int>();

        for (var i = 1; i <= 5; i++)
        {
            deck = deck.Draw(random);
            drawn.Add(deck.Current!.Value);
            Assert.Equal(i, deck.Position);
        }

        Assert.Equal([0, 2, 5, 7, 10], drawn.Order());
        Assert.Empty(deck.Deck);
    }

    [Fact]
    public void NeverDrawsTheSameKeyTwiceInARowAcrossAReshuffle()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var random = new Random(seed);
            var deck = new KeyDeck([0, 7, 5], null, []);
            int? last = null;
            for (var i = 0; i < 12; i++)
            {
                deck = deck.Draw(random);
                if (deck.Current is { } card)
                {
                    Assert.NotEqual(last, card);
                    last = card;
                }
            }
        }
    }

    [Fact]
    public void ANewRoundLiesFaceDownFirst()
    {
        var deck = new KeyDeck([0, 7, 5], 7, []).Draw(new Random(1));
        Assert.Equal((null, 0, true), (deck.Current, deck.Position, deck.IsFreshlyShuffled));
        Assert.Equal([0, 5, 7], deck.Deck.Order());

        var top = deck.Deck[0];
        deck = deck.Draw(new Random(1));
        Assert.Equal((top, false), (deck.Current, deck.IsFreshlyShuffled));
        Assert.Equal(1, deck.Position);
        Assert.Equal(2, deck.Deck.Count);
    }

    [Fact]
    public void AlwaysDrawsTheSingleKeyWhenOnlyOneIsSelected()
    {
        var deck = new KeyDeck([9], 9, []).Draw(new Random(1)).Draw(new Random(1));

        Assert.Equal(9, deck.Current);
        Assert.Equal(1, deck.Position);
    }

    [Fact]
    public void DeselectedKeysLeaveTheDeckButTheOpenCardStays()
    {
        var deck = new KeyDeck(KeyDeck.Circle, 4, [0, 7, 2, 9]);

        var changed = deck.WithSelection([0, 2], new Random(1));

        Assert.Equal(4, changed.Current);
        Assert.Equal([0, 2], changed.Deck);
        Assert.Equal([0, 2], changed.Selected);
    }

    [Fact]
    public void NewlySelectedKeysAreMixedIntoTheRestOfTheDeck()
    {
        var deck = new KeyDeck([0, 7, 5], 7, [0]);

        var changed = deck.WithSelection([0, 7, 5, 2, 9], new Random(3));

        Assert.Equal(7, changed.Current);
        Assert.Equal([0, 2, 9], changed.Deck.Order());
        Assert.Equal(2, changed.Position);
        Assert.Equal(5, changed.Total);
    }

    [Fact]
    public void KeepsAtLeastOneKey()
    {
        var deck = new KeyDeck([0, 7], 0, [7]);

        Assert.Same(deck, deck.WithSelection([], new Random(1)));
    }

    [Fact]
    public void CleansUpADeckFromAnEditedFile()
    {
        var deck = new KeyDeck([0, 7, 5], 7, [7, 0, 0, 2, 12]);

        Assert.Equal([0], deck.Deck);
    }

    [Fact]
    public void QuickSelectionsFollowTheCircle()
    {
        Assert.Equal([0, 7, 5], new KeyDeck(KeyDeck.UpToOneAccidental, null, []).Selected);
        Assert.Equal([0, 7, 2, 9, 3, 10, 5], new KeyDeck(KeyDeck.UpToThreeAccidentals, null, []).Selected);
    }

    [Fact]
    public void GoesBackAndForthThroughTheCardsOfARound()
    {
        var random = new Random(7);
        var first = new KeyDeck([0, 7, 2, 5], null, []).Draw(random);
        var second = first.Draw(random);
        var third = second.Draw(random);
        Assert.False(first.CanGoBack);

        var back = third.Back().Back();
        Assert.Equal((first.Current, 1), (back.Current, back.Position));
        Assert.Equal(first.Deck, back.Deck);
        Assert.Same(back, back.Back());

        var again = back.Draw(random).Draw(random);
        Assert.Equal((third.Current, 3), (again.Current, again.Position));
        Assert.Equal(third.Drawn, again.Drawn);
    }

    [Fact]
    public void GoesBackThroughTheWholePreviousRoundAndForthAgain()
    {
        var random = new Random(3);
        var deck = new KeyDeck([0, 7, 2, 5], null, []);
        var cards = new List<int?>();
        for (var i = 0; i < 12; i++) // zwei ganze Runden, je verdeckt dazwischen, und zwei Karten der dritten
        {
            deck = deck.Draw(random);
            cards.Add(deck.Current);
        }

        var back = new List<int?> { deck.Current };
        while (deck.CanGoBack)
        {
            deck = deck.Back();
            back.Add(deck.Current);
        }

        // Bis zum Anfang der zweiten Runde, die erste ist vergessen.
        Assert.Equal(cards.Skip(5).Reverse(), back);
        Assert.Equal((true, 1, 4), (deck.IsInPreviousRound, deck.Position, deck.Total));

        var forth = new List<int?> { deck.Current };
        for (var i = 0; i < 6; i++)
        {
            deck = deck.Draw(random);
            forth.Add(deck.Current);
        }

        Assert.Equal(cards.Skip(5), forth);
        Assert.Equal((false, 2), (deck.IsInPreviousRound, deck.Position));
        Assert.Equal(cards.Skip(5).Take(4), deck.Previous.Select(key => (int?)key));
    }

    [Fact]
    public void ASelectionInThePreviousRoundChangesTheRunningOne()
    {
        var deck = new KeyDeck([0, 7, 5], 5, [7, 0], previous: [0, 5, 7]).Back().Back();
        Assert.Equal((7, true, 3), (deck.Current, deck.IsInPreviousRound, deck.Position));

        deck = deck.WithSelection([0, 7, 2], new Random(1));

        Assert.Equal([0], deck.Drawn); // die abgewählte verschwindet, die neue gab es damals noch nicht
        Assert.Equal((2, 2), (deck.Position, deck.Total));
        Assert.Equal([0, 2, 7], deck.Upcoming.Order());
        deck = deck.Draw(new Random(1));
        Assert.Equal((null, 3), (deck.Current, deck.Total));
    }

    [Fact]
    public void ChoosingKeysBeforeTheFirstCardStillShufflesAllOfThem()
    {
        var deck = KeyDeck.Fresh.WithSelection([0], new Random(1)).WithSelection([0, 7, 5], new Random(1)).Draw(new Random(1));

        Assert.Equal((1, 2), (deck.Position, deck.Deck.Count));
    }

    [Fact]
    public void GoingBackSkipsDeselectedCards()
    {
        var deck = new KeyDeck([0, 7, 2, 5], 2, [5], [0, 7]).WithSelection([0, 5], new Random(1));
        Assert.Equal([0], deck.Drawn);

        var back = deck.Back();
        Assert.Equal((0, 1), (back.Current, back.Position));
        Assert.Equal([5], back.Deck); // die abgewählte offene Karte kommt nicht zurück in den Stapel
    }
}
