using System.Text;
using Xunit;

namespace Plugin.Maui.Spine.PushNotifications.Tests;

public class ProvisioningProfileTests
{
    // A made-up profile: binary before and after, as the CMS envelope has, around a property list.
    private static byte[] Profile(string entitlements, string before = "0\u0082\u0001\u0000signed-data", string after = "\u0000 signature")
    {
        var plist = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
            	<key>AppIDName</key>
            	<string>Example</string>
            	<key>Entitlements</key>
            	<dict>
            {entitlements}
            	</dict>
            	<key>Name</key>
            	<string>Example profile</string>
            </dict>
            </plist>
            """;
        return [.. Encoding.Latin1.GetBytes(before), .. Encoding.UTF8.GetBytes(plist), .. Encoding.Latin1.GetBytes(after)];
    }

    [Theory]
    [InlineData("development")]
    [InlineData("production")]
    public void The_iOS_key_is_read(string environment)
    {
        var profile = Profile($"""
            		<key>application-identifier</key>
            		<string>ABCDE12345.com.example.app</string>
            		<key>aps-environment</key>
            		<string>{environment}</string>
            		<key>get-task-allow</key>
            		<true/>
            """);

        Assert.Equal(environment, ProvisioningProfile.ApsEnvironment(profile));
    }

    [Fact]
    public void The_Mac_key_is_read()
    {
        var profile = Profile("""
            		<key>com.apple.developer.aps-environment</key>
            		<string>development</string>
            		<key>keychain-access-groups</key>
            		<array>
            			<string>ABCDE12345.*</string>
            		</array>
            """);

        Assert.Equal("development", ProvisioningProfile.ApsEnvironment(profile));
    }

    [Fact]
    public void A_profile_without_push_has_none()
    {
        var profile = Profile("""
            		<key>application-identifier</key>
            		<string>ABCDE12345.com.example.app</string>
            """);

        Assert.Null(ProvisioningProfile.ApsEnvironment(profile));
    }

    [Fact]
    public void A_key_outside_the_entitlements_does_not_count()
    {
        var text = """
            <?xml version="1.0" encoding="UTF-8"?>
            <plist version="1.0">
            <dict>
            	<key>aps-environment</key>
            	<string>development</string>
            	<key>Entitlements</key>
            	<dict>
            		<key>get-task-allow</key>
            		<false/>
            	</dict>
            </dict>
            </plist>
            """;

        Assert.Null(ProvisioningProfile.ApsEnvironment(Encoding.UTF8.GetBytes(text)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a profile at all")]
    [InlineData("<?xml version=\"1.0\"?><plist><dict><key>Entitlements</key><dict>")]
    public void What_is_not_a_profile_has_none(string content) =>
        Assert.Null(ProvisioningProfile.ApsEnvironment(Encoding.UTF8.GetBytes(content)));
}
