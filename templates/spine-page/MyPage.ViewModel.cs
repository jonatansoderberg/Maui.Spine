namespace MyApp.Pages;

// Services come through the constructor: MyPageViewModel(INavigationService navigation, …).
public partial class MyPageViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Text { get; set; } = "MyPage";
}
