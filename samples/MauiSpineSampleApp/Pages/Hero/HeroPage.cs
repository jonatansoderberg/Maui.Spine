namespace MauiSpineSampleApp.Pages.Hero;

// The page's real header bar over the hero: Spine sets the two up against each other, so the page
// says nothing about heights or collapse distances.
[NavigableRegion(Title = "HeroCollectionView", HeaderBar = HeaderBarMode.Overlay, HeaderBarGlass = HeaderBarGlass.Clear,
    StatusBarStyle = StatusBarStyle.LightContent)]
public partial class HeroPage { public HeroPage() => InitializeComponent(); }
