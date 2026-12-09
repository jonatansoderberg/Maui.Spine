using System.Text;
using System.Text.RegularExpressions;

namespace Plugin.Maui.Spine.PushNotifications;

/// <summary>
/// What the app's embedded provisioning profile says about push. The profile is what the app was signed
/// against, so its <c>aps-environment</c> is the APNs host the device token belongs to, whatever the build
/// configuration was called.
/// </summary>
internal static partial class ProvisioningProfile
{
    /// <summary>
    /// The profile's <c>aps-environment</c> (<c>development</c> or <c>production</c>), or null when the
    /// profile has none or cannot be read.
    /// </summary>
    /// <param name="profile">
    /// The file as it lies in the bundle: a CMS envelope around a property list. The list is plain text
    /// inside it, so it is found without opening the envelope.
    /// </param>
    internal static string? ApsEnvironment(ReadOnlySpan<byte> profile)
    {
        var start = profile.IndexOf("<?xml"u8);
        if (start < 0) return null;
        var length = profile[start..].IndexOf("</plist>"u8);
        if (length < 0) return null;

        var plist = Encoding.UTF8.GetString(profile.Slice(start, length));

        // Only inside Entitlements: iOS spells the key aps-environment, the Mac com.apple.developer.aps-environment.
        var entitlements = EntitlementsDictionary().Match(plist);
        if (!entitlements.Success) return null;

        var value = ApsValue().Match(entitlements.Groups[1].Value);
        return value.Success ? value.Groups[1].Value.Trim() : null;
    }

    // The entitlements dictionary holds arrays and no dictionary of its own, so the first </dict> ends it.
    [GeneratedRegex(@"<key>Entitlements</key>\s*<dict>(.*?)</dict>", RegexOptions.Singleline)]
    private static partial Regex EntitlementsDictionary();

    [GeneratedRegex(@"<key>(?:com\.apple\.developer\.)?aps-environment</key>\s*<string>([^<]*)</string>")]
    private static partial Regex ApsValue();
}
