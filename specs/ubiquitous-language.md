# Ubiquitous Language

Diese Liste legt die Fachbegriffe fest. Code verwendet den englischen Begriff. Die Oberfläche verwendet die Übersetzungen dieser Tabelle. Claude Code nimmt diese Begriffe beim Übersetzen der `.resx`-Dateien. Weicht ein Begriff ab, wird zuerst diese Liste angepasst.

## Kernbegriffe

| Deutsch (UI) | Code | English (UI) | Français (UI) | Italiano (UI) | Bedeutung |
|---|---|---|---|---|---|
| Tauchplatz | `DiveSite` | dive site | site de plongée | sito d'immersione | Ein Ort, an dem man taucht. Kann See oder Fluss sein. |
| Gewässer | `WaterBody` | water | eaux | acque | Oberbegriff für See und Fluss. Jeder Tauchplatz gehört zu einem Gewässer. |
| See | `WaterBodyType.Lake` | lake | lac | lago | Gewässer der Art See. |
| Fluss | `WaterBodyType.River` | river | rivière | fiume | Gewässer der Art Fluss. |
| Bergsee | `MountainLakes` | mountain lake | lac de montagne | lago di montagna | See ab 700 m ü. M. Ab dieser Höhe gelten eigene Tauchtabellen (Höhentauchen). |
| Tauchgang | `Dive` | dive | plongée | immersione | Ein einzelner Tauchgang. |
| Prognose | `Forecast` | forecast | prévision | previsione | Berechnete Bedingungen pro Platz und Tag. |
| Tauch-Index | `DiveIndex` | dive index | indice de plongée | indice d'immersione | Zahl von 0 bis 10. Fasst die Bedingungen zusammen. |
| Tauchbedingungen | `Conditions` | dive conditions | conditions de plongée | condizioni d'immersione | Alle Werte einer Prognose zusammen. |
| Sprungschicht | `Thermocline` | thermocline | thermocline | termoclino | Schicht mit starkem Temperaturabfall. Darunter ist die Sicht oft besser. |
| Sichtweite | `Visibility` | visibility | visibilité | visibilità | Wie weit man unter Wasser sieht. |
| Sicht-Indikator | `VisibilityIndicator` | visibility indicator | indicateur de visibilité | indicatore di visibilità | Geschätzte Sicht aus Daten. Keine Messung. |
| Secchi-Tiefe | `SecchiDepth` | Secchi depth | profondeur de Secchi | profondità di Secchi | Sichttiefe mit Secchi-Scheibe. Bei uns meist aus dem Satellit geschätzt. |
| Oberflächentemperatur | `SurfaceTemperature` | surface temperature | température de surface | temperatura superficiale | Wassertemperatur bei 0 m. |
| Temperatur auf X m | `TemperatureAtDepth` | temperature at X m | température à X m | temperatura a X m | Wassertemperatur in einer Tiefe. |
| Temperaturprofil | `TemperatureProfile` | temperature profile | profil de température | profilo di temperatura | Temperatur über alle Tiefen. |
| Algen | `Algae` | algae | algues | alghe | Algenaktivität aus Satellitendaten. |
| Zufluss | `Inflow` | inflow | affluent | immissario | Fluss, der in den See mündet. |
| Abfluss (Menge) | `Discharge` | discharge | débit | portata | Wassermenge eines Flusses (BAFU). |
| Seepegel | `LakeLevel` | lake level | niveau du lac | livello del lago | Wasserstand eines Sees in m ü. M. (BAFU). Sehr tief oder sehr hoch erschwert Ein- und Ausstiege. |
| Meldung | `Report` | report | signalement | segnalazione | Beobachtung einer Person nach einem Tauchgang. |
| Taucher:in | – | diver | plongeur·euse | sub | Name einer meldenden Person ohne Einwilligung zur Anzeige des Namens. |
| Ausbaustufe | `ContentLevel` | completeness | niveau de détail | livello di dettaglio | Wie vollständig ein Tauchplatz dokumentiert ist (0 bis 2). |
| Datenstufe | `DataLevel` | data quality | qualité des données | qualità dei dati | Wie genau die Daten der Prognose für einen Platz sind (0 bis 3). |
| Ausblick | `Outlook` | outlook | tendance | tendenza | Prognosetag ohne Wasserdaten: nur Wind und Regen, kein Index. |
| Satellitenpunkt | `SatellitePoint` | satellite point | point satellite | punto satellitare | Punkt seewärts, an dem der Job die Satellitenwerte abfragt. |
| Messstation | `Station` | gauging station | station de mesure | stazione di misura | Station von BAFU oder MeteoSchweiz, die misst. |
| Version | `Revision` | version | version | versione | Gespeicherter Stand eines Tauchplatzes, wie in einem Wiki. |
| Änderungsvorschlag | `PendingRevision` | suggested change | modification proposée | modifica proposta | Version, die auf Freigabe wartet. |
| Freigabe | `Approval` | approval | validation | approvazione | Entscheid eines Moderators, dass eine Version online geht. |
| Mitwirkende | `Contributor` | contributor | contributeur, contributrice | collaboratore, collaboratrice | Person mit Konto, die Änderungen vorschlägt. |
| Moderation | `Moderator` | moderator | modérateur, modératrice | moderatore, moderatrice | Person, die Vorschläge prüft und freigibt. |
| Passkey | `Passkey` | passkey | clé d’accès | passkey | Anmeldung ohne Passwort, mit Fingerabdruck, Gesicht oder PIN des Geräts. |
| Füllstation | `FillingStation` | filling station | station de gonflage | stazione di ricarica | Ort, an dem man Flaschen füllen lässt (meist ein Tauchshop). |
| Buddy-Gruppe | `BuddyGroup` | buddy group | groupe de binômes | gruppo buddy | Verlinkte WhatsApp-Gruppe einer Region. |

