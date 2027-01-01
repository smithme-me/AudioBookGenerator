# Architecture

References go down, never across (`build/Layers.props`, `LayerTests`).

```
Cli ─────────────────> Core
App ──> ViewModels ──> Core ──> Data ──> Platform <── Platform.Windows / .Mac / .Linux
 └─────────────────────────────────────────┘ (contracts only)
```

| Project | Holds | Must not hold |
|---|---|---|
| `Platform` | `IPlatform` and its parts: the OS contracts, and code that is the same on each OS | An OS check, an OS API |
| `Platform.Windows`, `.Mac`, `.Linux` | The implementation of `IPlatform` for one OS | A rule of the product |
| `Data` | Everything that comes from outside the app: services, databases, files of the user | A rule of the product, a message box |
| `Core` | The rules of the product, with no input or output, and the settings | The network, Avalonia |
| `ViewModels` | The state and the commands of each page and dialog (CommunityToolkit.Mvvm) | A window, a control, a brush |
| `Cli` | `AudioBookGenerator.CLI`, the command that makes the chapter files | A rule of its own: it uses `BookImport`, as the app does |
| `App` | XAML, styles, the window look, `Dialogs` | A Core or Data type, a decision |

## Why a Data project

The rest of the app does not know where the data comes from. `DataClients` is the only public way in: production code calls
`DataClients.Create`, and a test constructs it with fakes. The implementation types are `internal`, in a folder for each
source, such as `Library`. An exception of a library becomes a `DataException` here, so that no other project references the library.

The app sends no request itself. `Tool` runs a console program that comes with the app, through `IPrograms.RunOwnAsync`, and
turns its exit code into an exception. `LanguageModel` uses `ait-cli-llm`, `SpeechModel` uses `ait-cli-tts`, and `ServerManager`
uses `TTS.ServerManager.CLI`. The two NuGet packages of the App project bring them. `Ollama` runs the command that the user installs, only to
unload a model; without an address, `ait-cli-llm` and that command choose the same server. Texts and keys go to the standard input, because
other programs can read the arguments. A `DataException` with `IsFinal` gets no second try (`Questions`).

## How the app starts

1. `Program.Main` starts Avalonia.
2. `App` creates the platform through `PlatformProvider.Create`. Each OS project defines that type, and
   `build/Platform.targets` references one OS project, so there is no OS check at run time.
3. `App` creates `AppServices`, the one place that creates the services, and gives it to `MainViewModel`.
4. The window opens, and then `MainViewModel.StartCommand` loads the page.

## From a book to a character profile

Steps 1 and 2 are the Books page. The other steps are `CastingViewModel` on the Characters page. The jobs of both pages use one
`RunViewModel`, so only one runs at a time, and the window shows it below each page. The pages show the books and their
chapters in a `BookTreeViewModel`, and a job uses the chapters that are checked there.

1. `BookReader` gives the text of an EPUB, PDF, MOBI, ODT, TXT or HTML file, with an empty line between the paragraphs.
2. `BookParts` cuts it into chapters, and `FileProjectStore` writes one text file for each chapter. From here on, the files
   are the book: the user can correct them.
3. `NameScan` finds the names without the model: a word with a capital inside a sentence, or a word that stands before such
   names, which is a title. `CastFinder` asks the model what each word means, and `CastBuilder` joins the words of one
   character. There is no list of titles in the code, because each book has its own. Each book
   keeps its own list, and `SeriesCast` joins the lists of the checked books for the user. `CastEditor` puts the user's
   merged and separated names into the lists of the books, so all that reads a list follows them.
4. `Snippets` cuts the parts of a chapter that are about one character. `Mentions` also finds "the captain" near a captain
   that the text names. `BookReading` asks the model for facts about that character, and `Answers` keeps only a fact with a
   quote that is in the cut. Each book is read with the words of its own list. The slow way reads whole passages of up to 2000 words, for all characters at once.
5. The answer goes to a file with the hash of the passage as its name, before the next question. A run that stops
   continues there, and a corrected chapter is read again.
6. `Cast` joins the facts of all books of the project into one entry for each character. The model sometimes gives a person
   nearby as another name of a character, so `KnownNames` first takes out each name that the lists give to someone else.
   The model writes a profile from these facts, not from the book. A profile that the user changed only gets its empty fields.

## Personas and the timeline

A character is one entry, whatever happens to it. A `Persona` holds only the fields that differ, and its chapters;
`Personas.View` puts them over the shared profile, and all that uses a profile must go through it. The model gets the question
about personas only for a character with a `Changes` fact.

What happens to a character comes from two places. A `Scene` is from the book: the model writes it with the facts of a chapter,
and it is in the profile of that character. A `StoryEvent` is from the user: it is in `timeline.json`, for one or more characters,
in a chapter, beside one (`EventPlace`), or without a chapter. `TimeGroups` puts the events between the chapters, which are in the
order of the books. A scene that the user changed or deleted stays so after a later run. Notes from before there were scenes are
read again once (`BookReading.IsComplete`).

