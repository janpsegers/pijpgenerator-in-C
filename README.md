# OrganPipeApp

Een Windows Forms applicatie voor het genereren van snijbestanden (SVG) voor orgelpijpen, inclusief automatische rechthoek-packing en Excel-export van pijpdimensies en bin-indices.

---

## Functionaliteit

- Berekening van orgelpijpdimensies op basis van MIDI-nummers
- Generatie van SVG-snijbestanden per pijp of gecombineerd op één canvas
- Automatische rechthoek-packing met keuze uit Binary Tree of Skyline algoritme
- Export van pijpdimensies naar Excel
- Export van bin-index (welk onderdeel zit in welke snijfile) naar Excel

---

## Vereisten

- Windows 10 of hoger
- .NET 6.0 of hoger
- Visual Studio 2022 of hoger

---

## NuGet-pakketten

### EPPlus
**Versie:** 7.x  
**Gebruik:** Aanmaken van Excel-bestanden (`.xlsx`) voor pijpdimensies en bin-index.  
**Website:** https://epplussoftware.com  
**Licentie:** Polyform Noncommercial License 1.0.0  

> EPPlus is gratis voor niet-commercieel gebruik. Voor commercieel gebruik is een betaalde licentie vereist.  
> Zie: https://epplussoftware.com/en/Home/LgplToPolyform  
> De aanroep `ExcelPackage.License.SetNonCommercialOrganization(...)` in de code bevestigt het niet-commerciële gebruik.

---

## Licentie

Copyright (c) 2025

Deze software is vrij te gebruiken voor niet-commerciële doeleinden.  
Commercieel gebruik is niet toegestaan zonder uitdrukkelijke schriftelijke toestemming van de auteur.

Voor vragen over licenties: neem contact op met de auteur.

---

## Gebruikte open standaarden

- **SVG (Scalable Vector Graphics):** W3C standaard, https://www.w3.org/TR/SVG/  
- **OOXML / .xlsx:** ISO/IEC 29500 open standaard voor spreadsheetbestanden

---

## Projectstructuur

| Bestand | Beschrijving |
|---|---|
| `OrganPipeForm.cs` | Hoofdformulier, UI en generatie-logica |
| `OrganPipeForm.Designer.cs` | Automatisch gegenereerde UI-definitie |
| `OrganPipe.cs` | Berekening van pijpdimensies |
| `OrganPipeGenerator.cs` | Generatie van SVG-snijbestanden |
| `RectanglePacker.cs` | Rechthoek-packing algoritmen (Binary Tree + Skyline) |
| `PipeDimensionsExporter.cs` | Excel-export van pijpdimensies |
| `BinIndexExporter.cs` | Excel-export van bin-index |
| `AppLogger.cs` | Globale logger |

---

## Derde partij licenties (volledig)

### Polyform Noncommercial License 1.0.0 (EPPlus)

Copyright (c) EPPlus Software AB

Permission is hereby granted, free of charge, to any person obtaining a copy of this software for **noncommercial purposes** only, subject to the following conditions:

- The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
- **Commercial use is not permitted** under this license.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND.  
Full license text: https://polyformproject.org/licenses/noncommercial/1.0.0/
