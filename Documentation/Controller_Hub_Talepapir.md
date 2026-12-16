# Talepapir – Controller_Hub.ino

Støtteark til præsentationen [Controller_Hub.pptx](./Controller_Hub.pptx).
Koden ligger i [Controller_Hub.ino](../Controller_Hub/Controller_Hub.ino).

Hvert afsnit svarer til ét slide. **Fed** = det vigtigste at få sagt. Afsnit med "Hvis der bliver spurgt" er backup.

---

## Hurtige fakta (snydeseddel)

| Hvad | Værdi |
|---|---|
| Board | Arduino UNO R4 WiFi (RA4M1, USB Full-Speed 12 Mbit/s) |
| Spillere | 2 (`PLAYER_COUNT`) |
| Input pr. spiller | 4 retninger + 7 knapper = 11 |
| Expandere | 3 × PCF8574 på `0x20`, `0x21`, `0x22` (8 ben hver = 24 ben) |
| Bus til expandere | I²C (SDA + SCL) |
| Bus til PC | USB HID, Report ID 1 = spiller 1, Report ID 2 = spiller 2 |
| Rapport-størrelse | 3 bytes data (`buttons`, `x`, `y`) + 1 byte Report ID = 4 bytes |
| Akseværdier | −127 / 0 / +127 |
| Løkke | `readExpanders()` → `updateReports()` → `sendChangedReports()` → `delay(1)` |
| Gennemløbstid | ca. 1,4 ms (estimat ved 100 kHz I²C) |

---

## 1. Titel

- "Jeg vil gennemgå firmwaren til vores controller-hub, der gør arcade-knapperne til rigtige gamepads."
- Én sætning om målet: **knapperne skal dukke op i browserens Gamepad API og i WebGL-spil uden ekstra software.**

## 2. Dagsorden

- Kort rundtur: overblik → valg af forbindelse → USB → `struct` → HID → `setup()` → `loop()`.
- Nævn at `loop()` er hoveddelen.

## 3. Det store billede

- Følg pilene fra venstre mod højre:
  1. Knapperne forbinder et ben til **GND**, når de trykkes.
  2. **PCF8574** samler 8 ben og sender dem over I²C.
  3. **UNO R4** læser, oversætter og sender.
  4. Over **USB HID** som 2 gamepads.
  5. Browseren ser dem via `navigator.getGamepads()`.
- Hvorfor expandere: 22 input, men kun 2 ledninger (SDA/SCL) fra Arduinoen.
- Hvorfor HID: styresystemet har allerede en driver.

## 4. Includes & konstanter

- `Wire.h` = I²C, `HID.h` = registrering af descriptorer, `tusb.h` = TinyUSB (selve afsendelsen).
- `uint8_t` / `int8_t`: præcis 1 byte – vigtigt, fordi USB-rapporten skal have en fast størrelse.
- `EXPANDER_COUNT = sizeof(EXPANDER_ADDRESSES)` virker kun, fordi hvert element er 1 byte.
  - Generelt: `sizeof(arr) / sizeof(arr[0])`.

## 5. Hvordan kan hubben tale med PC'en?

Gå de fire kort igennem, og slut med det blå felt:

- **HTTP**: forespørgsel/svar, ny forbindelse og headers hver gang → for langsomt og svingende til knaptryk.
- **MQTT**: publish/subscribe gennem en **broker**. Godt til IoT, men kræver en ekstra server, og browseren kan ikke tale MQTT direkte.
- **WebSockets**: vedvarende tovejsforbindelse, browseren understøtter det direkte. Stadig WiFi-latens, og spillet skal skrives til netop vores protokol.
- **Serial**: simpelt, men browseren skal bruge Web Serial (kun Chromium, kræver tilladelse), og vi skal selv designe et format.
- **USB HID**: plug-and-play, standardiseret og lav latens. **Virker i alle spil, der understøtter gamepads.**

## 6. Sammenligning

- Peg på rækken **"Virker i spil"**. Det er den, der afgør valget.
- WiFi kan stadig bruges senere, f.eks. til upload af highscores eller fjernopsætning.

## 7. Hvad er USB?

- **Værtsstyret**: PC'en spørger, enheden svarer. Enheden kan aldrig "skubbe" data selv.
- **Endpoints** = postkasser. EP0 til opsætning; vores data går ud på et **Interrupt IN**-endpoint.
- **Klasser** (HID, CDC, Mass Storage…) betyder, at der ikke skal bruges en specialdriver.
- De 4 ledninger:
  1. **VBUS** – +5 V
  2. **D−**
  3. **D+**
  4. **GND**
- USB-C på R4: der er flere ben, men det er de samme USB 2.0-signaler.

**Hvis der bliver spurgt:** USB-C's CC-ben bruges til at finde orienteringen og forhandle strøm. USB 3-ledningerne (SuperSpeed) bruges ikke af R4.

## 8. Differentiel signalering

