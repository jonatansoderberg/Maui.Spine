using Plugin.Maui.Spine.Common;

namespace Plugin.Maui.Spine.Core;

public sealed partial class SpineLinkOptions
{
    /// <summary>
    /// Opens <typeparamref name="TPage"/> for a link whose path matches <paramref name="pattern"/>, on top of
    /// what the app shows.
    /// </summary>
    public SpineLinkOptions OpenWith<TPage>(string pattern) where TPage : INavigable =>
        Map(pattern, static (_, services) => services.GetRequiredService<INavigationService>().NavigateToAsync<TPage>());

    /// <summary>
    /// Opens <typeparamref name="TPage"/> with a parameter for a link whose path matches
    /// <paramref name="pattern"/>. Without <paramref name="parameter"/> the pattern has one parameter
    /// and its value is converted to <typeparamref name="TParameter"/>: <c>OpenWith&lt;GamePage, int&gt;("/game/{id:int}")</c>.
    /// </summary>
    /// <param name="pattern">The route's pattern.</param>
    /// <param name="parameter">What the page gets, from the link, when it is more than the pattern's one value.</param>
    public SpineLinkOptions OpenWith<TPage, TParameter>(string pattern, Func<SpineLink, TParameter>? parameter = null)
        where TPage : INavigable, INavigableWithParameter<TParameter>
    {
        if (parameter is null)
        {
            var names = new LinkPattern(pattern).ParameterNames.ToArray();

            if (names.Length != 1)
                throw new ArgumentException($"OpenWith<{typeof(TPage).Name}, {typeof(TParameter).Name}>(\"{pattern}\") needs one parameter in the pattern, or a function that makes the page's parameter from the link.", nameof(pattern));

            if (!LinkValue.IsSupported(typeof(TParameter)))
                throw new ArgumentException($"A link's value does not convert to {typeof(TParameter).Name}. Pass a function that makes the page's parameter from the link.", nameof(pattern));

            var name = names[0];
            parameter = link => link.Get<TParameter>(name);
        }

        return Map(pattern, (link, services) => services.GetRequiredService<INavigationService>().NavigateToAsync<TPage, TParameter>(parameter(link)));
    }
}
