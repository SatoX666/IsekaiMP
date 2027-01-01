# Isekai Multiplayer Compatibility

Experimental, AI-generated compatibility patch for RimWorld 1.6 and Zetrith's Multiplayer.

## Supported mods

- Isekai RPG Leveling
- Mana Odyssey
- The Guild
- Isekai Dungeons
- Isekai Creatures

The patch loads modules for active mods. Harmony and Multiplayer are required. Load the patch after Multiplayer and the Isekai mods, and use identical mod versions and settings on every client.

## Testing and known limitations

The patch was compiled against the development setup. Full two-client stability has not been verified. Possible issues include desyncs, spell effects missing, duplicated actions, UI errors, and save or reconnect problems. Test dungeon transitions and caravan reforming carefully. Back up saves before testing.

## Feedback

Report bugs in the [Steam Workshop discussion](https://steamcommunity.com/workshop/filedetails/discussion/3867920329/743821739169095989/) or open an [issue](https://github.com/SatoX666/IsekaiMP/issues) if you have access to this private repository. Include the Multiplayer desync report, both Player.log files, mod versions, load order and reproduction steps. Remove personal data from logs before sharing.

### Contact

- Discord: `SatoX666`
- Telegram: [@SatoX666](https://t.me/SatoX666)
- Feedback languages: Russian / English
- Языки обратной связи: русский / английский

## AI disclosure

The patch and documentation were generated with OpenAI Codex. Multiplayer testing is still needed.

## Steam Workshop and Russian documentation

- [Workshop preparation](Workshop/README.md)
- [English description](Workshop/Description-EN.txt)
- [Russian description](Workshop/Description-RU.txt)
- [Russian README](README-RU.md)

Run `Workshop/Build-WorkshopPackage.ps1` to create the clean mod archive under `artifacts`. The archive contains the mod files and preview. Source code is in `Source`.