- **D+ og D− er altid modsatte**. Modtageren måler forskellen.
- Støj rammer begge ledninger lige meget og går derfor ud med hinanden. Det er derfor, parret er snoet.
- **Half-duplex**: kun én taler ad gangen.
- **NRZI** (vis tegningen): 0 = skift niveau, 1 = hold niveau.
- **Bit stuffing**: efter 6 ettaller indsættes et 0, så der er skift nok til at holde urene synkrone (der er ingen clock-ledning).
- 1,5 kΩ pull-up på D+ → "jeg er en Full-Speed-enhed".

## 9. Pakker & transaktioner

- **Token-pakke**: "enhed X, endpoint Y – har du noget?"
- **Datapakke**: vores rapport + CRC16.
- **IN → DATA → ACK**, eller **NAK**, hvis vi ikke har noget nyt.
- **Pointe:** når vi ikke sender, svarer enheden NAK, og PC'en beholder sidste kendte tilstand. Derfor kan vi nøjes med at sende ved ændringer.
- **Enumerering**: ved tilslutning læser PC'en descriptorerne. Det kobler videre til, hvorfor descriptorerne skal være klar før `setup()`.

## 10. Nøgleordet `struct`

- En struct = **en ny type**, der samler felter. Som en række i en tabel.
- Felter ligger i rækkefølge i hukommelsen → vi kan behandle structen som rå bytes (`memcpy`, `memcmp`, sende den over USB).
- I C++ er `struct` det samme som `class`, bare med **public som standard**. Den kan have constructors.
- **Padding**: compileren kan indsætte tomme bytes for alignment. `__attribute__((packed))` forbyder det, så layoutet passer præcist til HID-descriptoren.
  - I dag er alle felter 1 byte, så der ville ikke komme padding. Attributten er en sikring, hvis nogen tilføjer et 16-bit felt.

## 11. De tre structs

- **`GamepadReport`**: præcis de 3 bytes, PC'en modtager.
- **`PlayerPins`**: ledningstabellen. `pins.left` er mere læsbart end `pins[2]`. Flere spillere = en række mere.
- **`DescriptorRegistration`**: indeholder ingen data. Den findes kun, fordi **dens constructor kører, når det globale objekt oprettes, før `setup()`**.

## 12. HID

- HID-enheden beskriver selv sine data med en **report descriptor**.
- Report ID'er gør det muligt at have **2 gamepads på ét USB-interface**.
- Gennemgå constructoren:
  1. Kopiér skabelonen.
  2. Sæt byte 7 (Report ID) til `p + 1`.
  3. `AppendDescriptor`.

**Hvis der bliver spurgt "hvorfor ikke i `setup()`?":** PC'en kan nå at enumerere enheden før `setup()`. Så ville den læse en descriptor uden gamepads.

**Hvis der bliver spurgt "er `node` og `desc` ikke lokale?":** jo, men det er i orden på UNO R4. Dens `HID_::AppendDescriptor` **kopierer** bytes ind i en samlet buffer (`realloc` + `memcpy`), så de lokale variabler må gerne forsvinde bagefter. (På AVR-boards som UNO R3 gemmer biblioteket kun en pointer, og der skulle de være `static`.)

## 13. Report descriptoren, linje for linje

- Læs den som en opskrift:
  1. "Generic Desktop → Gamepad → start collection → Report ID."
  2. "8 knapper à 1 bit, værdi 0–1."
  3. "X og Y à 8 bit, værdi −127…127, absolut."
  4. "Slut."
- `81 02` = Input (Data, Variable, Absolute): hver bit/byte er sin egen værdi, og det er en position, ikke en bevægelse.
- Byte-indeks 7 er `0x00`-pladsholderen for Report ID → `REPORT_ID_INDEX = 7`.

## 14. HID-rapportens payload

- Eksempel: spiller 1 holder knap 1 + knap 3 og skubber til venstre → **`01 05 81 00`**.
  - `01` = Report ID (spiller 1)
  - `05` = `0b00000101` → knap 1 og 3
  - `81` = −127 (venstre)
  - `00` = Y i midten
- Bit 7 bruges ikke (kun 7 knapper), men descriptoren siger 8. Browseren viser derfor en 8. knap, der aldrig trykkes.
- I browseren: `buttons[0]` og `buttons[2]` er trykket, `axes[0] ≈ -1`.

## 15. Ben-kodning: `EXP_PIN` og `PLAYER_PINS`

- `EXP_PIN(exp, pin)` = `(exp << 3) | pin`: de øverste bits er expanderen, de nederste 3 bits er benet (0–7).
- Eksempel på tavlen: `EXP_PIN(2,5) = 16 + 5 = 21`. Baglæns: `21 >> 3 = 2`, `21 & 7 = 5`.
- Fordeling:
  - Expander 0 = spiller 1, expander 1 = spiller 2.
  - Expander 2 deles: ben 0–2 til spiller 1, ben 4–6 til spiller 2. Ben 3 og 7 er ledige.