## Tauchplatz-Details

| Deutsch (UI) | Code | English (UI) | Français (UI) | Italiano (UI) |
|---|---|---|---|---|
| Einstieg | `EntryPoint` | entry point | point d'entrée | punto d'entrata |
| Ort am Platz (Parkplatz, Toilette, Flaggenhalter) | `EntryPoint` mit `Kind` `Parking`, `Toilet` oder `FlagHolder` | place | lieu | luogo |
| Flaggenhalter | `FlagHolder` | flag holder | support de pavillon | supporto per bandiera |
| Hinweis | `Notice` | notice | avis | avviso |
| Sperrung, gesperrt | `Closure` | closure, closed | fermeture, fermé | chiusura, chiuso |
| Warnung | `Warning` | warning | avertissement | avvertenza |
| Eintrag des SUSV | `SusvEntry` | SUSV entry | information de la FSSS | informazione della FSSS |
| Tauchverbot, Einschränkung (SUSV) | `Restriction` | diving ban, restriction | interdiction, restriction de plongée | divieto, restrizione di immersione |
| Defibrillator (AED) | `Defibrillator` | defibrillator (AED) | défibrillateur (DAE) | defibrillatore (DAE) |
| Mobile Toilette | `MobileToilet` | mobile toilet | toilettes portables | servizi igienici mobili |
| Förderprojekt | `SupportProject` | support project | projet de soutien | progetto di sostegno |
| Inklusions-Tauchplatz | `InclusiveSite` | inclusive dive site | site de plongée inclusif | sito di immersione inclusivo |
| Landungsstelle, Schiffstation | `LandingStage` | landing stage | débarcadère | imbarcadero |
| Fahrlinie | `FerryRoute` | ferry route | ligne de navigation | linea di navigazione |
| Hafen | `Harbour` | harbour | port | porto |
| Bojenfeld | `MooringField` | mooring field | champ de bouées | campo boe |
| Ausstieg | `ExitPoint` | exit point | point de sortie | punto d'uscita |
| Uferzugang | `ShoreAccess` | shore access | accès depuis la rive | accesso da riva |
| Bootstauchgang | `BoatDive` | boat dive | plongée depuis un bateau | immersione da barca |
| Felswand / Steilwand | `Wall` | wall | tombant | parete |
| Wrack | `Wreck` | wreck | épave | relitto |
| Flusstauchgang | `RiverDive` | river dive | plongée en rivière | immersione in fiume |
| Maximaltiefe | `MaxDepth` | maximum depth | profondeur maximale | profondità massima |
| Schwierigkeit | `Difficulty` | difficulty | difficulté | difficoltà |
| Einsteiger (Schwierigkeit 1–2) | `Beginner` | beginner | débutant | principiante |
| Fortgeschrittene (Schwierigkeit 3) | `Advanced` | advanced | avancé | avanzato |
| Erfahrene (Schwierigkeit 4–5) | `Expert` | experienced | expérimenté | esperto |
| Bewertung | `Rating` | rating | évaluation | valutazione |
| UW-Leben | `MarineLife` | underwater life | vie aquatique | vita subacquea |
| Wracks und Gegenstände | `Wrecks` | wrecks and objects | épaves et objets | relitti e oggetti |
| Strömung | `Current` | current | courant | corrente |
| Umgebung | `Surroundings` | surroundings | environs | dintorni |
| Anfahrt | `Approach` | getting there | accès | come arrivare |
| Unter Wasser | `Underwater` | underwater | sous l'eau | sott'acqua |
| Gefahren | `Hazards` | hazards | dangers | pericoli |
| Restaurants und Toiletten | `Facilities` | restaurants and toilets | restaurants et toilettes | ristoranti e servizi igienici |
| Parkierung | `Parking` | parking | parking | parcheggio |
| Tauchverbot | `DivingBan` | diving ban | interdiction de plongée | divieto d'immersione |
| Schiffsverkehr | `BoatTraffic` | boat traffic | trafic de bateaux | traffico di battelli |
| Taucherflagge | `DiveFlag` | dive flag | pavillon de plongée | bandiera subacquea |
| Boje | `Buoy` | buoy | bouée | boa |
| Trockentauchanzug | `Drysuit` | drysuit | combinaison étanche | muta stagna |
| Nasstauchanzug | `Wetsuit` | wetsuit | combinaison humide | muta umida |
| Füllstation | `FillingStation` | filling station | station de gonflage | stazione di ricarica |
| Tauchshop | – (Betreiber `Shop` einer `FillingStation`, Story 016) | dive shop | magasin de plongée | negozio di subacquea |
| Aussenfüllanlage | `HasOutdoorFilling` | outdoor filling station | station de gonflage extérieure | stazione di ricarica esterna |
| Tauchskizze | `SiteSketch` | site sketch | croquis du site | schizzo del sito |
| Notfall | `Emergency` | emergency | urgence | emergenza |

