# Testdaten

Echte Antworten der Quellen aus dem Spike 0.5 (Riff Williams, Zürichsee). Die Contract Tests lesen sie.

| Ordner | Quelle | Abgerufen |
|---|---|---|
| `alplakes/` | Alplakes: 3D `delft3d-flow`, 1D Simstrat `upperzurich`, Satellit `Zsd_lee` und `chla` | 17.10.2026, 13:06 |
| `alplakes/` (Sentinel-2) | Satellit `Z490` bei Riff Williams, 50 m seewärts (47.2846/8.6080) und 100 m seewärts (47.28432/8.60749), je `window=2`, und `remotesensing/metadata` gekürzt auf Zürichsee, Zugersee, Barone | 19.10.2026 |
| `alplakes/` (Strömung) | 3D `delft3d-flow` Zürichsee bei Riff Williams (47.2849/8.6085) und `mitgcm` Zugersee (47.13/8.49), je 19.10.2026 00:00–24:00 UTC, mit `u` und `v` nach dem Fix von Eawag | 19.10.2026 |
| `alplakes/` (Abdeckung) | `simulations/metadata`, `simulations/1d/metadata`, `remotesensing/metadata` ungekürzt (`metadata-*-20261019.json`) | 19.10.2026, 19:20 |
| `alplakes/` (Sprungschicht) | 3D `mitgcm` Vierwaldstättersee bei Sisikon (46.9538/8.6193), 21.10.2026 06–12 UTC. Warme Oberflächenhaut 0.1–0.3 m, Sprungschicht 15–22 m (`rules-1.6`) | 21.10.2026 |
| `open-meteo/` | ICON-CH1, ICON-DWD (13:06), ICON-CH2 (12:57) | 17.10.2026 |
| `open-meteo/` (gebündelt) | ICON-CH2 an zwei Punkten in einem Call: Riff Williams (47.2849/8.6085) und Zugersee (47.13/8.49) | 19.10.2026, 19:05 |
| `hydro/` | BAFU über existenz.ch, Station 2104 Linth Weesen, Abfluss | 17.10.2026, 13:06 |
| `hydro/` (Flussplätze) | BAFU über existenz.ch, Station 2091 Rhein – Rheinfelden, Abfluss und Pegel, `startdate=2026-10-18`, `enddate=2026-10-20` | 19.10.2026, 15:45 |
| `hydro/` (Vorhersage) | BAFU-Abflussvorhersage `Pqprevi_ICH2_Ctrl_2091.txt` (Rhein – Rheinfelden), ausgegeben 19.10.2026, 07:12 MEWZ, aus dem Anhang der Mail des BAFU | 19.10.2026 |
| `hydro/` (Vorhersage, unkontrolliert) | BAFU-Abflussvorhersage `pqprevi-unofficial/Pqprevi_ICH2_Ctrl_2605.txt` (Verzasca – Lavertezzo), ausgegeben 20.10.2026, 12:56 MEWZ, aus den Rohdaten des lokalen Abfluss-Jobs | 20.10.2026, 14:23 |
| `hydro/` (Temperatur) | BAFU über existenz.ch, Stationen 2091 Rhein – Rheinfelden und 2605 Verzasca – Lavertezzo, `parameters=flow,temperature`, 2605 ohne Temperatur | 19.10.2026, 16:15 |
| `hydro/` (Seepegel) | BAFU über existenz.ch, Stationen 2014 Zürichsee – Schmerikon und 2209 Zürichsee – Zürich, `parameters=height`, `startdate=2026-11-20`, `enddate=2026-11-22`; Statistik «Jahresverlauf» der Station 2209 von hydrodaten.admin.ch (`p_annual`) | 21.11.2026, 08:15 |
| `susv/` | SUSV, Karten aller fünf Themen in `de`, `fr` und `it` (`POST /{lang}/api/v1/map-result`) und die Detailseite «Arth, Tauchplatz Strick» (49178) in `de` und `fr`. In den Detailseiten sind E-Mail-Adresse, Telefonnummer und Postadresse des Verbands durch Platzhalter ersetzt | 26.11.2026, 07:45 |
| `susv/` (Füllstationen) | SUSV, Karte «Füllstationen» (Filter 15726) in `de`, `fr` und `it` (`POST /{lang}/api/v1/map-result`). E-Mail-Adressen, Telefonnummern, Links auf Bilder und die Texte ausser bei den vier Einträgen «Füllstation bei …» sind entfernt | 22.12.2026, 11:35 |
| `swisstopo/` | geo.admin.ch, `identify` auf `ch.swisstopo.swissboundaries3d-kanton-flaeche.fill` in Horgen (ZH) und Solothurn (SO) | 22.12.2026, 11:45 |

Ändert eine Quelle ihr Format, kommt eine neue Antwort dazu. Die alte bleibt, solange der Parser sie lesen muss.
