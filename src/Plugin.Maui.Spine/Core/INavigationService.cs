namespace Plugin.Maui.Spine.Core;

/// <summary>
/// Primary navigation abstraction for Spine. Inject this service into ViewModels to navigate
/// between region pages and bottom-sheet pages without needing to reference platform APIs.
/// </summary>
public interface INavigationService
{
    /// <summary>
    /// Navigates to <typeparamref name="TPage"/> and pushes it onto the current navigation stack.
    /// If <typeparamref name="TPage"/> is decorated with <see cref="NavigableSheetAttribute"/> it will
    /// be presented as a bottom sheet instead.
    /// </summary>
    /// <typeparam name="TPage">The target page type. Must be decorated with a navigable attribute.</typeparam>
    Task NavigateToAsync<TPage>() where TPage : INavigable;

    /// <summary>
    /// Navigates to <typeparamref name="TPage"/> and passes a typed <paramref name="param"/>
    /// to its ViewModel via <see cref="IReceivesNavigationParameter{TParam}"/> before
    /// <c>OnAppearingAsync</c> is invoked.
    /// </summary>
    Task NavigateToAsync<TPage, TParam>(TParam param)
        where TPage : INavigable, INavigableWithParameter<TParam>;

    /// <summary>
    /// Shows <typeparamref name="TPage"/> without stacking a second copy: when it is already on the
    /// stack, Spine goes back to it (closing an open sheet and the pages above it); when it is the
    /// front page, nothing moves. Otherwise it is pushed as <see cref="NavigateToAsync{TPage}"/> does.
    /// Use it for every way into the app from outside: shortcuts, widget and notification taps, links.
    /// </summary>
    /// <remarks>
    /// A region page is looked for on the current region's stack (with tabs, the selected tab's), a
    /// sheet page on the open sheet's. A <see cref="NavigableTabAttribute"/> page is switched to.
    /// </remarks>
    Task ShowAsync<TPage>() where TPage : INavigable;

    /// <summary>
    /// <see cref="ShowAsync{TPage}"/> with a parameter. A page found on the stack gets it through
    /// <see cref="IReceivesNavigationParameter{TParam}.OnNavigationParameterAsync"/> before Spine
    /// goes back to it; a page already in front gets it too, but no <c>OnAppearingAsync</c>, since
    /// nothing appeared, so act on the parameter in <c>OnNavigationParameterAsync</c> when it matters.
    /// </summary>
    Task ShowAsync<TPage, TParam>(TParam param)
        where TPage : INavigable, INavigableWithParameter<TParam>;

    /// <summary>
    /// Navigates to <typeparamref name="TPage"/> and asynchronously waits for it to produce a
    /// <typeparamref name="TResult"/> value via <see cref="ReturnAsync"/>, or a canceled outcome
    /// when the page is dismissed without returning a value.
    /// </summary>
    Task<NavigationResult<TResult>> NavigateToWithResultAsync<TPage, TResult>()
        where TPage : INavigable, INavigableWithResult<TResult>;

    /// <summary>
    /// Navigates to <typeparamref name="TPage"/> with a typed <paramref name="param"/> and waits
    /// for it to produce a <typeparamref name="TResult"/> — the picker shape: "here is the
    /// context, tell me what the user chose".
    /// </summary>
    /// <remarks>
    /// The parameter reaches the ViewModel through
    /// <see cref="IReceivesNavigationParameter{TParam}"/> before <c>OnAppearingAsync</c>, exactly
    /// as with <see cref="NavigateToAsync{TPage,TParam}"/>.
    /// </remarks>
    /// <typeparam name="TPage">The target page. Must declare both the parameter and the result.</typeparam>
    /// <typeparam name="TParam">The type handed to the page.</typeparam>
    /// <typeparam name="TResult">The type the page returns via <see cref="ReturnAsync"/>.</typeparam>
    Task<NavigationResult<TResult>> NavigateToWithResultAsync<TPage, TParam, TResult>(TParam param)
        where TPage : INavigable, INavigableWithParameter<TParam>, INavigableWithResult<TResult>;

