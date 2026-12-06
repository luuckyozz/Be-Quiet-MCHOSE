# Be Quiet, MCHOSE

Silence the voice prompts on the MCHOSE V9 Pro (and its C-Media CM2025 siblings).

> This is a fork of **[Ashbborn/Be-Quiet-MCHOSE](https://github.com/Ashbborn/Be-Quiet-MCHOSE)**.
> All the hard part is Ashbborn's work: reverse-engineering the AOTA firmware format, its
> encryption and the flash protocol, plus the original patcher and flasher. This fork builds on
> top of it (hide mode, the flasher assistant, the tray app and the Portuguese translation).
> See [Credits](#credits).

The MCHOSE V9 Pro wireless headset speaks a voice prompt every time you toggle the mic mute,
and it hard-mutes whatever you're listening to for a second or two while it talks. On Chinese
firmware it's in Chinese; on the international firmware it's in English. There is no setting to
turn it off, and the official app can't either.

This repo lets you silence specific prompts (the mic on/off ones, by default) by patching the
firmware and flashing it back over the 2.4G dongle, entirely from the browser. Everything except
the prompts you choose stays exactly as it was, including the low-battery warning.

There are two modes:

- **Silence** (`python build_firmware.py firmware.bin 8 9`): the prompt still "plays", but as
  comfort noise. The ~1.5s audio mute stays.
- **Hide** (`python build_firmware.py firmware.bin --hide 8 9`): the firmware no longer finds the
  prompt at all, so it skips it, **and the ~1.5s audio mute goes away with it**. Your music or game
  audio keeps playing when you toggle the mic.

> [!CAUTION]
> **Flashing is entirely at your own risk.** The flasher does its best to prevent failures (it
> checks the firmware file, refuses already-modified images, requires you to confirm your stock
> backup, and warns you when the tab loses focus), but I take no responsibility for problems caused
> by not following the steps correctly, or for anything else that happens to your headset.
> Whoever chooses to flash takes on the whole risk.
>
> **Gravar firmware é por sua conta e risco.** O flasher tenta ao máximo evitar falhas (confere o
> arquivo, recusa firmware já modificado, exige que você confirme o backup do original e avisa se
> a aba perder o foco), mas eu não me responsabilizo por problemas causados por não seguir os
> passos corretamente, nem por qualquer outra coisa que aconteça com o seu fone. O risco é todo
> de quem decide gravar.

## The easy way: the flasher assistant

Open **<https://luuckyozz.github.io/Be-Quiet-MCHOSE/>** in Chrome or Edge (Portuguese and English;
the page is also [`index.html`](index.html) in this repo). It walks you
through everything in four steps, with no Python and nothing to install:

1. **Choose** what to remove: mic prompts (recommended), mic + battery prompts, back to factory
   stock, or a custom set of prompt groups.
2. **Firmware:** one click downloads the official image from MCHOSE's server, then you drag it
   onto the page. The page checks it and builds the patched image right in the browser, byte for
   byte the same as `build_firmware.py --hide`. MCHOSE's server doesn't allow pages to download
   the file directly, so the drag step can't be skipped; the stock file is remembered in the
   browser for next time.
3. **Connect** the 2.4G dongle.
4. **Flash:** select your stock file again to confirm the backup is on your computer, then flash.

The manual way below (Python + `flasher.html`) still works and gives full control.

## Tray app: beeps, battery and EQ

If you remove the mic and battery prompts, the headset no longer tells you when you mute or when
the battery is low. [`tray-app/`](tray-app/) is a small native Windows app (C#, about 12 MB of
RAM) that brings that back from the PC side, with short, quiet beeps that don't get in the way:

- beeps when you mute and unmute (detected from the mic signal itself),
- reads the battery over the dongle (HID), shows it on the tray icon and beeps at 20/10/5%,
- a 10-band equalizer with MCHOSE's presets, so the official app doesn't need to stay open.

Download `AvisosMchose.exe` from the [Releases](https://github.com/luuckyozz/Be-Quiet-MCHOSE/releases)
page, or build it yourself with `tray-app\build.cmd`, which uses the MSBuild that ships with
Windows, so no SDK is needed (`BeQuiet.Tray.csproj` also opens in Visual Studio). Details in
[tray-app/README.md](tray-app/README.md) (Portuguese).

## How it works

The headset uses an undocumented C-Media CM2025 chip and an "AOTA" firmware format that nobody
had reverse-engineered before. The format, the (trivial) encryption, and the flash protocol are
written up in [DECRYPTION.md](DECRYPTION.md) if you want the details.

## What this can and can't do

- **Silence a prompt:** yes. The chosen clip plays comfort-noise (near silence) instead of speech.
- **Remove the ~1.5s audio mute of a prompt:** yes, with hide mode. The mute only happens while a
  prompt is played; a prompt the firmware can't find is skipped together with its mute.
- **Replace a prompt with your own voice:** no. The audio uses a proprietary C-Media codec that
  has no public encoder, so you can swap the language only by flashing MCHOSE's own English
  firmware, not by inserting your own clip.
- **Make a prompt shorter (e.g. a short beep):** not yet. The clip directory has a second
  scrambling layer that hasn't been worked out, so clip lengths can't be edited. See
  [DECRYPTION.md](DECRYPTION.md#the-clip-directory-sdfs-index).

This has been done and confirmed on a real V9 Pro. The chip accepts repacked images (no signature
check), and re-flashing the stock firmware fully reverses everything.

## Requirements

- Windows, with Chrome or Edge (the flasher uses WebHID, which Firefox doesn't support).
- Python 3 (only for the manual way).
- The headset's 2.4G USB dongle. Bluetooth cannot be used for flashing.

## Manual steps

1. **Get your stock firmware.** Open the MCHOSE OTA config and download the headset image you want
   as your base. The English headset firmware is the `headset` entry with `type` `1`:
   - config: `https://cdn.mchose.com.cn/OTA/PC/prod/otaFile/otaConfig_prod.json`
   - file:   `https://cdn.mchose.com.cn/OTA/PC/prod/otaFile/V9Pro/headset/<fileName>.bin`

   Keep this file. It's your recovery image. (Firmware is MCHOSE's; it isn't redistributed here.)

2. **See the clips:**

   ```
   python build_firmware.py firmware.bin
   ```

   On English V9 Pro firmware, clip 8 is mic-on and clip 9 is mic-off.

3. **Build the patched image.** Pick one mode:

   ```
   python build_firmware.py firmware.bin --hide 8 9     # no prompt and no audio mute (recommended)
   python build_firmware.py firmware.bin 8 9            # prompt replaced by silence, mute stays
   ```

   Both write `firmware_noop.bin` (byte-identical to stock, for testing the flash path) plus the
   real one: `firmware_hidden.bin` or `firmware_silenced.bin`. Only the chosen clips and their
   CRCs change.

   Hide mode copies another clip's whole directory entry over the targets (entry 7 by default;
   change it with `--donor N`). The donor's own prompt keeps working. See
   [Hide mode](#hide-mode-details) below.

4. **Flash.** Plug in the dongle, power the headset on near the PC, and open `flasher.html` in
   Chrome/Edge. Connect, flash `firmware_noop.bin` first to prove the path works on your unit, then
   flash `firmware_silenced.bin`. Keep the browser tab in the foreground for the whole flash; a
   background tab gets throttled and the headset aborts after about 10 seconds.

5. **Test.** Press the mic button. The prompt should be gone; everything else still speaks. With
   hide mode, play some music while you toggle the mic: it should keep playing without a gap.
   Since there is no voice confirmation anymore, check the mic state on the mic LED or in your
   voice app.

## Hide mode details

Tested on a real V9 Pro, English firmware 1.0.1.5 (`1015.bin`, the current OTA headset image):

| Build | Mute the mic | Unmute the mic | Other prompts |
| --- | --- | --- | --- |
| stock | voice + ~1.5s audio mute | voice + ~1.5s audio mute | normal |
| `--hide 8` | **no voice, no audio mute** | voice + audio mute | normal |
| `--hide 8 9` | **no voice, no audio mute** | **no voice, no audio mute** | normal |

The mic itself mutes and unmutes normally in every case. On this unit, entry 8 is the prompt
played when you *mute* the mic and entry 9 the one played when you *unmute* it.

Why it works: each prompt has a 32-byte entry in the voice bank's directory (name, position,
size, checksum). Copying a whole entry over another one leaves two entries pointing at the
donor's clip and none for the target, so the firmware doesn't find the target prompt and skips
it. The audio mute is tied to *playing* a prompt, not to the mic button, so it's skipped too.
Entries are copied whole, never edited field by field, because their contents are still
scrambled (see [DECRYPTION.md](DECRYPTION.md#the-clip-directory-sdfs-index)).

Not tested yet: hide mode on Chinese firmware or on other models, and which prompt entry 7
(the default donor) is. If a prompt you didn't target goes quiet, try another `--donor`.

## Recovery

Flash your stock `.bin` again with the same tool, or run MCHOSE's official OTA. A failed/partial
flash is discarded by the headset and it boots back to stock, so a clean re-flash recovers it.

## Other V9-series headsets

The X9, V9 Turbo, G9 Pro and S9 Pro use the same chip and format, so the method works, but the clip
indices might be different. Run the list command on their firmware and find the mic clips by
bisection (silence a group, flash, test which prompts went quiet, narrow down). See
[docs/clip-map.md](docs/clip-map.md).

## Warning

You're modifying firmware on your own hardware at your own risk. It worked cleanly here and is
reversible, but nobody can promise your unit or a future firmware revision behaves identically.
Always keep your stock image, flash the no-op first, and don't interrupt a flash.

The flasher and the assistant try hard to prevent failures, but I take no responsibility for
problems caused by not following the steps correctly, or for any other damage. Flashing is purely
at the risk of whoever chooses to do it. / O flasher e o assistente tentam ao máximo evitar falhas,
mas não me responsabilizo por problemas causados por não seguir os passos corretamente, nem por
qualquer outro dano. Gravar é puro risco de quem decidir fazer.

## Credits

- **[Ashbborn](https://github.com/Ashbborn)**, author of the
  [original project](https://github.com/Ashbborn/Be-Quiet-MCHOSE): reverse-engineered the CM2025
  "AOTA" firmware format, its encryption and the OTA flash protocol (all written up in
  [DECRYPTION.md](DECRYPTION.md)), and wrote `build_firmware.py`, the WebHID flasher and the clip
  map. Without that groundwork none of this fork would exist.
- **[luuckyozz](https://github.com/luuckyozz)**, this fork: hide mode (no prompt and no audio mute),
  the flasher assistant (`index.html`), the tray app (`tray-app/`) and the Portuguese version.

## License

[MIT](LICENSE). The original copyright notice by Ashbborn is kept, as the license requires.
