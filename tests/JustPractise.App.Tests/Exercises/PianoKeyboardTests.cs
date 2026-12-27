using Avalonia;
using JustPractise.App.Exercises;

namespace JustPractise.App.Tests.Exercises;

public sealed class PianoKeyboardTests
{
    private static PianoKeyboard Create(double width)
    {
        var keyboard = new PianoKeyboard();
        keyboard.Measure(new Size(width, 400));
        keyboard.Arrange(new Rect(keyboard.DesiredSize));
        return keyboard;
    }

    [Theory]
    [InlineData(400, 1)]
    [InlineData(779, 1)]
    [InlineData(780, 2)]
    [InlineData(2000, 2)]
    public void ShowsTwoOctavesWhenThereIsRoom(double width, int octaves) =>
        Assert.Equal(octaves, Create(width).Octaves);

    [Fact]
    public void AnAnswerLightsOnlyItsKeyButAfterAMistakeEveryRightOneLights()
    {
        var keyboard = Create(1200);
        keyboard.CorrectKeys = [4];
        keyboard.AnswerKey = 16;
        Assert.Equal([16], Enumerable.Range(0, 25).Where(keyboard.IsMarkedCorrect));

        keyboard.WrongKey = 5;
        keyboard.AnswerKey = 5;
        Assert.Equal([4, 16], Enumerable.Range(0, 25).Where(keyboard.IsMarkedCorrect));
        Assert.Equal([5], Enumerable.Range(0, 25).Where(keyboard.IsMarkedWrong));

        keyboard.AnswerKey = 41; // außerhalb: in der nächsten sichtbaren Oktave
        Assert.Equal([17], Enumerable.Range(0, 25).Where(keyboard.IsMarkedWrong));
        keyboard.AnswerKey = null;
        Assert.Equal([5, 17], Enumerable.Range(0, 25).Where(keyboard.IsMarkedWrong));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(1200)]
    public void GoesFromCToCAndFindsEveryKey(double width)
    {
        var keyboard = Create(width);
        var top = keyboard.Octaves * 12;

        for (var key = 0; key <= top; key++)
        {
            var rect = keyboard.KeyRect(key);
            Assert.Equal(key, keyboard.KeyAt(new Point(rect.Center.X, rect.Bottom - 1)));
        }

        Assert.Equal(0, keyboard.KeyAt(new Point(1, 1)));
        Assert.Equal(top, keyboard.KeyAt(new Point(keyboard.Bounds.Width - 1, 1)));
        Assert.Equal(-1, keyboard.KeyAt(new Point(keyboard.Bounds.Width + 1, 1)));
    }
}
