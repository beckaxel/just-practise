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
}
