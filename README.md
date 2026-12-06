# Be Quiet, MCHOSE

Silence the voice prompts on the MCHOSE V9 Pro (and its C-Media CM2025 siblings).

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
- Python 3.
- The headset's 2.4G USB dongle. Bluetooth cannot be used for flashing.

## Steps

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

## License

[MIT](LICENSE).