    /// <summary>
    /// Navigates back to the previous page in the current navigation stack.
    /// </summary>
    /// <remarks>
    /// From the only page of a bottom sheet, going back means leaving the sheet, so the sheet is
    /// dismissed and any pending result is cancelled. Elsewhere at the root of a stack — an app
    /// root or a tab root — there is nothing behind the page and the call does nothing.
    /// </remarks>
    Task BackAsync();

    /// <summary>
    /// Returns <paramref name="result"/> to the caller of
    /// <see cref="NavigateToWithResultAsync{TPage,TResult}"/> and navigates back / closes the sheet.
    /// The caller sees <see cref="NavigationResult{TResult}.IsSuccess"/> as <see langword="true"/>,
    /// even for a <see langword="null"/> result; a page that was dismissed instead yields a canceled outcome.
    /// </summary>
    /// <param name="result">The result value to deliver, or <see langword="null"/>. A non-null value must match <c>TResult</c>.</param>
    Task ReturnAsync(object? result);

    /// <summary>
    /// Closes the current sheet, or navigates back when the page is not a sheet, without a result.
    /// A caller awaiting <see cref="NavigateToWithResultAsync{TPage,TResult}"/> sees a canceled outcome,
    /// the same as when the user dismisses the page.
    /// </summary>
    Task CloseAsync();

    /// <summary>
    /// Closes the open sheet with every page in it, from whichever page of it is showing, without a result: the
    /// "Done" of a flow whose later pages were opened in the sheet, where <see cref="CloseAsync"/> would go back
    /// one page. The showing page's <see cref="ViewModelBase.OnCloseRequestedAsync"/> may refuse, as for the
    /// sheet's close button. Completes when the sheet has gone, so a page can be opened right after it; does
    /// nothing when no sheet is open.
    /// </summary>
    Task CloseSheetAsync();

    /// <summary>
    /// Shows <paramref name="sheet"/> as the platform's own action sheet and waits for a pick: a
    /// <c>UIAlertController</c> action sheet on iOS and Mac Catalyst, a Material bottom sheet on
    /// Android, a <c>MenuFlyout</c> on Windows. The picked row's command runs, with the row's
    /// <see cref="MenuAction.CommandParameter"/> or else the sheet's, before the task completes.
    /// </summary>
    /// <param name="sheet">The title, message and rows.</param>
    /// <param name="anchor">
    /// The view the sheet is about, typically the button that opened it: iPad points its popover at
    /// it, iOS 26 grows the sheet out of it on the iPhone too, and Windows opens the flyout there.
    /// Without one iPad centres the popover. Android and the Mac do not use it.
    /// </param>
    /// <returns>The picked row, or <see langword="null"/> when the sheet was cancelled or has no visible row.</returns>
    Task<MenuAction?> ShowActionsAsync(ActionSheet sheet, View? anchor = null);

    /// <summary>
    /// Tells the user something in the platform's own alert and waits until it is closed. It shows
    /// above whatever is on screen, a sheet included, in the app's light or dark theme.
    /// </summary>
    /// <param name="title">The alert's title.</param>
    /// <param name="message">A line under the title, or <see langword="null"/> for none.</param>
    /// <param name="closeText">The button's text; <see langword="null"/> is the localised <c>Spine.Dialog.Ok</c>.</param>
    Task ShowAlertAsync(string title, string? message = null, string? closeText = null);

    /// <summary>
    /// Asks the user to confirm in the platform's own alert, with a confirming and a cancelling button.
    /// </summary>
    /// <param name="title">The question.</param>
    /// <param name="message">A line under the title, or <see langword="null"/> for none.</param>
    /// <param name="confirmText">
    /// The confirming button's text, best the verb of what happens ("Delete"); <see langword="null"/>
    /// is the localised <c>Spine.Dialog.Ok</c>.
    /// </param>
    /// <param name="cancelText">The cancelling button's text; <see langword="null"/> is the localised <c>Spine.Header.Cancel</c>.</param>
    /// <param name="isDestructive">
    /// The confirming button removes something: iOS and Mac Catalyst draw it in red. Android and
    /// Windows have no such style and show it as any other button.
    /// </param>
    /// <returns><see langword="true"/> when the user confirmed.</returns>
    Task<bool> ShowConfirmAsync(string title, string? message = null, string? confirmText = null, string? cancelText = null, bool isDestructive = false);