Der Verband heisst in der Oberfläche «SUSV» (Deutsch, Englisch) und «FSSS» (Französisch, Italienisch). Das Logo trägt «SUSV-FSSS». Die Begriffe der Themen folgen den Bezeichnungen des Verbands. Eine «Meldung» (`Report`) ist immer die Beobachtung nach einem Tauchgang, nie ein Eintrag des SUSV.

## Seen (amtliche Namen pro Sprache)

| Deutsch | English | Français | Italiano |
|---|---|---|---|
| Zürichsee | Lake Zurich | lac de Zurich | lago di Zurigo |
| Genfersee | Lake Geneva | Léman | lago Lemano |
| Vierwaldstättersee | Lake Lucerne | lac des Quatre-Cantons | lago dei Quattro Cantoni |
| Bodensee | Lake Constance | lac de Constance | lago di Costanza |
| Thunersee | Lake Thun | lac de Thoune | lago di Thun |
| Brienzersee | Lake Brienz | lac de Brienz | lago di Brienz |
| Neuenburgersee | Lake Neuchâtel | lac de Neuchâtel | lago di Neuchâtel |
| Bielersee | Lake Biel | lac de Bienne | lago di Bienne |
| Walensee | Lake Walen | lac de Walenstadt | lago di Walenstadt |
| Zugersee | Lake Zug | lac de Zoug | lago di Zugo |
| Lago Maggiore | Lake Maggiore | lac Majeur | Lago Maggiore |
| Luganersee | Lake Lugano | lac de Lugano | Ceresio (lago di Lugano) |

Seenamen sind Daten in der Tabelle `WaterBodies` (eine Spalte pro Sprache), keine Ressourcen.

## Schreibregeln für Übersetzungen

- Französisch: Schweizer Gebrauch. «Septante», «huitante», «nonante» nur in ausgeschriebenen Zahlen. Zahlen sonst in Ziffern.
- Italienisch: Schweizer Gebrauch (Tessin). Kurze, direkte Formulierungen.
- Englisch: britische Schreibweise (metres, colour).
- Temperaturen immer mit Einheit: `14.2 °C` (DE/EN/IT), `14,2 °C` (FR). Die Kultur bestimmt das Dezimalzeichen.
- Tiefen in Metern: `25 m`.