- De tre globale arrays: `expanderStates` (rå), `currentReports` (nu), `sentReports` (sidst sendt).

## 16. `setup()`

- `Wire.begin()` → R4 bliver I²C-controller.
- For hver expander skrives `0xFF`.
- **Hvorfor `0xFF`?** PCF8574 er **kvasi-tovejs**: et højt ben trækkes kun svagt op (~100 µA), så en knap til GND kan trække det lavt. "Skriv 1" = "brug benet som input".
- En expander, der ikke er tilsluttet, svarer NAK. Koden ignorerer det og kører videre.
- Opstartsrækkefølge: **globale constructors → descriptorer → `setup()` → `loop()`**.

## 17. `loop()` – overblik

- Tre trin + pause: **aflæs → fortolk → send**.
- Hvert trin arbejder kun på de globale arrays, så det er let at teste og fejlsøge hver for sig.
- Intet trin venter blokerende på USB.

## 18. ① `readExpanders()`

- Sæt først `0xFF` = "intet trykket", så en manglende expander ikke giver spøgelsestryk.
- `Wire.requestFrom(addr, 1)` → START, adresse + R, 1 byte, NACK, STOP.
- Kun hvis der kom præcis 1 byte, gemmer vi den.
- **Aktivt lav**: trykket = 0. Eksempel: `0b11111010` → ben 0 og 2 = op + venstre.

## 19. Hjælpefunktioner: `isPressed()` og `axis()`

- `isPressed(p)`, trin for trin (brug tabellen):
  1. `p >> 3` = vælg byte.
  2. `p & 7` = vælg bit.
  3. Lav maske.
  4. AND.
  5. `== 0` betyder trykket.
- `axis(neg, pos)`:
  - Kun negativ trykket → −127.
  - Kun positiv trykket → +127.
  - Ingen eller begge trykket → 0, så umulige tilstande undgås.

## 20. ② `updateReports()`

- `const PlayerPins &pins` og `GamepadReport &r` er **referencer**: ingen kopi, vi skriver direkte i arrayet.
- `r.buttons = 0`, derefter `|= (1 << b)` for hver trykket knap.
- X: (venstre, højre). Y: (ned, op), så **op = +127**.
- Kun beregning i RAM, så trinnet tager mikrosekunder.

## 21. ③ `sendChangedReports()`

1. `memcmp` → er rapporten ændret? Ellers `continue`. (Det virker, fordi structen er packed.)
2. `tud_hid_ready()` → er USB klar? Ellers `return` og prøv igen næste gennemløb.
3. `tud_hid_report(p + 1, …)` → læg rapporten klar til næste poll.
4. **Kun ved succes** → `sentReports[p] = currentReports[p]`. En fejlet afsendelse prøves derfor automatisk igen.

- Pointe: to arrays = "hvad vi vil sende" og "hvad PC'en har".

## 22. ④ `delay(1)`

- Holder løkken på ~500–1000 gennemløb/s.
- Passer til USB's 1 ms-frames. Vi kan ikke levere hurtigere, end PC'en poller.
- Giver I²C-bussen luft.
- Latens ca. 1–3 ms, hvor én frame ved 60 Hz er 16,7 ms.
- **Ærligt:** tallene på timing-diagrammet er estimater, ikke målinger.

## 23. Opsummering

Læs de seks rækker op og afslut med: **"Resultatet er to standard-gamepads, som både browseren og spil kan bruge med det samme."**

---

## Mulige spørgsmål og svar

| Spørgsmål | Svar |
|---|---|
| Hvorfor ikke bare koble knapperne direkte til Arduinoen? | 22 input + I²C + USB giver for få ledige ben. Expanderne giver 24 input på 2 ledninger. |
| Hvad sker der, hvis en expander falder ud? | `readExpanders()` sætter dens byte til `0xFF`, så alle dens knapper er "ikke trykket". Resten virker videre. |
| Hvorfor er `y` vendt? | HID/Gamepad-konventionen her er op = positiv. Derfor kaldes `axis(down, up)`. |
| Kan vi få flere spillere? | Ja: hæv `PLAYER_COUNT`, tilføj en række i `PLAYER_PINS` og evt. en expander mere (adresserne 0x23–0x27 er ledige). |
| Hvorfor 8 knapper i descriptoren, når der kun er 7? | 8 × 1 bit fylder præcis 1 byte. Ellers skulle der tilføjes padding-bits i descriptoren. |
| Debouncer koden? | Ikke eksplicit. Knapprel giver korte ekstra ændringer, men ved 1 ms-aflæsning er det sjældent et problem i spil. |
| Hvorfor ikke WiFi, når boardet har det? | Latens, jitter og manglende spil-understøttelse. HID virker overalt uden opsætning. |
| Hvad er forskellen på `struct` og `class`? | Kun standardsynligheden: `struct` = public, `class` = private. |
