# Plugin.Maui.Spine.Settings

The parts every settings page of a Spine app has, so the app writes only what is its own.

```xml
<SpineForm>
    <SpineSection Header="{String Settings.Display}">
        <ThemeRow />
        <LanguageRow Languages="en,sv" />
    </SpineSection>

    <AboutSection>
        <SpineRow Icon="Mail.svg" Title="{String Settings.Feedback}" Command="{Binding SendFeedbackCommand}" />
    </AboutSection>
</SpineForm>
```

- `ThemeRow`: System, Light and Dark, through Spine's theme service.
- `LanguageRow`: "Same as the system" first, then each language under its own name.
- `AboutSection`: "About <app>", which opens the About sheet, the app's own rows, and the Version row (`0.261031.412 (437245)` and the day of the build, from `Plugin.Maui.Spine.Versioning`).
- `AboutSheet`: `Resources/Raw/about.md`, or `about.<language>.md`, as markdown.

`UseSpine()` registers the package. Text in English and Swedish; an app's own string with the same key wins.

Documentation: https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/settings-package.md
