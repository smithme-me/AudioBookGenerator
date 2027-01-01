# User guide

This guide goes from a book file to an audiobook. The project in the pictures, *The Tidewatch Tales*, is invented.
[README.md](../README.md#use) describes each function in full.

1. [Prepare the app](#1-prepare-the-app)
2. [Books: add your books](#2-books-add-your-books)
3. [Characters: find them and give them voices](#3-characters-find-them-and-give-them-voices)
4. [Audio: make the audiobook](#4-audio-make-the-audiobook)

## 1. Prepare the app

Press the gear at the top right to open the settings.

![The settings with the tab Text model, a provider, its address and a model](images/settings.png)

1. On the tab **Text model**, choose a provider and a model. This model reads your books and finds who speaks. Type a prompt below
   **Test the model** to see if it answers.
2. On the tab **Speech**, choose the server that makes the voices and the server that speaks the book. To run them on your own
   computer, press **Open TTS.ServerManager** and make them there ([The speech servers](../README.md#the-speech-servers)).
3. On the tab **Audio**, choose the type of the files. WAV always works. The other types are smaller and need
   [ffmpeg](../README.md#ffmpeg).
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
