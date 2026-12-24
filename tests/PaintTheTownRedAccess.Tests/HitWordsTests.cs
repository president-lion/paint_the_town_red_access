using PaintTheTownRedAccess;
using Xunit;

public class HitWordsTests
{
    [Theory]
    [InlineData("Head", "head")]
    [InlineData("mixamorig:LeftForeArm", "left arm")]
    [InlineData("RightUpLeg", "right leg")]
    [InlineData("Spine2", "body")]
    [InlineData("Neck", "neck")]
    [InlineData("hand.R", "right hand")]
    [InlineData("Banana", null)]
    public void NamesTheBodyPart(string obj, string? part) => Assert.Equal(part, HitWords.Part(obj));

    [Theory]
    [InlineData(1, 0.2f, false, false, "smacked their head")]
    [InlineData(1, 0.7f, false, false, "smashed their head")]
    [InlineData(1, 1.0f, false, false, "nice! obliterated their head")]
    [InlineData(1, 0.7f, false, true, "nice! pulped their head")]
    [InlineData(2, 0.3f, false, false, "stabbed their head")]
    [InlineData(3, 0.5f, true, false, "nice! sliced off their head")]
    [InlineData(18, 0.2f, false, false, "punched their head")]
    [InlineData(19, 0.2f, false, false, "kicked their head")]
    [InlineData(23, 0.5f, false, false, "shot their head")]
    public void SaysWhatTheHitDid(int type, float dmg, bool severed, bool killed, string line) =>
        Assert.Equal(line, HitWords.Line(type, dmg, "head", severed, killed));
}
