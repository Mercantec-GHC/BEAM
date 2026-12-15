# Parts List – Controller Hub (Simplified)

The hub shows up as 4 gamepads in the browser (Gamepad API) and takes input from the arcade kit.

The kit's Zero Delay encoders are not used. The buttons and joysticks are wired through a custom JST/DuPont wire loom to PCF8574 I²C expanders (inputs with pull-ups, common GND). The expanders connect to the UNO through the Base Shield's Grove I²C ports.

Pin budget: the kit has 27 inputs (2 joysticks × 4 directions + 19 buttons). 3 PCF8574 boards give 24 inputs (addresses 0x20–0x22); the remaining 3 inputs go straight to UNO GPIO pins (`INPUT_PULLUP`).

| Qty needed | Part | Used for | Link |
|---|---|---|---|
| 1 | Arduino UNO R4 WiFi | Main controller, reads the expanders and acts as USB gamepads → PC | https://www.elextra.dk/p/arduino-uno-r4-wi-fi/H52248 |
| 1 | Seeed Studio Base Shield v2 | Grove I²C ports | https://dk.rs-online.com/web/p/shields-til-arduino/1743233 |
| 1 | EG STARTS 2-player arcade kit (2× 8-way joystick, 19× 5 V LED buttons, 2× Zero Delay USB encoder, cables) | Arcade controls for 2 players | https://www.amazon.de/EG-STARTS-Klassische-M%C3%B6glichkeiten-Leuchttaste/dp/B06WWRKGGD |
| 3 | Waveshare PCF8574 IO expansion board | 24 of the arcade kit's 27 inputs (addresses 0x20, 0x21, 0x22) | https://rlx.sk/en/various-boards/4719-pcf8574-io-expansion-board-waveshare-8-bit-io-expander-for-i2c-bus.html |
| 3 | Grove 4-pin to female jumper conversion cable (sold in packs of 5) | Shield I²C ports → PCF8574 boards | https://www.seeedstudio.com/Grove-4-pin-Female-Jumper-to-Grove-4-pin-Conversion-Cable-5-PCs-per-PAck.html |
| 1 | JST XH2.54 connector kit, 80 pcs (2/3/4/5-pin, male + female) | Custom wire loom: mates with the kit's button (3-pin) and joystick (5-pin) leads | https://ardustore.dk/produkt/jst-connector-kit-80-dele |
| 1 | DuPont 2.54 mm header and connector housing kit, 310 pcs | Custom wire loom: loom → PCF8574 IO headers and UNO pins (signals, GND) and 5 V for the button LEDs | https://ardustore.dk/produkt/dupont-header-and-connector-housing-kit-310stk |
| 1 | USB-A (male) to USB-C (male) data cable | PC USB-A port → UNO R4 WiFi USB-C port (use USB-C to USB-C if the PC only has USB-C) | |
