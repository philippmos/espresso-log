# Espresso Log

Kleine Web-App, um Espresso-Bezüge zu protokollieren

## Was die App kann

- **Neuer Shot** – die Startseite ist das Formular. Beim Bohnenwechsel werden Mahlgrad, Ein-/Auswaage,
  Bezugszeit, Preinfusion und Temp-Stufe automatisch vom letzten Bezug mit dieser Bohne übernommen; darüber steht,
  was beim letzten Mal herauskam und was du als nächste Anpassung geplant hattest.
- **Live-Feedback** nach den Regeln des Dial-In-Spickzettels (Ratio, Zeit, Geschmack →
  „feiner mahlen“, „Auswaage senken“ …). Die Empfehlung lässt sich per Klick als „Nächste Anpassung“
  übernehmen.
- **Verlauf** nach Tagen gruppiert, filterbar nach Bohne, mit „als Vorlage verwenden“.
- **Bohnen und Packungen**: die Bohne ist die Sorte und bleibt über Nachkäufe hinweg bestehen,
  jede gekaufte Tüte ist eine Packung mit eigenem Röstdatum, Füllmenge, Preis und Notiz. Jeder Bezug
  hängt an einer Packung und weiß damit, wie alt die Röstung war.
- **Restmenge und Kosten je Bezug**: aus Füllmenge minus der Summe aller Einwaagen ergibt sich,
  wie viel noch in der Packung steckt („noch ~180 g ≈ 10 Bezüge“) – beim Loggen mit Warnung, wenn
  der Vorrat zur Neige geht. Ist der Preis der Packung erfasst, zeigen Formular und Verlauf, was
  die Einwaage des Bezugs gekostet hat.
- **Auswertung** mit Kennzahlen, Bewertungsverlauf und dem bestbewerteten Bezug je Bohne
  („Sweet Spot“) – inklusive Button, diese Einstellung direkt wieder zu verwenden.

## Starten

### Alles per Docker

```bash
docker compose up -d --build
```

App: <http://localhost:8080> · Postgres: `localhost:5432`

Passwort und Port lassen sich über eine `.env` neben der `docker-compose.yml` überschreiben:

```
POSTGRES_PASSWORD=meinpasswort
WEB_PORT=8080
TZ=Europe/Berlin
```

### Entwicklung (App lokal, DB im Container)

```bash
docker compose up -d db
```

```bash
dotnet run --project src/EspressoLog.Web
```

Die Verbindungszeichenfolge in `appsettings.json` zeigt bereits auf `localhost:5432`.

## Technik

| Baustein     | Umsetzung                                                        |
|--------------|------------------------------------------------------------------|
| UI           | .NET 10 Blazor Web App, Interactive Server, MudBlazor 9           |
| Datenzugriff | Dapper auf Npgsql, eine `NpgsqlDataSource` als Singleton          |
| Datenbank    | PostgreSQL 17                                                     |
| Schema       | `src/EspressoLog.Web/Data/Schema.sql`, idempotent beim Start      |

Bewusst flach gehalten: Razor-Seiten sprechen direkt mit zwei Repositories, dazwischen liegt kein
Service-Layer. Fachlogik, die mehr als eine Seite betrifft, liegt in `Services/`.

```
src/EspressoLog.Web/
  Components/
    Layout/     MainLayout, Drawer- und Bottom-Navigation
    Pages/      LogShot (/), History (/verlauf), Beans (/bohnen), Insights (/auswertung)
    Shared/     StepperField, TasteRating, ShotChips, AdvicePanel, Dialoge
  Data/         Schema.sql, DatabaseInitializer, Bean-/BeanBatch-/ShotRepository
  Models/       Bean, BeanBatch, Shot, TempLevel, Insights
  Services/     DialInAdvisor (Empfehlungslogik), ShotDisplay (Formatierung)
  Theme/        EspressoTheme (Palette hell/dunkel)
```

### Datenmodell

