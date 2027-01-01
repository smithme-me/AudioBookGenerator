# User guide

This guide goes from a book file to an audiobook. The project in the pictures, *The Tidewatch Tales*, is invented.
The first 4 parts are the steps, and the parts after them describe each function in full.

1. [Prepare the app](#1-prepare-the-app)
2. [Books: add your books](#2-books-add-your-books)
3. [Characters: find them and give them voices](#3-characters-find-them-and-give-them-voices)
4. [Audio: make the audiobook](#4-audio-make-the-audiobook)

Each function in full:

- [More about books](#more-about-books)
- [More about characters](#more-about-characters): the list, the profile, personas and the timeline
- [More about voices](#more-about-voices): the 4 sources, and how to customize a sample
- [More about audio](#more-about-audio): the graph, the narrator, rephrases and the types of files
- [The files of a project](#the-files-of-a-project)
- [The text model](#the-text-model)
- [The speech servers](#the-speech-servers)
- [ffmpeg](#ffmpeg)
- [The settings](#the-settings)
- [The command line](#the-command-line)

## 1. Prepare the app

Press the gear at the top right to open the settings.

![The settings with the tab Text model, a provider, its address and a model](images/settings.png)

1. On the tab **Text model**, choose a provider and a model. This model reads your books and finds who speaks. Type a prompt below
   **Test the model** to see if it answers.
2. On the tab **Speech**, choose the server that makes the voices and the server that speaks the book. To run them on your own
   computer, press **Open TTS.ServerManager** and make them there ([The speech servers](#the-speech-servers)).
3. On the tab **Audio**, choose the type of the files. WAV always works. The other types are smaller and need
   [ffmpeg](#ffmpeg).
4. Press **Close**. Each change is saved at once.

Then press the plus at the top left to make a project. Use one project for one story or one series, because its books share their
characters.

## 2. Books: add your books

![The Books page with two books, and the chapters of the selected book at the right](images/books.png)

1. Press **Add**, or drop the files on the page. The app reads EPUB, PDF, MOBI, ODT, TXT and HTML.
2. Type the title of each book. The app cuts the book into one text file for each chapter.
3. Click a book to select it. The panel at the right shows its chapters and their lengths.
4. Click a chapter to open its text in your editor, for example to delete a list of contents. Press F5 in the app after that.
5. Press the people button in the panel to look for the characters of the selected books.

## 3. Characters: find them and give them voices

### Find the characters

![The list From books, with a check box, a count and two buttons for each character](images/find-characters.png)

1. Press **Find characters**. The app lists the names in the books. This takes a few minutes for each book.
2. Check the characters that you want. **Added** marks those that have a profile.
3. If one character is in the list twice, press the merge button in its row and choose the other name.
4. Press **Add selected**. The text model reads the parts about these characters and writes their profiles.

You can come back to this list with **From books** at the left. **New** makes a character without a book.

### Correct a profile

![The profile of Mara Venn, with her two personas in the list at the left](images/characters.png)

Click a name to open the profile, and change what is not correct. Each change is saved, and a later run keeps it.

A character can have personas, such as **Child** and **Captain** here. Right-click a character to add one. A persona has only what is
different from the character, and it can have its own voice. The speaker icon marks who has a voice sample.

### Make a voice

Open the tab **Voice**.

![The tab Voice with a description, the words to say, and two samples](images/voice.png)

1. Choose the **Source** of the voice:

   | Source | What you do |
   |---|---|
   | **Manual** | Write a description of the voice |
   | **Guided** | Set the gender, the age and the qualities with a form and a chart |
   | **Import** | Take the voice from an audio file. Use only a voice that you have permission to copy |
   | **Copy** | Take the voice of another character |

2. For **Manual** and **Guided**, press **Create**. Each press makes a new sample. **Import** and **Copy** have their own buttons.
3. Press the play button of a sample to hear it.
4. Press **Use** beside the sample that you like. **Used** marks the one that speaks the book.

The sliders button of a sample opens its pace, volume and pauses. **Preview** plays your change, and **Save as new sample** keeps it.

With **Guided**, drag the points of the chart or the sliders, and the app writes the description:

![The source Guided, with a chart of nine qualities and a slider for each](images/voice-guided.png)

You can leave out this step. A character without a voice gets one when you make the audio.

### See the story

The tab **Timeline** shows what happens to the character in each chapter, and the personas there. Click a line to change it.

![The timeline of Mara Venn, with a line for each chapter of the two books](images/timeline.png)

## 4. Audio: make the audiobook

![The Audio page: the chapters from top to bottom, and a line for each speaker](images/audio.png)

Each line beside the chapters is a speaker:

- A line with a color has a voice. A grey, dotted line has none yet.
- A small point shows that the character is in the chapter.
- The large point is on the line of the one who tells the chapter.

To make the audio:

1. Click a chapter to select it. Hold Ctrl to add another one, or Shift to select all chapters up to it. Start with one chapter.
2. To let a character tell the chapter, press **Choose narrator**.
3. Press **Make audio**. The first start of a speech server takes some minutes. You can stop the run, and the next one
   continues there.
4. Press the play button beside the chapter to open the file in your audio player.
5. If a voice is not right, change it on the **Characters** page and press **Make audio** again. The app speaks only the lines that
   changed.
6. If a word sounds wrong, press **Rephrases** and write how the voices must say it.
7. When the chapter is good, select the others and press **Make audio**.

The files are in the folder of the project, in `Books`, then the book, then `Audio`. The folder button at the top opens the project.

## More about books

A PDF must have text, not only pictures of pages. Save a MOBI with copy protection or in the newer format as EPUB first.

Click a book to select it, and click it again to leave it out. Shift and a click selects all books from the last one that you
selected. The panel at the right shows the chapters of the selected books: click the title of a book to hide its chapters,
or click a chapter to open its text file in your editor. The icons above them open the folders of the selected books, or
delete the books. Right-click a book to do this with only that book.

F5 reads the files of the project again, for example after you change a chapter file in an editor.

The text of the chapters goes to the providers and servers that you choose in the settings, and to no other place.

## More about characters

### The list From books

The people icon on the **Books** page goes to the **Characters** page, where **From books** opens the same list later. To read only
some books or chapters, click the book icon beside **Add selected**, and check them in the drawer.

If the list gives a character the name of somebody else, right-click the character and choose **Separate**. The circular arrow
beside **Add selected** finds the characters again, and does not keep what you merged or separated.

**Add selected** reads only the parts about the characters that you checked. The plus beside a character adds only that one. You can
stop at any time; the next run continues there. A later run keeps your changes to a profile and only fills in empty fields.

A character that the book seldom names can be missing from the list. **Read every word** finds these too, but the model
needs hours for a long book.

### The tabs of a profile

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

## More about voices

The **Voice** tab of a profile has the samples of the voice; the one with the mark **Used** speaks the book. A persona can have its
own. **Source** has 4 ways to make the next sample: **Manual**, **Guided**, **Import** and **Copy**.
Another choice there changes no sample.

### Manual and Guided

**Manual** has a description of the voice. Change it, press **Create**, and listen. Each sample is a new voice.

**Guided** shows the voice by its parts: who speaks, the gender, the age, the mood, the accent, and 9 qualities on a chart.
Drag a point of the chart, or use the sliders, and the app writes the description. A quality in the middle is not in the
description. **Manual** shows the same text. If you change it there, the guide replaces it only after you press
**Replace**.

The text model fills in the guide for each character. A profile from an older version has no chart yet: the next run on
its book writes that profile again, once. The texts of a profile that you changed stay as they are.

### The samples

**Says** has the words of the next sample, and of **Preview** ([Customize a sample](#customize-a-sample)). **Standard text** puts the first words back, and **Rainbow
Passage** is a known text with a wide range of English sounds. The book can take over the mood of the sample, so the standard text
of the narrator is calm.

Each sample shows its seed, the number that the voice came from. Press it to put it in the **Seed** box. The same seed,
description and words give the same voice again. An empty box gives a new seed each time. **Delete unused samples** keeps only the
sample with the mark **Used**.

### Import and Copy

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

### Customize a sample

The sliders button of a sample opens a drawer to customize it: the pace and volume, the pauses after its lines, the longest
piece that it says at one time, and its language. The sample itself does not change:

1. Change the settings. The arrow button (**Standard settings**) puts the standard values back.
2. Press the speaker button (**Preview**), which says the words of **Says** with these settings.
3. When you like the sound, press **Save as new sample**. The book uses the new sample, and **Play** plays the sound that you
   heard. The button works only after you heard the settings that the drawer shows.

**Copy the style of the sample** is on at first: the book takes over the speed and the mood of the sample. Without it, only
the voice comes from the sample, and the text decides the rest. The voice can then be less like the sample.

After a change to another sample, the next run speaks the lines of this voice again.

## More about audio

### What a run does

On the **Audio** page, select chapters and press **Make audio**. For each chapter the app makes one audio file:

1. The text model finds who says each quote. The words always come from the chapter file.
2. Each speaker without a sample gets one. People without a profile speak as **Other man** or **Other woman**, and the
   **Narrator** reads the rest, or the character that you choose ([The narrator](#the-narrator)).
3. The speech model speaks each line in the voice of its speaker, and the app joins the lines.

### The graph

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

### The narrator

The **Narrator**, **Other man** and **Other woman** have their voices on the **Characters** page, as each character has. The narrator gets its profile when
you first open the **Audio** page, and the other two with the first audio that needs them.

The button **Choose narrator**, or a right click in the graph, sets who tells the selected chapters:

- **Narrator** is a voice of its own, for a story without a teller. It comes with the app, so each project has it.
- A character tells each chapter as the persona that it has there. So the voice changes with the timeline of the character.
- A persona, such as an old man who tells about his youth, tells all these chapters. In the quotes, the character still
  speaks as the persona of the chapter.

Each chapter shows its narrator. A chapter has one narrator from its start to its end.

### Rephrases

The button **Rephrases** opens a drawer for the words that the voices say wrong. Each line has the words **In the book** and
how to write them for the speech model, **Spoken as**: `Tynes` and `Tines`. The list is for all voices of the project:

- Only whole words change, also in a phrase such as `lead pipe`. The longest phrase wins.
- With a capital letter, only the words with that capital letter change, so `Job` leaves `job` as it is.
- The files of the book and the profiles keep their spelling. The next run speaks only the lines with these words again.
- To try a spelling, write a sentence in **Says** on the **Voice** tab, open the sliders of a sample and press **Preview**.

### The types of audio files

The files are WAV, which needs about 170 MB for each hour. For smaller files, choose MP3, M4A, FLAC or OPUS in the settings, on the
tab **Audio**. These also have the title of the chapter and of the book. They need [ffmpeg](#ffmpeg). A new
type is for the next run, which does not speak the lines again.

## The files of a project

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

The spoken lines stay in `Speech` in the data folder of the app ([The settings](#the-settings)), about 3 GB for a long book, so that a
later run speaks only what changed. You can delete them.

## The text model

The app sends its questions with `ait-cli-llm` of [AiTaskCli](https://github.com/smithme-me/AiTaskCli), which comes with the app.
Choose the provider in the settings:

- **ollama** is your own server. Leave the address empty for the Ollama on this computer, or type the address of another one. Press
  **Connect**. An empty address also follows the variable `OLLAMA_HOST`, as the command `ollama` does.
- **anthropic**, **openai**, **openrouter** and **google** need an API key. Press the key button, paste the key and save it. These providers
  can ask money for each request, and a book needs many.

The key goes to the key store of the OS, and never to the settings of the app. Without a name it is the default key of the provider, which
all programs that use AiTaskCli share. To give this app its own key, type a name too, such as `audiobooks`. To use a key that is already
saved with a name, type only the name; an empty name goes back to the default key. The text model and each speech server have their own
choice, so they can use different keys of one provider.

Choose a model from the list, or type its name, for example when the server is off. A list of more than 10 models has a search. The app
keeps the last model of each provider.

**Test the model** sends a prompt of yours to the model, and shows the answer. A provider on the internet can ask money for it.

### How much the model thinks

The tab **Thinking**, below **Text model**, has a level for each job of the text model. The levels are the same for all providers:

| Job | When |
|---|---|
| **Find characters** | The button with this name, which lists the names in the books |
| **Read about a character** | **Add selected** reads the parts about each character |
| **Read every word** | The option with this name reads the whole text |
| **Write a profile** | After the app read a book, also for the personas |
| **Find who speaks** | The first audio of a chapter |
| **Test the model** | Your own prompt |

- **Model default** is the level at first: the app sends no level, and the model decides.
- **Minimal** is as little as the provider permits. Ollama then does not think, but **anthropic** has no level below **Low**.
- **Low**, **Medium** and **High** can give better answers, but take more time, and more money at a provider on the internet.

A book needs many questions of the job **Read about a character**, so its level changes the time the most. A model of Ollama that cannot
think works with each level, but then the level changes nothing. `ollama show` lists `thinking` for a model that can.

### One graphics card for Ollama and the speech servers

Most graphics cards have no room for a text model beside a speech model. With an empty address, the option **Share the graphics card
with the speech servers** shows below it, and it is on at first. Ollama and the servers that the app starts with TTS Server Manager then
take turns:

- Before the app starts a speech server, it unloads the text model with `ollama stop`. Ollama stays on, and loads the model again for
  the next question.
- Before the app asks the text model, it stops the speech server that it started. The next speech job then waits 1 to 3 minutes for a
  new start. A chapter with a saved script needs no question, so the speech server stays on.
- A job of the text model and a job of the speech model cannot run at the same time.

Turn the option off if your card has room for both, or if `OLLAMA_HOST` is another computer. It has no effect for a cloud model of Ollama,
such as `glm-5.2:cloud`, or if TTS Server Manager manages none of your speech servers. The app unloads only its own text model, so a model of
another program stays on the card.

If you used an older version, the address can still be `http://localhost:11434`. Clear it to see the option.

### Questions to the model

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
most graphics cards have room for one model. Ollama can also
[share the card](#one-graphics-card-for-ollama-and-the-speech-servers). A start takes 1 to 3 minutes, and the first one also downloads about 5 GB. While the app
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

## The settings

The gear at the top right opens the settings: the text model and how much it thinks, the speech servers, the type of the audio files, the library
folder and the look of the app.
The accent color is the OS color until you turn off "System accent color". The transparency needs transparency
effects in the OS. The app keeps the choices in `settings.json`:

- Windows: `%LOCALAPPDATA%\AudioBookGenerator\`
- macOS: `~/Library/Application Support/AudioBookGenerator/`
- Linux: `~/.local/share/AudioBookGenerator/`

Errors that the app did not expect go to `Logs` in the same folder, one file for each day.

## The command line

`AudioBookGenerator.CLI` makes the same chapter files without the app:

```
AudioBookGenerator.CLI "Stone Lantern.epub"                                    shows the chapters and writes nothing
AudioBookGenerator.CLI "Stone Lantern.epub" --project "The Lanterns"         writes the files
```

`--title` sets the title of the book, and `--library` another library folder. A book that the project has is never replaced.
