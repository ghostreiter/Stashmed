using StashMed.Core.Models;

namespace StashMed.Core.Tests.Models;

public sealed class StashTests
{
    private static readonly DateOnly Summer = new(2026, 7, 1);
    private static readonly DateOnly Winter = new(2026, 12, 15);

    [Fact]
    public void VisibilityOn_ActiveWithoutWindow_IsLive()
    {
        Assert.Equal(StashVisibility.Live, new Stash().VisibilityOn(Summer));
    }

    [Fact]
    public void VisibilityOn_ActiveWindowCoveringToday_IsLive()
    {
        Stash stash = new() { Window = new SeasonWindow(11, 1, 3, 31) };

        Assert.Equal(StashVisibility.Live, stash.VisibilityOn(Winter));
    }

    [Fact]
    public void VisibilityOn_ActiveOutsideWindow_IsDormant()
    {
        Stash stash = new() { Window = new SeasonWindow(11, 1, 3, 31) };

        Assert.Equal(StashVisibility.Dormant, stash.VisibilityOn(Summer));
    }

    [Fact]
    public void VisibilityOn_Hidden_IsHiddenWhateverTheWindow()
    {
        Stash inWindow = new() { Status = StashStatus.Hidden, Window = new SeasonWindow(11, 1, 3, 31) };
        Stash noWindow = new() { Status = StashStatus.Hidden };

        Assert.Equal(StashVisibility.Hidden, inWindow.VisibilityOn(Winter));
        Assert.Equal(StashVisibility.Hidden, noWindow.VisibilityOn(Summer));
    }

    [Fact]
    public void ItemIsLiveOn_HiddenOrOutOfSeason_IsFalse()
    {
        Item allergy = new() { Season = new SeasonWindow(3, 1, 9, 30) };
        Item hidden = new() { IsHidden = true };

        Assert.True(allergy.IsLiveOn(Summer));
        Assert.False(allergy.IsLiveOn(Winter));
        Assert.False(hidden.IsLiveOn(Summer));
    }
}
