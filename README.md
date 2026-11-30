Work in progress: A personal project of an app that uses the Google ML Kit OCR to identify foreign words, fetches translation and pronunciation for them, and creates an Anki card for them on demand.

## Progress

The live camera runs on-device OCR (Google ML Kit, Japanese) on every frame it
can keep up with, and draws a box around the text it reads. Newest first.

**Aim and read.** A ring marks what the camera is pointing at. The sentence
under it is highlighted, and its text appears at the top in reading order:
right to left for vertical Japanese.

![Highlighted Japanese text with its reading shown at the top of the screen](docs/ocrcaptions.gif)

**Boxes that follow the text.** Each line gets its own four-cornered box built
from the recognizer's corner points, so the outline leans with the page instead
of staying upright.

![Tilted boxes following vertical Japanese text on a manga page](docs/tiltedboxes.gif)

**First boxes on screen.** One upright box per block of text.

![Boxes drawn around Japanese text in the live camera view](docs/progress.gif)
