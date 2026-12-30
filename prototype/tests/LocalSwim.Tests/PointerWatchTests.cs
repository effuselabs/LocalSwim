using LocalSwim.Core;

namespace LocalSwim.Tests;

public class PointerWatchTests
{
    [Fact]
    public void After_an_answer_small_movement_does_not_stop_and_large_movement_does()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);
        watch.Asking(true, (100, 100));
        watch.Asking(false, (100, 100));

        now = 200;
        Assert.False(watch.Moved(140, 100));
        Assert.True(watch.Moved(200, 100));
    }

    [Fact]
    public void After_an_answer_a_slow_drift_past_sixty_pixels_stops()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);
        watch.Asking(true, (100, 100));
        watch.Asking(false, (100, 100));

        for (var step = 1; step <= 4; step++)
        {
            now += 100;
            Assert.False(watch.Moved(100 + step * 15, 100));
        }

        now += 100;
        Assert.True(watch.Moved(165, 100));
    }

    [Fact]
    public void After_the_second_the_anchor_moves_once_and_fifteen_pixels_apply()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);
        watch.Asking(true, (100, 100));
        watch.Asking(false, (100, 100));

        now = 400;
        Assert.False(watch.Moved(140, 100));

        now = 1000;
        Assert.False(watch.Moved(150, 100));
        Assert.True(watch.Moved(160, 100));
    }

    [Fact]
    public void Tagged_movements_never_stop_during_or_after_the_second()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);
        watch.Asking(true, (100, 100));
        watch.Asking(false, (100, 100));

        now = 300;
        Assert.False(watch.Moved(600, 500, tagged: true));
        Assert.False(watch.Moved(640, 500));

        now = 1500;
        Assert.False(watch.Moved(200, 200, tagged: true));
        Assert.False(watch.Moved(210, 200));
        Assert.True(watch.Moved(220, 200));
    }

    [Fact]
    public void Movement_while_a_question_is_open_does_not_stop()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);
        watch.Asking(true, (100, 100));

        now = 2000;
        Assert.False(watch.Moved(500, 500));
        Assert.False(watch.Looked(800, 800));
        Assert.False(watch.Looked(800, 800));
    }

    [Fact]
    public void One_failed_read_does_not_stop_and_several_in_a_row_do()
    {
        var now = 2000L;
        var watch = new PointerWatch(100, 100, () => now);

        Assert.False(watch.LookFailed());
        Assert.False(watch.Looked(100, 100));

        for (var i = 1; i < PointerWatch.MaxFailedReads; i++)
            Assert.False(watch.LookFailed());
        Assert.True(watch.LookFailed());
    }

    [Fact]
    public void Failed_reads_while_a_question_is_open_never_stop()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);
        watch.Asking(true, (100, 100));

        for (var i = 0; i < PointerWatch.MaxFailedReads * 2; i++)
            Assert.False(watch.LookFailed());

        watch.Asking(false, (100, 100));
        Assert.False(watch.LookFailed());
    }

    [Fact]
    public void Starting_a_run_ignores_movement_for_a_second_then_uses_fifteen_pixels()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);

        now = 300;
        Assert.False(watch.Moved(300, 100));

        now = 1000;
        Assert.False(watch.Moved(310, 100));
        Assert.True(watch.Moved(320, 100));
    }

    [Fact]
    public void A_question_answered_during_the_first_second_uses_the_answer_rule()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);

        now = 100;
        watch.Asking(true, (100, 100));
        now = 200;
        watch.Asking(false, (100, 100));

        now = 400;
        Assert.False(watch.Moved(140, 100));
        Assert.True(watch.Moved(200, 100));
    }

    [Fact]
    public void Failed_reads_still_count_during_the_first_second_after_creation()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);

        now = 200;
        for (var i = 1; i < PointerWatch.MaxFailedReads; i++)
            Assert.False(watch.LookFailed());
        Assert.True(watch.LookFailed());
    }

    [Fact]
    public void Looked_stops_only_when_away_twice_in_a_row()
    {
        var now = 0L;
        var watch = new PointerWatch(100, 100, () => now);
        now = 1500;

        Assert.False(watch.Looked(130, 100));
        Assert.True(watch.Looked(130, 100));
    }
}
