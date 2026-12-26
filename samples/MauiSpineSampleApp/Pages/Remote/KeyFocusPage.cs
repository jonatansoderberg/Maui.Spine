namespace MauiSpineSampleApp.Pages.Remote;

[NavigableRegion(Title = "Remote and keyboard")]
public partial class KeyFocusPage
{
    public KeyFocusPage() => InitializeComponent();

    // The page sees a key first: before Android moves the focus with it, and on a Mac or an iPad before anything else does.
    protected override bool OnKey(KeyPress key) => BindingContext is KeyFocusPageViewModel viewModel && viewModel.OnKey(key);
}