An event keeps the names of its characters, not their ids, as the facts of the book do. So a new name or a deleted character
changes the events too (`ICastPage`).

## The tree and the profile

The tree of characters has `ICastNode`s: a character, or a persona below it. `CharactersViewModel.SelectedNode` is the one whose
profile shows. `TreeNodes` changes only the nodes that differ, because a node that leaves the tree loses its selection.

A text box saves when it loses the focus, which is in the middle of the click that took it. So a view model that shows its
rows again must keep the rows that are the same (`TimelineViewModel`), or the click has no target.

## The description of a voice

The text model does not write the description. `VoiceQuestion` asks for the parts, and its shape requires a level for each quality,
in words. `VoiceQuestion.Read` checks the answer again, because a server can ignore the shape. `VoiceWriter` makes the description
from the saved `VoiceTraits`, for the model and for the form (`VoiceGuideViewModel`). The levels and their words are in `VoiceFacet`.

The speech model gets only the text in `CharacterField.VoiceDescription`. If it differs from what `VoiceWriter` gives, a person wrote
it, and the form leaves it alone. A profile without `VoiceTraits` is from an older version (`BookAnalysis.IsComplete`).

## From a chapter to its audio

The Audio page (`AudioViewModel`) has the same `BookTreeViewModel` as the Books page. The voices are on the profiles of the Characters
page only.

`VoiceGraphViewModel` shows the chapters of that tree as a graph, and its selection is the checked chapters. `VoiceLanes` decides
who has a line, `SpeakerFilterViewModel` which lines show, `GraphTrack` what each row draws, and `TrackView` draws it. The color
is from the number of the speaker, not from the place of the line, so a filter changes no color.

The characters without a profile come from the saved lists of the books (`CastFinder.GetSaved`). `NamedCharacters` finds their
chapters: in each book, only the words that the list of that book gives to a character count.

`NarratorVoice` gives the narrator its first sample when the page opens. The recording is `Assets/narrator.wav`, a resource of the
app, because the lower layers cannot read one without reflection. A narrator whose voice the user described is left alone.

`AudiobookMaker` does this for each selected chapter:

1. `Dialogue` cuts the chapter file at its quotation marks. `ScriptWriter` asks the text model only for the name behind each
   quote, so the model cannot change the words. The script has the hash of the text and of the possible speakers.
2. `Roles` gives the character for each line. The narrator and the people without a profile are characters too.
   `Narrators` puts the character that tells the chapter in place of the standard narrator, after the script is saved. So
   another persona needs no new script; another character does, because the question says who "I" is. The choice is a `Narration` in the profile.
3. `Takes` picks the voice sample. `VoiceMaker` makes one when there is none, copies one from someone else, or
   imports a part of an audio file. `RecordingReader` converts the file with `ffmpeg`, `Recording` gives the levels for the
   picture (`WaveStrip`) and cuts the part, and `SampleRange` has the limits.
4. Each line is spoken in the voice of its sample, and saved with a hash of the sample and the words.
5. `Wave` cuts the silence, gives all lines the same level, and joins them to a WAV file. For another type of the settings, `AudioConverter` makes the file with
   `ffmpeg`; if the program is missing, the run stops before the first step.

Each of the two speech models has its own provider of `ait-cli-tts`, which the user chooses (`SpeechServers`). `SpeechHost` gives the
endpoint for a job. For a server that TTS Server Manager manages, it also reads the address from the list and starts the server. A
graphics card has room for one model, so a start stops the other server, and only one job at a time can reserve the host.

The Ollama of this computer needs the same card. `GraphicsCard` decides if the app can control it, and `ModelServer.SharesCard` and
`SpeechServers.TextModel` carry that choice to a job. `SpeechHost` then unloads the text model before a start, and `SharedCardModel` stops the
speech servers before a question. Each new job that asks the text model must use `SharedCardModel`, and hold `SpeechHost.ReserveFor`.

## A result that is late

A user can refresh while a load still runs. Each load starts a request in `LatestRequest`, and shows its result only if it
is still the latest (`BooksViewModel.ShowBooksAsync`).

## Errors

| Failure | What happens |
|---|---|
| Expected: a service refuses or is away (`Errors.IsExpected`) | The page shows `Errors.Describe` and keeps its rows |
| A file that cannot be saved (`Errors.IsFileError`) | The page says so; a settings file only goes to the log |
| Anything else: a bug | The crash log gets it, and the app ends |

## A new project or reference

Ask the maintainer first. Then add the project, with its test project, to the `.slnx`, to `build/Layers.props` and to
`build/rules/approved-references.txt`; the checks fail until all of them agree.