    /// <summary>Asks the user for one line of text in the platform's own dialog.</summary>
    /// <param name="prompt">The title, the field and the buttons.</param>
    /// <returns>The text when the user confirmed, which may be empty, or <see langword="null"/> when they cancelled.</returns>
    Task<string?> ShowPromptAsync(Prompt prompt);

    /// <summary>
    /// Replaces the entire navigation stack with <typeparamref name="TPage"/> as the sole root page.
    /// Typically called once at app startup from <see cref="SpineApplication{TNavigable}"/>.
    /// </summary>
    /// <typeparam name="TPage">The page to set as the new root.</typeparam>
    Task SetRootAsync<TPage>() where TPage : INavigable;

    /// <summary>
    /// Switches to the tab rooted by <typeparamref name="TPage"/>, preserving the stack state of
    /// every tab. Equivalent to <see cref="NavigateToAsync{TPage}"/> on a tab page, but
    /// intention-revealing. No-op when <typeparamref name="TPage"/> is already the active tab.
    /// </summary>
    /// <typeparam name="TPage">A page decorated with <see cref="NavigableTabAttribute"/> (validated at runtime).</typeparam>
    Task SwitchToTabAsync<TPage>() where TPage : INavigable;

    /// <summary>
    /// Switches to the tab rooted by <paramref name="pageType"/>: the same as <see cref="SwitchToTabAsync{TPage}"/>
    /// for a tab known only at run time, such as one read from <see cref="ActiveTab"/> to return to later.
    /// Guards run as for any tab switch.
    /// </summary>
    /// <param name="pageType">A page decorated with <see cref="NavigableTabAttribute"/> (validated at runtime).</param>
    Task SwitchToTabAsync(Type pageType);

    /// <summary>
    /// Switches to the tab rooted by <typeparamref name="TPage"/> and hands its view model
    /// <paramref name="param"/> (<c>OnNavigationParameterAsync</c>), also when the tab is already shown. The tab it
    /// left is remembered as the way back: see <see cref="ReturnToTabAsync"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// // From a race's page, in any tab: show it on the map tab.
    /// await _navigation.SwitchToTabAsync&lt;MapPage, MapTarget&gt;(new MapTarget(race.Id));
    ///
    /// // In the map tab's view model: a way back for as long as there is one.
    /// back.IsVisible = _navigation.CanReturnToTab;
    /// [RelayCommand] private Task Back() =&gt; _navigation.ReturnToTabAsync();
    /// </code>
    /// </example>
    /// <typeparam name="TPage">A page decorated with <see cref="NavigableTabAttribute"/> (validated at runtime).</typeparam>
    /// <typeparam name="TParam">The parameter's type.</typeparam>
    /// <param name="param">The value handed to the tab's root page.</param>
    Task SwitchToTabAsync<TPage, TParam>(TParam param)
        where TPage : INavigable, INavigableWithParameter<TParam>;

    /// <summary>
    /// Whether <see cref="ReturnToTabAsync"/> has a tab to go back to: code switched to the tab shown now from
    /// another one, and that way back has not been used.
    /// </summary>
    bool CanReturnToTab { get; }

    /// <summary>
    /// Goes back to the tab that the last tab switch made in code left (<see cref="SwitchToTabAsync{TPage}"/>, its
    /// overloads, or <see cref="NavigateToAsync{TPage}"/> to a tab page), with that tab's stack as it was. It
    /// holds while the tab that was switched to is the one shown, and once. Returns <see langword="false"/> when
    /// there is no way back or a guard refuses.
    /// </summary>
    Task<bool> ReturnToTabAsync();

    /// <summary>
    /// The root page type of the tab shown now, or <see langword="null"/> when the app has no tab host (a plain root,
    /// such as a login page). Changes with every tab switch, by the user or in code.
    /// </summary>
    /// <example>
    /// <code>
    /// // Leave for the map tab and come back to the tab the user was in, whichever it was.
    /// var from = _navigation.ActiveTab;
    /// await _navigation.SwitchToTabAsync&lt;MapsPage&gt;();
    /// // … later, from the map tab:
    /// if (from is not null) await _navigation.SwitchToTabAsync(from);
    /// </code>
    /// </example>
    Type? ActiveTab { get; }
}
