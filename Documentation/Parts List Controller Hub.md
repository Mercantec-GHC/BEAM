# Parts List ? Controller Hub

The hub shows up as 4 gamepads in the browser (Gamepad API).

The hub must support:
- Hardwired arcade buttons/joysticks (2-player arcade kit)
- USB controllers
- Bluetooth controllers (maybe)

## Core

1x Arduino UNO R4 WiFi (reads the controls and acts as USB gamepads towards the PC)
https://www.elextra.dk/p/arduino-uno-r4-wi-fi/H52248

1x Seeed studio base shield v2 (Grove I?C ports)
https://dk.rs-online.com/web/p/shields-til-arduino/1743233

1x USB-A (male) to USB-C (male) data cable (PC ? UNO R4 WiFi; use USB-C to USB-C if the PC only has USB-C)

## Hardwired buttons

The kit's Zero Delay USB encoders are not used. The buttons and joysticks are wired through a custom JST/DuPont wire loom to PCF8574 I?C expanders (inputs with pull-ups, common GND). The kit has 27 inputs (2x 8-way joysticks ? 4 directions + 19 buttons): 24 go to the expanders and the remaining 3 go straight to UNO GPIO pins (`INPUT_PULLUP`).

1x EG STARTS 2-player arcade kit (2x 8-way joysticks, 19x 5 V LED buttons with built-in microswitches, 2x Zero Delay USB encoders, cables)
https://www.amazon.de/EG-STARTS-Klassische-M%C3%B6glichkeiten-Leuchttaste/dp/B06WWRKGGD

3x I?C expansion modules (3x 8 = 24 inputs; set addresses to 0x20, 0x21 and 0x22 with the A0?A2 jumpers)
https://rlx.sk/en/various-boards/4719-pcf8574-io-expansion-board-waveshare-8-bit-io-expander-for-i2c-bus.html

3x Grove to female jumper cables (Seeed shield I?C port ? PCF8574 board, sold in packs of 5)
https://www.seeedstudio.com/Grove-4-pin-Female-Jumper-to-Grove-4-pin-Conversion-Cable-5-PCs-per-PAck.html

## Wire loom

1x JST XH2.54 connector kit, 80 pcs (2/3/4/5-pin, male + female) ? mates with the kit's button (3-pin) and joystick (5-pin) leads
https://ardustore.dk/produkt/jst-connector-kit-80-dele

1x DuPont 2.54 mm header and connector housing kit, 310 pcs ? loom ? PCF8574 IO headers and UNO pins (signals, GND) and 5 V for the button LEDs
https://ardustore.dk/produkt/dupont-header-and-connector-housing-kit-310stk

## USB and Bluetooth input

The UNO R4's USB port is used as the HID gamepad towards the PC and the Arduino core has no USB host support, so USB controllers go through a USB Host Shield. The UNO R4 WiFi's ESP32-S3 only supports BLE, so Bluetooth Classic controllers (PS4/PS5/Switch) go through a separate ESP32.

1x USB Host Shield 2.0 (MAX3421E) – verify USB_Host_Shield_2.0 library support for UNO R4 (Renesas) before buying

1x Small USB hub (the shield only has one USB-A port)

1x ESP32-WROOM DevKit (original ESP32, supports Bluetooth Classic + BLE) running Bluepad32, connected to the UNO over I²C/UART

1x 5V 2A power supply (USB controllers can draw up to 500 mA per port)

## Enclosure

1x Enclosure / control panel (28 mm button holes + joystick mounts)

M3 standoffs and screws for mounting the boards
