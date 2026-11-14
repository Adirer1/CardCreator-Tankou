Work in progress: A personal project of an app that uses the Google ML Kit OCR to identify foreign words, fetches translation and pronunciation for them, and creates an Anki card for them on demand.

## Progress

The live camera runs on-device OCR (Google ML Kit, Japanese) on every frame it
can keep up with, and draws a box around each block of text it reads.

![Boxes drawn around Japanese text in the live camera view](docs/progress.gif)
