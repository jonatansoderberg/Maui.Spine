namespace Plugin.Maui.Spine.Controls;

public static class MauiAppBuilderExtensions
{
    /// <summary>
    /// Does nothing: <see cref="HeroCollectionView"/> needs no registration, with or without
    /// <c>UseSpine()</c>. Kept so existing builder chains still compile.
    /// </summary>
    [Obsolete("HeroCollectionView needs no registration: delete the call. It is removed in a later release.")]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static MauiAppBuilder UseHeroCollectionView(this MauiAppBuilder builder) => builder;
}