`beans` (Name, Röster, Notiz, aktiv) → `bean_batches` (Röstdatum, Füllmenge, Preis, Notiz,
aufgebraucht) → `shots` (Zeitpunkt, Mahlgrad, Ein-/Auswaage, Bezugszeit, Preinfusion, Temp-Stufe 0/I/II,
Säure/Bitterkeit/Körper 1–5, Gesamt 1–10, Notiz, nächste Anpassung, Referenz-Flag).

Restmenge und Kosten werden nicht gespeichert, sondern immer live berechnet: Restmenge =
Füllmenge − Σ Einwaagen der Packung (Purge-Verluste kennt der Log nicht, daher das „~“),
Kosten je Bezug = Preis ÷ Füllmenge × Einwaage.

Die Trennung von Sorte und Packung ist der Grund, warum ein Nachkauf nichts kaputtmacht: die Bohne
bleibt dieselbe, der Verlauf bleibt zusammenhängend, und alte Bezüge behalten das Röstdatum ihrer
damaligen Tüte. „Tag N nach Röstung“ wird deshalb pro Bezug aus dessen Brühdatum berechnet, nicht
aus dem heutigen Datum.

`shots.ratio` ist eine *generated column* – sie rechnet sich selbst, wie die graue Spalte im Excel.
Das Schema migriert sich beim Start selbst: ein früheres `beans.roast_date` wandert verlustfrei in
eine erste Packung, bestehende Bezüge werden ihr zugeordnet.

Zeitstempel liegen als `timestamptz` in UTC und werden in der Anzeige in Ortszeit umgerechnet. Damit
Container- und Anzeigezeit zusammenpassen, setzt `docker-compose.yml` `TZ` für beide Dienste.

## Mahlgrad

Das Mahlrad des Philos läuft von **0 bis 145** – an beiden Enden sitzt eine Sperre, mehr als eine
Umdrehung ist nicht möglich. Ein Rastpunkt entspricht **6 µm**, der gesamte Bereich also 870 µm.
Die App rechnet deshalb in Klicks: die +/− Tasten springen einen Rastpunkt weit, und die
Empfehlungen lauten „2 Klicks feiner mahlen (Mahlgrad 143)" statt in Zehntelschritten.

Der Nullpunkt wird beim Kalibrieren selbst gesetzt (Mahlscheiben auf Kontakt, dann Ring auf 0).
Absolute Zahlen sind daher gerätespezifisch, und die **i189D**-Grate mahlen bei gleicher Zahl feiner
als die i200D – Espresso liegt mit ihnen deutlich niedriger auf der Skala. Genau deshalb schreibt die
App kein Espresso-Zielband vor: der eigene Verlauf ist die verlässlichere Referenz.

## Temp-Stufe

Der 3-Positionen-Schalter der Mara X (an der X3 die Temperaturtaste) wirkt in beiden Betriebsarten.
Werte und Geschmacksbeschreibung stammen aus der Lelit-Bedienungsanleitung:

| Stufe | Lelit | Brühtemperatur | Empfohlen für |
|-------|-------|----------------|---------------|
| 0     | Warm       | 90 °C | dunkle Röstung · Schokolade, viel Körper, intensiver |
| I     | Hot        | 92 °C | mittlere Röstung · ausgewogen, nussig |
| II    | Extra hot  | 94 °C | helle Röstung · fruchtig, säurebetont, weniger Körper |

**Xmode Coffee** (das hier verwendete Setup) schaltet die Heizung während des Bezugs ab: kein
Überhitzen des Wärmetauschers, dafür die stabilere Brühtemperatur – Lelit empfiehlt es für helle
Röstungen. **Xmode Steam** (Werkseinstellung) heizt weiter, liefert mehr Dampf und hält die
Brühtemperatur weniger genau. Ob Xmode Coffee aktiv ist, zeigt das Blinken der Power-LED nach dem
Einschalten.

Die Empfehlungslogik nutzt die Temperatur bewusst als *zweiten* Hebel: Solange Bezugszeit oder Ratio
außerhalb des Zielbands liegen, wird der Mahlgrad vorgeschlagen. Erst wenn beide passen und der Shot
trotzdem sauer oder bitter schmeckt, rät die App zur nächsthöheren bzw. -niedrigeren Stufe – mit
konkreter Gradzahl.
