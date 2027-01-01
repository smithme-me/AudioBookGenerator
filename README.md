# Audio Book Generator

Character profiles for books. A text model reads a book and writes a profile for each character, with the quotes that prove it;
you can also write a profile yourself. Each profile has a voice description for a speech model and a prompt for an image model.

.NET 10, Avalonia, native AOT. Windows, macOS and Linux.

## The programs that the app uses

The app does not talk to a text model or a speech model itself. It starts the programs of two other projects, which are separate
packages under the MIT license and come with the app:

| Package | For |
|---|---|
| [AiTaskCli](https://github.com/smithme-me/AiTaskCli) (`Smithme.AiTaskCli`) | Sends the questions to the text model and the lines to the speech model, and saves the API keys in the key store of the OS ([The text model](#the-text-model)) |
| [TTS Server Manager](https://github.com/smithme-me/TTS.ServerManager) (`Smithme.TTS.ServerManager`) | Installs, starts and stops the speech servers on your computer ([The speech servers](#the-speech-servers)) |

Keep their files beside the app: without them it cannot read a book for characters or make audio.

## Use

[docs/user-guide.md](docs/user-guide.md) shows the way from a book to an audiobook, with pictures.

1. Open the settings at the top right, and choose a text model ([The text model](#the-text-model)).
2. Make a project with the plus at the top left: one series, or one story.
3. On the **Books** page, press **Add**, or drop the files on the page: EPUB, PDF, MOBI, ODT, TXT or HTML, one or
   more at a time. The app asks for the title of each book, and cuts it into one text file for each chapter.
   A PDF must have text, not only pictures of pages. Save a MOBI with copy protection or in the newer format as EPUB first.
   Click a book to select it, and click it again to leave it out. Shift and a click selects all books from the last one that you
   selected. The panel at the right shows the chapters of the selected books: click the title of a book to hide its chapters,
   or click a chapter to open its text file in your editor. The icons above them open the folders of the selected books, or
   delete the books. Right-click a book to do this with only that book.
4. Select the books that you want, and press the people icon in the panel.
   This goes to the **Characters** page, where **From books** opens the same list later. Press **Find characters**: the app makes one list of the characters that the
   books name. This takes a few minutes for each book. To read only some books or chapters, click the book icon
   beside **Add selected**, and check them in the drawer.
   If the list has one character twice, press the merge icon beside it and choose the other name. If it gives a character the name of
   somebody else, right-click the character and choose **Separate**. The circular
   arrow beside **Add selected** finds the characters again, without these changes.
5. Check the characters that you want, and press **Add selected**, or press the plus beside one character. The model
   reads only the parts about these characters. You can stop at any time; the next run continues there.
6. Correct the profiles. A later run keeps your changes and only fills in empty fields.

You do not need a book: **New** on the **Characters** page makes a character yourself.

A character that the book seldom names can be missing from the list. **Read every word** finds these too, but the model
needs hours for a long book.

F5 reads the files of the project again, for example after you change a chapter file in an editor.

The text of the chapters goes to the providers and servers that you choose in the settings, and to no other place.

### The profile

| Tab | What it has |
|---|---|
| Identity | The names, who the character is, the personality, and your notes |
| Appearance | What a camera sees, and the image prompt. The prompt follows the fields until you change it |
| Voice | The description of the voice, and its samples |
| Timeline | What happens to the character, from top to bottom |

### Personas and the timeline

A character can have **personas**: stages of life, such as a child and an adult, or sides, such as a split personality. They
are all parts of one character. A persona has only the texts that are different; the character gives the others.

The list of characters is a tree, with the personas below their character. They are hidden until you click the arrow of the
character. Right-click a character to add a persona, and a persona to rename or delete it. **Collapse all** in both menus hides
the personas of all characters again. Click a name to see its profile. A speaker icon marks each character and persona with a
voice sample of its own.

The **timeline** of a character has a line for each chapter, with the start of what happens there and the personas in it. Click
the line to open it. Then you can read and change the text, delete it, add your own, and click a persona to put it in the
chapter or take it out. **Add selected** makes a text for each chapter with the character. Point between two lines and click the
plus to add an event there. The chapters are in the order of the books.

**Add selected** fills in the personas. After you change them, a later run keeps your version and adds only what is new.

### Files

```
Documents/Audio Book Generator/              the library; change the folder in the settings
  The Lanterns/                       a project
    Books/
      01 - Stone Lantern/
        02 - PART ONE EMBERS - Chapter 1.txt
        Analysis/                       what the model read; delete it to start again
        Scripts/                        who says what in each chapter
        Audio/                          one audio file for each chapter
    timeline.json                       the events that you put on the timeline
    rephrases.json                      the words that the voices say in another spelling
    Characters/
      Malin/
        profile.json                    the profile; other files can go beside it
        Voices/                         the voice samples
```

The spoken lines stay in `Speech` in the data folder of the app (Settings, below), about 3 GB for a long book, so that a
later run speaks only what changed. You can delete them.

### Voices and the audiobook

The **Voice** tab of a profile has the samples of the voice; the one with the mark **Used** speaks the book. A persona can have its
own. **Source** has 4 ways to make the next sample: **Manual**, **Guided**, **Import** and **Copy**.
Another choice there changes no sample.

**Manual** has a description of the voice. Change it, press **Create**, and listen. Each sample is a new voice.

**Guided** shows the voice by its parts: who speaks, the gender, the age, the mood, the accent, and 9 qualities on a chart.
Drag a point of the chart, or use the sliders, and the app writes the description. A quality in the middle is not in the
description. **Manual** shows the same text. If you change it there, the guide replaces it only after you press
**Replace**.

The text model fills in the guide for each character. A profile from an older version has no chart yet: the next run on
its book writes that profile again, once. The texts of a profile that you changed stay as they are.

**Says** has the words of the next sample, and of **Preview** (below). **Standard text** puts the first words back, and **Rainbow
Passage** is a known text with a wide range of English sounds. The book can take over the mood of the sample, so the standard text
of the narrator is calm.

Each sample shows its seed, the number that the voice came from. Press it to put it in the **Seed** box. The same seed,
description and words give the same voice again. An empty box gives a new seed each time. **Delete unused samples** keeps only the
sample with the mark **Used**.

**Import** makes a sample from a part of an audio file. Press **Browse**: MP3, WAV, M4A, AAC, FLAC, OGG, OPUS or WMA.
[ffmpeg](#ffmpeg) must be installed for it; without it the app reads only WAV files of 16 bits. The dialog shows the sound of the first 10
minutes:

1. Mark 3 to 30 seconds of one voice without music. Drag an end of the marked part or the part itself, or type the start and the
   end. The mouse wheel zooms. The scroll bar, or Shift with the wheel, then moves the view. The play button plays
   the marked part.
2. Type exactly what the marked part says, because the speech model needs the words to copy the style. Without them, the book
   takes over only the voice.
3. Press **Import**.

Use only a voice that you have permission to copy.

**Copy** lists the samples of the other personas and characters. Listen to them, and press **Copy** to add
one to this profile. The two then speak with the same voice, also after you delete the first sample.

The sliders button of a sample opens a drawer to customize it: the pace and volume, the pauses after its lines, the longest
piece that it says at one time, and its language. The sample itself does not change:

1. Change the settings. The arrow button (**Standard settings**) puts the standard values back.
2. Press the speaker button (**Preview**), which says the words of **Says** with these settings.
3. When you like the sound, press **Save as new sample**. The book uses the new sample, and **Play** plays the sound that you
   heard. The button works only after you heard the settings that the drawer shows.

**Copy the style of the sample** is on at first: the book takes over the speed and the mood of the sample. Without it, only
the voice comes from the sample, and the text decides the rest. The voice can then be less like the sample.

After a change to another sample, the next run speaks the lines of this voice again.

On the **Audio** page, select chapters and press **Make audio**. For each chapter the app makes one audio file:

1. The text model finds who says each quote. The words always come from the chapter file.
2. Each speaker without a sample gets one. People without a profile speak as **Other man** or **Other woman**, and the
   **Narrator** reads the rest, or the character that you choose (below).
3. The speech model speaks each line in the voice of its speaker, and the app joins the lines.

The page is a graph with all chapters from top to bottom. Each speaker has a line beside the titles. A line with a
color is a speaker with a voice sample. A grey, dotted line is a character without one:

- The small points show the chapters that the character is in.
- The thick path goes through the large point of each chapter, which is on the line of the one that tells it.
- A click selects a chapter, and the next click deselects it. Hold Ctrl to add a chapter, or Shift to select all chapters up
  to it. The title of a book selects its chapters. The arrow beside the title hides them.
- A click on a line opens a card: the name, the voice, and the number of chapters. Its buttons open the profile of the
  character, or **From books** with only this character checked, where the text model writes a profile.
- The bar below the lines, or Shift with the mouse wheel, moves the lines sideways. The titles stay in their place.
- The button **Add characters** in the toolbar opens **From books** with only the characters of the graph checked.
- The tip of a chapter lists who is in it, with a voice and without one.
- The list **All speakers** hides and shows lines, for one speaker or for all with or without a voice. The search
  finds a name in the list. A chapter whose narrator is hidden has no large point.

In that list, the slider has two handles, and only the characters between them show, with a voice or without one. The bars
show the level of a character, and a click on a level below the slider shows only that level. At first the speakers with a
voice and the highest level show. The narrator always stays, because the books have no number for it.

| Level | Uses of the name, compared with the most named character | Chapters |
|---|---|---|
| Main | 15% or more | 10% or more |
| Side | 3% or more | 3% or more |
| Minor | Fewer | More than 1 |
| One-off | Any number | 1 |

The first row that fits gives the level. The characters without a profile come from **From books** on the **Characters** page. Press **Find characters** there first.

The **Narrator**, **Other man** and **Other woman** have their voices on the **Characters** page, as each character has. The narrator gets its profile when
you first open the **Audio** page, and the other two with the first audio that needs them.

The button **Choose narrator**, or a right click in the graph, sets who tells the selected chapters:

- **Narrator** is a voice of its own, for a story without a teller. It comes with the app, so each project has it.
- A character tells each chapter as the persona that it has there. So the voice changes with the timeline of the character.
- A persona, such as an old man who tells about his youth, tells all these chapters. In the quotes, the character still
  speaks as the persona of the chapter.

Each chapter shows its narrator. A chapter has one narrator from its start to its end.

The button **Rephrases** opens a drawer for the words that the voices say wrong. Each line has the words **In the book** and
how to write them for the speech model, **Spoken as**: `Tynes` and `Tines`. The list is for all voices of the project:

- Only whole words change, also in a phrase such as `lead pipe`. The longest phrase wins.
- With a capital letter, only the words with that capital letter change, so `Job` leaves `job` as it is.
- The files of the book and the profiles keep their spelling. The next run speaks only the lines with these words again.
- To try a spelling, write a sentence in **Says** on the **Voice** tab, open the sliders of a sample and press **Preview**.

Start with one chapter, and correct the voices after it. The next run speaks only the lines with a new voice or a new text.

The voices need two speech servers ([The speech servers](#the-speech-servers)).

The files are WAV, which needs about 170 MB for each hour. For smaller files, choose MP3, M4A, FLAC or OPUS in the settings, on the
tab **Audio**. These also have the title of the chapter and of the book. They need [ffmpeg](#ffmpeg). A new
type is for the next run, which does not speak the lines again.

### The command line

`AudioBookGenerator.CLI` makes the same chapter files without the app:

```
AudioBookGenerator.CLI "Stone Lantern.epub"                                    shows the chapters and writes nothing
AudioBookGenerator.CLI "Stone Lantern.epub" --project "The Lanterns"         writes the files
```

`--title` sets the title of the book, and `--library` another library folder. A book that the project has is never replaced.

## The text model

The app sends its questions with `ait-cli-llm` of [AiTaskCli](https://github.com/smithme-me/AiTaskCli), which comes with the app.
Choose the provider in the settings:

- **ollama** is your own server. Type its address and press **Connect**.
- **anthropic**, **openai**, **openrouter** and **google** need an API key. Press the key button, paste the key and save it. These providers
  can ask money for each request, and a book needs many.

The key goes to the key store of the OS, and never to the settings of the app. Without a name it is the default key of the provider, which
all programs that use AiTaskCli share. To give this app its own key, type a name too, such as `audiobooks`. To use a key that is already
saved with a name, type only the name; an empty name goes back to the default key. The text model and each speech server have their own
choice, so they can use different keys of one provider.

Choose a model from the list, or type its name, for example when the server is off. A list of more than 10 models has a search. The app
keeps the last model of each provider.

**Test the model** sends a prompt of yours to the model, and shows the answer. A provider on the internet can ask money for it.

Each question has a JSON schema. If the answer does not match it, the tool asks again, 5 times at most.

## The speech servers

The app speaks with [Qwen3-TTS](https://huggingface.co/Qwen) on [vLLM-Omni](https://github.com/vllm-project/vllm-omni), and sends each line
with `ait-cli-tts` of AiTaskCli. On your own computer it needs two servers, because each one has one model:

| Model | For |
|---|---|
| `Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign` | A new voice from a description |
| `Qwen/Qwen3-TTS-12Hz-1.7B-Base` | The lines of a book, in the voice of a sample |

[TTS Server Manager](https://github.com/smithme-me/TTS.ServerManager) comes with the app. It installs the servers on this computer, which
needs an NVIDIA graphics card. In the settings, on the tab **Speech**, press **Open TTS.ServerManager** and make a server for each model.

The same tab has two settings, one for the server that makes the voices and one for the server that speaks the book. Each one has its own
provider of `ait-cli-tts`, as the text model has a provider of `ait-cli-llm`:

- **vllm** is a vLLM-Omni server. **Use TTS.ServerManager to manage server uptime** is on at first: choose a name from the list of
  TTS Server Manager, or type it. An empty field means automatic: the app uses a server that has the model, and prefers one that already
  runs. Turn the option off for a server that always runs, then type its address and press **Connect**. If the server needs a key, save
  one with the key button; the address must then start with `https`.
- **openrouter** is on the internet, and needs an API key. The text and the voice samples go there, and it asks money for each request.
  If your key has a list of permitted models, add the model there. The app sends 2 lines at a time, so a book takes longer.

Most speech models have only the voices of their maker, so the list of models shows only those that can do the job: on `vllm` the two
models above, and on `openrouter` a prompt-driven model such as `qwen/qwen-audio-3.1-tts-next`. The setting of a voice that leaves out
the style of its sample has no effect on a prompt-driven model. No model of `kokoro` can do these jobs.

When TTS Server Manager manages a server, the app starts it for a job, and TTS Server Manager first stops its other servers, because
most graphics cards have room for one model. A start takes 1 to 3 minutes, and the first one also downloads about 5 GB. While the app
uses a server, the tray has the icon of TTS Server Manager. At its end, the app stops only what it started.

## ffmpeg

[ffmpeg](https://ffmpeg.org) is a free program that converts audio. It does not come with the app, and the app works without it:

| Job | Without ffmpeg | With ffmpeg |
|---|---|---|
| The audio of a book | WAV | Also MP3, M4A, FLAC and OPUS |
| The import of a voice sample | WAV files of 16 bits | Also MP3, M4A, AAC, FLAC, OGG, OPUS, WMA and other WAV files |

To install it:

- Windows: `winget install Gyan.FFmpeg`
- macOS: `brew install ffmpeg`, with [Homebrew](https://brew.sh)
- Linux: the package `ffmpeg` of your distribution, such as `sudo apt install ffmpeg`

Or take it from the [download page](https://ffmpeg.org/download.html), and add its folder to the `PATH`. Then start the app again. The
tab **Audio** of the settings shows a message while the app does not find it.

## Build and run

```
dotnet build AudioBookGenerator.slnx
dotnet run --project src/AudioBookGenerator.App
dotnet run --project src/AudioBookGenerator.Cli -- "book.epub"
dotnet test --solution AudioBookGenerator.slnx
dotnet format AudioBookGenerator.slnx --verify-no-changes
```

`pwsh build/Check.ps1` runs all of the checks; `-Full` also runs InspectCode, which takes some minutes
(`dotnet tool restore` installs it).

The build uses the platform project of the OS that it runs on. To build for another OS, set
`-p:AppPlatform=Windows|Mac|Linux` (`build/Platform.targets`).

### Publish

On Windows, use a Visual Studio developer prompt, which has the linker:

```
dotnet publish src/AudioBookGenerator.App -r win-x64 -c Release -o artifacts/publish/AudioBookGenerator
dotnet publish src/AudioBookGenerator.Cli -r win-x64 -c Release -o artifacts/publish/AudioBookGenerator
```

Both programs go to `artifacts/publish/AudioBookGenerator`; the app needs all files of that folder. Delete the folder first for a clean
result. Use `linux-x64` or `osx-arm64` on those systems. [docs/publish.md](docs/publish.md) has the details and the release workflow.

### Coverage

```
dotnet test --solution AudioBookGenerator.slnx -- --coverage --coverage-output-format cobertura
```

## Settings

The gear at the top right opens the settings: the text model, the speech servers, the type of the audio files, the library
folder and the look of the app.
The accent color is the OS color until you turn off "System accent color". The transparency needs transparency
effects in the OS. The app keeps the choices in `settings.json`:

- Windows: `%LOCALAPPDATA%\AudioBookGenerator\`
- macOS: `~/Library/Application Support/AudioBookGenerator/`
- Linux: `~/.local/share/AudioBookGenerator/`

Errors that the app did not expect go to `Logs` in the same folder, one file for each day.

## Change the code

[AGENTS.md](AGENTS.md) has the rules and links the guides.
