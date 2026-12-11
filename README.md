# Link Control

Удалённый доступ к вашему ПК из любого браузера. Три части: слепой ретранслятор на
Cloudflare Durable Objects, статический веб-клиент на Vercel и WPF-хост под
.NET Framework 4.8 с Liquid Glass интерфейсом.

- **Web:** https://link-control.vercel.app
- **Relay:** `wss://link-control-relay.appleiiddd.workers.dev`
- **Сборка MSIX:** `.github/workflows/build-msix.yml` (unsigned, GitHub Actions)

## Структура

| Путь | Что это |
|---|---|
| `relay/` | Cloudflare Worker + Durable Object `RelayRoom` (2 файла, без `node_modules`) |
| `web/` | Статический клиент: `index.html`, `styles.css`, `app.js`, `config.json`, `privacy.html` |
| `desktop/` | WPF-хост: захват экрана, ввод, QR, E2E, Store, 10 языков |
| `packaging/` | `AppxManifest.xml`, генератор PNG-ассетов, workflow MSIX |

## Протокол LC01

Один бинарный формат для C# и WebCrypto.

- Ключи: `PBKDF2-SHA256(PIN ":" deviceId, salt, 10 000)` → 64 байта (AES + HMAC).
- Конверт: `[0x10][iv 16][ciphertext][hmac 32]`, HMAC по `0x10 || iv || ciphertext`.
- `0x02` HELLO_CLIENT → `0x01` HELLO_HOST (соль), `0x03` LOCKED (30 с после 5 ошибок).
- `0x20` AUTH_REQ ("LC01"), `0x21` AUTH_OK (Pro, мониторы, активный, W×H).
- `0x30` FRAME_TILES (64×64 JPEG-тайлы, seq + ACK), `0x31` FRAME_ACK, `0x32` CURSOR_POS.
- `0x40` INPUT_MOUSE, `0x41` INPUT_KEY, `0x50` CLIPBOARD.
- `0x60` PRO_CMD, `0x61..0x63` FILE_META / FILE_CHUNK (32 KB) / FILE_END.

## Локальная сборка

```powershell
# Desktop (нужен MSBuild из Visual Studio + .NET Framework 4.8 targeting pack)
msbuild desktop/LinkControl.csproj /p:Configuration=Release

# Relay (без node_modules в репозитории)
npx wrangler deploy --config relay/wrangler.toml

# Web — сборки нет, статика
vercel deploy --prod web
```

## Microsoft Store

1. Partner Center → зарезервировать имя `Link Control`.
2. Подставить выданные `Identity Name` и `Publisher` в `packaging/AppxManifest.xml`.
3. Создать Durable Add-on за $1 и заменить `StoreService.ProAddOnId` в
   `desktop/Core/Store.cs`.
4. Запустить workflow `build-msix` → скачать `LinkControl.msix` → загрузить в Partner Center.

Адрес ретранслятора меняется в `web/config.json` (`relay`) без пересборки приложения:
десктоп читает его с Vercel при старте (таймаут 2.5 с, локальный кэш, fallback на
зашитые значения).

## Безопасность

Ретранслятор не парсит шифротекст, не пишет в `ctx.storage` и не держит таймеров —
комната гибернирует между кадрами. PIN одноразовый и меняется кнопкой «Остановить
доступ». Ключ выводится только на устройствах.
