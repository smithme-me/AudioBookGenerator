# Add a feature

The Books page goes through every layer: `IProjectStore`, `BookImport`, `BooksViewModel`, `BooksView`. Use it as the pattern.

## A page

1. **Data:** add the records and an interface at the root of `AudioBookGenerator.Data`, and the implementation in a folder. Add it to
   `DataClients`. Tests: `AudioBookGenerator.Data.Tests`.
2. **Core:** add the rules as pure functions. Tests: `AudioBookGenerator.Core.Tests`.
3. **ViewModels:** add a folder with the view model. Its constructor is `internal` and takes the source and `IDialogs`.
   Catch only `Errors.IsExpected`, and use `LatestRequest` for each load. Add a property to `MainViewModel`. Add a fake to
   `tests/Shared/Data`. Tests: `AudioBookGenerator.ViewModels.Tests`.
4. **App:** add a `UserControl` with `x:DataType`, and a `TabItem` in `MainWindow.axaml`. Tests: `AudioBookGenerator.App.Tests`,
   with `TestWindow`.

## A field of the character profile

1. Add a member to `CharacterField`. The profile files keep its name, so a later rename loses the text.
2. Add a line to `ProfileFields.All`: the page, the questions to the text model and its answers all follow this list. Its
   `FieldSection` decides the tab; `CharacterViewModel` has the sections of each tab.
3. If a camera can see it, add it to `ImagePrompt`.

## A dialog

1. Add a view model with `public event EventHandler? RequestClose`. It raises the event when it is done.
2. Add a window with the classes `chrome childWindow`, a `Border` with the class `childTitleBar`, and
   `WindowTheming.Apply(this)` in its constructor (`ConfirmWindow`). Close it on
   `RequestClose`.
3. Add a method to `IDialogs`, `Dialogs` and `FakeDialogs`.

## A setting

1. Add a property with an initial value to `AppSettings`. A file from an older version gets the default.
2. Add a property to `SettingsViewModel` that limits the value and calls `Save`.
3. Add the control to a tab of `SettingsWindow.axaml`.
4. Add a test to `SettingsTests` with a value that is out of range in the file.

A secret is not a setting: use `IPlatform.Secrets`.

## An OS feature

1. Add a member to `IPlatform`, or to an interface of its own that `IPlatform` gives.
2. Implement it in the 3 OS projects. Where an OS does not have it, give the safe answer, not an exception.
3. Add it to `FakePlatform`.

## A console program that comes with the app

`Tool` in `AudioBookGenerator.Data` runs it and gives its errors as a `DataException`. Read its JSON into records with a source-generated
`JsonSerializerContext` (`ToolJson`), and send a text or a secret through its input, not in an argument. `ServerManager` is an example.
Test it with `FakePrograms`, never with the real program.

## A web service

No code of the app uses the network now: first look if `ait-cli-llm` or `ait-cli-tts` can do it. `HttpClient` is permitted in
`AudioBookGenerator.Data` only, and it must come from `IHttpClientFactory`: `new HttpClient` fails the build. That needs a package, so ask
first.
