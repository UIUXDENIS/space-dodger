# Space Dodger

Joc arcade: ferești nava de asteroizi și aduni stele. Cu cât scorul crește, cu atât asteroizii vin mai repede.

**[Joacă în browser](https://uiuxdenis.github.io/space-dodger/)**

<img src="captura.png" alt="Nava din Space Dodger printre asteroizi și stele" width="360">

## Cum se joacă

- Pe calculator: săgețile sau tastele A și D.
- Pe telefon: ții apăsat în stânga sau în dreapta ecranului.
- Un asteroid evitat aduce 1 punct, o stea aduce 10. Ai 3 vieți.

## Două versiuni

| Versiune | Tehnologii | Unde se păstrează scorurile |
|---|---|---|
| Originalul pentru Windows, în `csharp/` | C#, Windows Forms, SQL Server | Tabelele `Players` și `Scores` |
| Versiunea web, în `index.html` și `joc.js` | JavaScript, Canvas | În browserul în care joci |

## Pornirea versiunii C#

Ai nevoie de Windows, .NET 10 SDK și SQL Server Express.

1. Deschide `csharp/SpaceDodger.sln` în Visual Studio.
2. În `Database.cs`, pune numele serverului tău în constanta `Server`.
3. Apasă F5. Jocul creează singur baza de date și tabelele.

Fără conexiune la baza de date, jocul pornește, dar nu salvează scorurile.

## Autor

Denis Stici
