# Jellyfin System Monitor

[![Jellyfin 12.4](https://img.shields.io/badge/Jellyfin-12.4-00a4dc?style=for-the-badge&logo=jellyfin&logoColor=white)](#installation)
[![Version](https://img.shields.io/github/v/release/djdanby/Jellyfin-System-Monitor?style=for-the-badge&logo=github&label=Version&color=aa5cc3)](https://github.com/djdanby/Jellyfin-System-Monitor/releases/latest)
[![Total downloads](https://img.shields.io/github/downloads/djdanby/Jellyfin-System-Monitor/total?style=for-the-badge&logo=github&label=Total%20downloads)](https://github.com/djdanby/Jellyfin-System-Monitor/releases)
[![GitHub stars](https://img.shields.io/github/stars/djdanby/Jellyfin-System-Monitor?style=for-the-badge&logo=github&label=Stars&color=f5c518)](https://github.com/djdanby/Jellyfin-System-Monitor/stargazers)
[![Languages](https://img.shields.io/badge/Languages-10-4caf50?style=for-the-badge)](#features)

<p align="center"><img src="logo.png" alt="Jellyfin System Monitor" width="560"></p>

**Live CPU, RAM, GPU, network and disk usage of your server – right in the Jellyfin header.**
**CPU-, RAM-, GPU-Auslastung, Netzwerk und Festplattenbelegung des Servers live – direkt in der Jellyfin-Kopfleiste.**

Developer / Entwickler: **RostigerSpieler** · Jellyfin **12.4** · Version **1.0.0.11** · 10 languages / Sprachen

**[English](#english)** · **[Deutsch](#deutsch)**

---

## English

Shows the server's **CPU, RAM and GPU load, download/upload speed and the usage of every drive (C:, D: …) live in the Jellyfin header** – on the home page right next to the search and in the video player. Small, clean and, if you like, so minimal that it even fits into a crowded header.

## Preview

**Styles** – bars, numbers only, mini bars (horizontal/vertical, with or without percentage) or a single gauge icon; one icon per drive (C:, D: …) at the end:

![Styles](screenshots/styles.png)

**Gauge icon** – the most space-saving style; one click drops down all values including the drives:

![Gauge icon](screenshots/gauge-icon.png)

**History** – chart of the last 2 minutes with all details:

![History](screenshots/history.png)

**Administrator settings** – with live values, drive selection and who may see the disks:

![Settings](screenshots/settings.png)

**Personal settings for every user** – under Profile → Settings → System display:

![User settings](screenshots/user-settings.png)

*(The images show sample values.)*

## Features

- **CPU** – load of all processor cores combined
- **RAM** – memory in use as percent, GB or both
- **GPU** – graphics load, also integrated graphics (e.g. Ryzen 3400G / Radeon Vega), with graphics memory and the video engine used for hardware transcoding
- **JLF** (optional) – usage of Jellyfin itself
- **Clock** (optional) – small digital clock, with or without seconds; position (inside the display, left or right in the header), font and size (based on the server name) can be set, also per user
- **DL / UL** – download and upload speed of the server (Mbit/s or MB/s); the bar shows the share of your line speed. Each can be switched off. Only real network adapters are counted (virtual adapters and Windows filter layers are left out); the adapters can be chosen
- **Disks** – one icon per drive (C:, D: …) after CPU, RAM, GPU, JLF, DL and UL: used, free or both, with bars like the other values. By default only in the drop-down menu, so the header stays tidy (can be changed). Drives can be chosen; visible to administrators and the users you allow
- **7 styles** – with bars, numbers only (coloured), mini bars horizontal, mini bars vertical, each also without percentage, and a **gauge icon** that drops down the values on click; green → yellow → red gradient
- **Video player** – when you move the mouse, the display appears top right right before Sync and Cast, in the selected style
- **Shrinks automatically** – if the header is too full, it switches to mini bars and finally to the gauge icon
- **Colour warning** – yellow from 70 %, red from 90 % (adjustable)
- **Tooltip & history** – hover for details, click for the last 2 minutes
- **Refresh** every 1–10 seconds (default: 2)
- **Position** – next to the search or next to the logo
- **Personal settings for every user** – show/hide values, position, style, history – or hide the display completely
- **Administrators only** (default) – enforced by the server; regular users then see neither the display nor the user settings
- **No hardware details for regular users** (default) – percentages only, no graphics card, no thread count, no GB values
- **10 languages** – German, English, Spanish, French, Italian, Dutch, Polish, Portuguese, Russian, Turkish; automatic (Jellyfin language) or fixed
- **Lightweight** – measures only while someone is watching; nothing is polled in background tabs
- **Windows and Linux** (also Docker), no extra plugins required

## Installation

### Via plugin repository (recommended)

1. Jellyfin → Dashboard → Plugins → Repositories → **+**
2. Name: `Jellyfin System Monitor`, URL:
   ```
   https://raw.githubusercontent.com/djdanby/Jellyfin-System-Monitor/main/manifest.json
   ```
3. Install **Jellyfin System Monitor** from the catalog and restart Jellyfin.


### Manual

1. Download the ZIP from [Releases](https://github.com/djdanby/Jellyfin-System-Monitor/releases).
2. Extract it into a folder `Jellyfin System Monitor_1.0.0.11` inside the Jellyfin plugin folder (e.g. `C:\Jellyfin\Server\Data\plugins` or `/var/lib/jellyfin/plugins`).
3. Restart Jellyfin and reload the page in your browser.

## Settings

Dashboard → Plugins → **System Monitor** (also in the dashboard menu). Live values at the top, **(?) Help & overview** at the bottom. Changes apply immediately, no restart needed.

| Setting | Default |
|---|---|
| Language | automatic (Jellyfin language) |
| Show the display | on |
| Visible to administrators only | on |
| No hardware details for regular users | on |
| Show CPU / RAM / GPU | on / on / on |
| Jellyfin's own usage (JLF) | off |
| Clock | off |
| Download / Upload (DL / UL) | on / on, Mbit/s, line 1000 Mbit/s |
| Click opens history | on |
| Show disks | on, used + free, all drives |
| Disks only in the drop-down menu | on |
| Who sees the disks | administrators (plus chosen users) |
| Position | top right (next to the search) |
| Style | gauge icon (click drops down all values) |
| Show RAM as | percent + GB |
| Shrink automatically when space is short | on |
| Refresh every … seconds | 2 (1–10) |
| Yellow from / Red from | 70 % / 90 % |


## Technical

- API: `GET /SystemMonitor/Stats`, `POST /SystemMonitor/MyPrefs`, `GET /SystemMonitor/I18n`, local repository `GET /SystemMonitor/Repository/manifest.json`
- Windows: `GetSystemTimes` / `GlobalMemoryStatusEx`, GPU via the performance counters “GPU Engine” / “GPU Adapter Memory” (AMD, Intel, NVIDIA)
- Linux: `/proc/stat` / `/proc/meminfo`, GPU via amdgpu sysfs or `nvidia-smi`
- The display is injected into Jellyfin Web's `index.html` by script

---

## Deutsch

**Jellyfin System Monitor** zeigt die **CPU-, RAM- und GPU-Auslastung und die Festplattenbelegung des Servers live in der Kopfleiste** von Jellyfin – auf der Startseite direkt neben der Suche.


### Funktionen

- **CPU** – Auslastung aller Prozessorkerne zusammen
- **RAM** – belegter Arbeitsspeicher in Prozent, GB oder beidem
- **GPU** – Auslastung der Grafik, auch der Grafik im Prozessor (z. B. Ryzen 3400G / Radeon Vega), mit Grafikspeicher und Video-Engine fürs Hardware-Transcoding
- **JLF** (optional) – Verbrauch nur von Jellyfin selbst
- **Uhrzeit** (optional) – kleine Digitaluhr, mit oder ohne Sekunden; Position (in der Anzeige, links oder rechts in der Kopfleiste), Schriftart und Größe (ausgehend vom Servernamen) einstellbar, auch pro Benutzer
- **DL / UL** – Download- und Upload-Geschwindigkeit des Servers (Mbit/s oder MB/s); der Balken zeigt den Anteil an deiner Leitung. Beide einzeln abschaltbar. Gezählt werden nur echte Netzwerkkarten (virtuelle Adapter und Windows-Filterschichten nicht); die Karten sind auswählbar
- **Festplatten** – je Laufwerk ein eigenes Symbol (C:, D: …) nach CPU, RAM, GPU, JLF, DL und UL: belegt, frei oder beides, mit Balken wie die anderen Werte. Standardmäßig nur im Klappmenü, damit die Kopfleiste nicht überfüllt wird (umstellbar). Laufwerke auswählbar; sichtbar für Administratoren und die Benutzer, die du freigibst
- **7 Darstellungen** – mit Balken, nur Zahlen (farbig), Mini-Balken waagerecht, Mini-Balken senkrecht, jeweils auch ohne Prozentzahl, und ein **Tacho-Symbol**, das die Werte beim Klick aufklappt; Farbverlauf grün → gelb → rot
- **Video-Player** – bei Mausbewegung erscheint die Anzeige oben rechts direkt vor Sync und Cast, in der eingestellten Darstellung
- **Automatisch kleiner** – ist die Kopfleiste zu voll, schaltet die Anzeige auf Mini-Balken und zuletzt auf das Tacho-Symbol um
- **Farbwarnung** – gelb ab 70 %, rot ab 90 % (einstellbar)
- **Tooltip & Verlauf** – Maus drüber zeigt Details, Klick den Verlauf der letzten 2 Minuten
- **Aktualisierung** alle 1–10 Sekunden (Standard: 2)
- **Position** – neben der Suche oder neben dem Logo
- **Eigene Einstellungen für jeden Benutzer** – unter Profil → Einstellungen → System-Anzeige: Werte ein-/ausblenden, Position, Darstellung, Verlauf – oder alles ausblenden
- **Nur für Administratoren** (Standard) – das prüft der Server; normale Benutzer sehen dann weder die Anzeige noch die Benutzer-Einstellungen
- **Keine Hardware-Details für normale Benutzer** (Standard) – nur Prozentwerte, keine Grafikkarte, keine Threads, keine GB-Angaben
- **10 Sprachen** – Deutsch, Englisch, Spanisch, Französisch, Italienisch, Niederländisch, Polnisch, Portugiesisch, Russisch, Türkisch; automatisch nach der Jellyfin-Sprache oder fest einstellbar
- **Sparsam** – gemessen wird nur, solange jemand zuschaut
- **Windows und Linux** (auch Docker), keine Zusatz-Plugins nötig

### Installation

**Über das Plugin-Repository (empfohlen):** Dashboard → Plugins → Repositorys → **+**, Name `Jellyfin System Monitor`, URL `https://raw.githubusercontent.com/djdanby/Jellyfin-System-Monitor/main/manifest.json`. Danach **Jellyfin System Monitor** im Katalog installieren und Jellyfin neu starten.

**Lokales Repository (ohne GitHub):** Das Plugin stellt seinen Katalog-Eintrag auch selbst vom eigenen Server bereit: `http://DEIN-SERVER:8096/SystemMonitor/Repository/manifest.json` als Repository eintragen – dann stehen Entwickler und Repository auf der Plugin-Seite, auch ohne Internet.

**Manuell:** ZIP aus den [Releases](https://github.com/djdanby/Jellyfin-System-Monitor/releases) in einen Ordner `Jellyfin System Monitor_1.0.0.11` im Jellyfin-Plugin-Ordner entpacken, Jellyfin neu starten und die Seite neu laden.

### Einstellungen

Dashboard → Plugins → **System Monitor**. Oben laufen die Werte live mit, unten gibt es eine **(?) Hilfe & Übersicht**. Änderungen wirken sofort, ohne Neustart. Die Standardwerte stehen in der Tabelle oben: Nach der Installation erscheint oben nur das kleine Tacho-Symbol; ein Klick klappt alle Werte auf. Die Darstellung lässt sich jederzeit umstellen.
