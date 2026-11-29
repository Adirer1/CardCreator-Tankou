Work in progress: A personal project of an app that uses the Google ML Kit OCR to identify foreign words, fetches translation and pronunciation for them, and creates an Anki card for them on demand.

## Progress

The live camera runs on-device OCR (Google ML Kit, Japanese) on every frame it
can keep up with, and draws a box around the text it reads. Newest first.

**Boxes that follow the text.** Each line gets its own four-cornered box built
from the recognizer's corner points, so the outline leans with the page instead
of staying upright.

![Tilted boxes following vertical Japanese text on a manga page](docs/tiltedboxes.gif)

**First boxes on screen.** One upright box per block of text.

![Boxes drawn around Japanese text in the live camera view](docs/progress.gif)
