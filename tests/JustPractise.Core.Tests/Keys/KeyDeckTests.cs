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
                Assert.NotEqual(last, deck.Current);
                last = deck.Current;
            }
        }
    }

    [Fact]
    public void StartsANewRoundAtPositionOne()
    {
        var deck = new KeyDeck([0, 7, 5], 7, []).Draw(new Random(1));

        Assert.Equal(1, deck.Position);
        Assert.Equal(2, deck.Deck.Count);
    }

    [Fact]
    public void AlwaysDrawsTheSingleKeyWhenOnlyOneIsSelected()
    {
        var deck = new KeyDeck([9], 9, []).Draw(new Random(1));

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
    public void ANewRoundForgetsTheOldCards()
    {
        var deck = new KeyDeck([0, 7, 5], 7, [], [0, 5]);
        Assert.True(deck.CanGoBack);
        Assert.False(deck.Draw(new Random(1)).CanGoBack);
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
