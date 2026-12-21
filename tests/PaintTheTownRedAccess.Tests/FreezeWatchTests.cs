using PaintTheTownRedAccess;
using Xunit;

public class FreezeWatchTests
{
    [Fact]
    public void Records_a_freeze_in_play_and_nothing_while_loading()
    {
        var dir = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "freeze-" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            var log = Path.Combine(dir, "freeze.log");
            FreezeWatch.Start(dir, 200, 20);
            FreezeWatch.Frame(false);
            Thread.Sleep(600);
            Assert.False(File.Exists(log));

            FreezeWatch.Frame(true);
            FreezeWatch.Key("N");
            FreezeWatch.At("PathSounds");
            Thread.Sleep(3000);
            FreezeWatch.Frame(true);
            Thread.Sleep(100);
            FreezeWatch.Frame(false);
            FreezeWatch.Stop();

            var text = File.ReadAllText(log);
            Assert.Contains("In: PathSounds. Last key: N", text);
            Assert.Contains("stacks in freeze-", text);
            Assert.Contains("running again", text);
            var dump = Assert.Single(Directory.GetFiles(dir, "freeze-*.dmp"));
            Assert.Equal("MDMP", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(dump), 0, 4));
        }
        finally
        {
            FreezeWatch.Stop();
            Directory.Delete(dir, true);
        }
    }
}
