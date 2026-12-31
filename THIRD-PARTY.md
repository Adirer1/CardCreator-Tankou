# Third-party components

Tankou's own source carries no licence, so it may be read but not reused. The
components below are other people's work, and their licences stand whatever
Tankou's own code is under. Some are shipped inside the app, which is what
creates an attribution obligation; others are build-time or developer-only.

Licences were read from the packages actually referenced by the project rather
than from memory. Versions are those in `Tankou.csproj` and
`Tankou.Core.csproj`.

## Shipped inside the app

### Morphological analyser

**LibNMeCab** 0.10.2 and **LibNMeCab.IpaDicBin** 0.10.0, by Tsuyoshi Komuta.
<https://github.com/komutan/NMeCab>

Licensed **GPL-2.0-or-later OR LGPL-2.1-or-later**, at the user's choice.
Tankou relies on the LGPL option. LGPL permits a differently licensed
application to use the library, but it attaches conditions to distributing the
result, including making the library's own source available and allowing a user
to replace it with a modified version. **These obligations are not satisfied by
this file alone** and need settling before any public release.

A C# port of MeCab. Note that MeCab itself is tri-licensed and includes a BSD
option; this port does not, so the BSD option is not available here.

### Dictionary data for the analyser

**IPADIC**, Copyright 2000, 2001, 2002, 2003 Nara Institute of Science and
Technology (NAIST). All Rights Reserved. Shipped as part of
LibNMeCab.IpaDicBin.

IPADIC's terms require its copyright notice and warranty disclaimer to be
reproduced with any copy, original or modified. A large portion of its entries
originate from **ICOT Free Software**, whose conditions apply to the dictionary
as well. The full notice is the `COPYING` file inside the
`LibNMeCab.IpaDicBin` package and must be reproduced verbatim where the app
shows its licences.

### Text recognition and translation

**Xamarin.Google.MLKit.TextRecognition.Japanese** and
**Xamarin.Google.MLKit.Translate**.

The Microsoft bindings are **MIT**, Copyright (c) .NET Foundation
Contributors. The underlying **Google ML Kit** libraries they bind are
governed separately by Google's own terms, and the on-device translation models
are downloaded at runtime rather than shipped.

### Framework and UI

- **Microsoft.Maui.Controls** 10.0.130, and the
  **Microsoft.AspNetCore.Components.WebView.Maui** and
  **Microsoft.Extensions.Logging.Debug** packages. MIT, .NET Foundation.
- **Xamarin.AndroidX.\*** bindings. MIT AND Apache-2.0.
- **DrawnUi.Maui.Camera** 1.10.6.61. MIT.
- **MudBlazor** 9.12.0. MIT.

## Interoperates with, not bundled

**AnkiDroid**. Tankou writes cards through AnkiDroid's content provider. No
AnkiDroid code is included in Tankou.

## Planned, not yet shipped

**JMdict**, by the Electronic Dictionary Research and Development Group
(EDRDG), and **jmdict-simplified**. Both **CC BY-SA 4.0**.

Once added, an EDRDG credit is required where the app shows its licences.
ShareAlike reaches any file derived from JMdict, including the SQLite database
Tankou will build from it, which must therefore stay shareable on the same
terms. It does not reach Tankou's own code, which is a separate work.
