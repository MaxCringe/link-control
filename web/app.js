/* Link Control — zero-build web client.
 * Protocol: LC01 binary frames over WSS relay, E2EE AES-256-CBC + HMAC-SHA256.
 */
(function () {
  'use strict';

  var FALLBACK = {
    relay: 'wss://link-control-relay.appleiiddd.workers.dev',
    site: 'https://link-control.vercel.app',
    proPrice: '$1'
  };

  var LANGS = [
    ['en', 'English'], ['ru', 'Русский'], ['uk', 'Українська'], ['es', 'Español'], ['de', 'Deutsch'],
    ['fr', 'Français'], ['pt', 'Português'], ['zh', '中文'], ['ja', '日本語'], ['pl', 'Polski']
  ];

  var I18N = {
    en: {
      app: 'Link Control', appSub: 'Remote access', loginTitle: 'Connect to PC',
      loginHint: 'Enter the device ID and the one-time PIN shown on your computer.',
      idLabel: 'Device ID', pinLabel: 'One-time PIN', connect: 'Connect', connecting: 'Connecting…',
      stop: 'Disconnect', ready: 'Ready', online: 'Online · E2E', offline: 'Offline',
      e2e: 'E2E AES-256 · No install', f1t: 'Zero lag', f1d: '128×128 tiles, adaptive JPEG and frame ACK control.',
      f2t: 'On-device encryption', f2d: 'AES-256-CBC + HMAC-SHA256. The key never leaves the browser.',
      f3t: 'Phone as a touchpad', f3d: 'Relative cursor, gestures, keyboard and clipboard.',
      touchpad: 'Touchpad', keyboard: 'Keyboard', clipboard: 'Clipboard', pro: 'Pro $1',
      proHint: 'Pro features unlock in the Windows app (Microsoft Store, $1).',
      monitors: 'Monitor', crisp: 'Crisp', lock: 'Lock PC', desktop: 'Desktop', volUp: 'Volume +',
      volDown: 'Volume −', mute: 'Mute', shot: 'Screenshot',
      touchHint: 'One finger moves · tap = LMB · two fingers scroll and zoom',
      waiting: 'Waiting for frames…', privacy: 'Privacy', sessionNote: 'Session: E2E AES-256',
      sound: 'Sound', theme: 'Theme', fullscreen: 'Fullscreen', copied: 'Copied', clipReceived: 'Clipboard from PC',
      paste: 'Paste', free: 'Free', errId: 'Enter the 9-digit device ID.', errPin: 'The PIN must be 6 digits.',
      errLock: 'Too many attempts. Wait 30 seconds.', errHost: 'Host is offline or the PIN is wrong.',
      errBad: 'Connection failed. Check the ID and PIN.'
    },
    ru: {
      app: 'Link Control', appSub: 'Удалённый доступ', loginTitle: 'Подключение к ПК',
      loginHint: 'Введите ID устройства и одноразовый PIN с экрана компьютера.',
      idLabel: 'ID устройства', pinLabel: 'Одноразовый PIN', connect: 'Подключиться', connecting: 'Подключение…',
      stop: 'Отключиться', ready: 'Готово', online: 'Онлайн · E2E', offline: 'Не в сети',
      e2e: 'E2E AES-256 · Без установки', f1t: 'Нулевая задержка', f1d: 'Тайлы 128×128, адаптивный JPEG и ACK-контроль кадра.',
      f2t: 'Шифрование на устройстве', f2d: 'AES-256-CBC + HMAC-SHA256. Ключ не покидает браузер.',
      f3t: 'Телефон как тачпад', f3d: 'Относительный курсор, жесты, клавиатура и буфер обмена.',
      touchpad: 'Тачпад', keyboard: 'Клавиатура', clipboard: 'Буфер', pro: 'Pro $1',
      proHint: 'Pro-функции включаются в приложении для Windows (Microsoft Store, $1).',
      monitors: 'Монитор', crisp: 'Crisp', lock: 'Блокировка', desktop: 'Рабочий стол', volUp: 'Громче',
      volDown: 'Тише', mute: 'Без звука', shot: 'Скриншот',
      touchHint: 'Один палец — курсор · тап — ЛКМ · два пальца — скролл и зум',
      waiting: 'Ожидание кадров…', privacy: 'Конфиденциальность', sessionNote: 'Сессия: E2E AES-256',
      sound: 'Звук', theme: 'Тема', fullscreen: 'Во весь экран', copied: 'Скопировано', clipReceived: 'Буфер с ПК',
      paste: 'Вставить', free: 'Free', errId: 'Введите 9-значный ID устройства.', errPin: 'PIN должен содержать 6 цифр.',
      errLock: 'Слишком много попыток. Подождите 30 секунд.', errHost: 'Хост не в сети или PIN неверный.',
      errBad: 'Не удалось подключиться. Проверьте ID и PIN.'
    },
    uk: {
      app: 'Link Control', appSub: 'Віддалений доступ', loginTitle: 'Підключення до ПК',
      loginHint: 'Введіть ID пристрою та одноразовий PIN з екрана комп’ютера.',
      idLabel: 'ID пристрою', pinLabel: 'Одноразовий PIN', connect: 'Підключитися', connecting: 'Підключення…',
      stop: 'Від’єднатися', ready: 'Готово', online: 'Онлайн · E2E', offline: 'Не в мережі',
      e2e: 'E2E AES-256 · Без встановлення', f1t: 'Нульова затримка', f1d: 'Тайли 128×128, адаптивний JPEG і ACK-контроль кадру.',
      f2t: 'Шифрування на пристрої', f2d: 'AES-256-CBC + HMAC-SHA256. Ключ не залишає браузер.',
      f3t: 'Телефон як тачпад', f3d: 'Відносний курсор, жести, клавіатура й буфер обміну.',
      touchpad: 'Тачпад', keyboard: 'Клавіатура', clipboard: 'Буфер', pro: 'Pro $1',
      proHint: 'Pro-функції вмикаються у застосунку для Windows (Microsoft Store, $1).',
      monitors: 'Монітор', crisp: 'Crisp', lock: 'Блокування', desktop: 'Робочий стіл', volUp: 'Гучніше',
      volDown: 'Тихіше', mute: 'Без звуку', shot: 'Скріншот',
      touchHint: 'Один палець — курсор · тап — ЛКМ · два пальці — скрол і зум',
      waiting: 'Очікування кадрів…', privacy: 'Конфіденційність', sessionNote: 'Сесія: E2E AES-256',
      sound: 'Звук', theme: 'Тема', fullscreen: 'На весь екран', copied: 'Скопійовано', clipReceived: 'Буфер з ПК',
      paste: 'Вставити', free: 'Free', errId: 'Введіть 9-значний ID пристрою.', errPin: 'PIN має містити 6 цифр.',
      errLock: 'Забагато спроб. Зачекайте 30 секунд.', errHost: 'Хост не в мережі або PIN неправильний.',
      errBad: 'Не вдалося підключитися. Перевірте ID і PIN.'
    },
    es: {
      app: 'Link Control', appSub: 'Acceso remoto', loginTitle: 'Conectar al PC',
      loginHint: 'Introduce el ID del dispositivo y el PIN de un solo uso de tu ordenador.',
      idLabel: 'ID del dispositivo', pinLabel: 'PIN de un solo uso', connect: 'Conectar', connecting: 'Conectando…',
      stop: 'Desconectar', ready: 'Listo', online: 'En línea · E2E', offline: 'Sin conexión',
      e2e: 'E2E AES-256 · Sin instalación', f1t: 'Cero latencia', f1d: 'Mosaicos 128×128, JPEG adaptativo y control de ACK.',
      f2t: 'Cifrado en el dispositivo', f2d: 'AES-256-CBC + HMAC-SHA256. La clave nunca sale del navegador.',
      f3t: 'Móvil como touchpad', f3d: 'Cursor relativo, gestos, teclado y portapapeles.',
      touchpad: 'Touchpad', keyboard: 'Teclado', clipboard: 'Portapapeles', pro: 'Pro $1',
      proHint: 'Las funciones Pro se activan en la app de Windows (Microsoft Store, $1).',
      monitors: 'Monitor', crisp: 'Crisp', lock: 'Bloquear PC', desktop: 'Escritorio', volUp: 'Volumen +',
      volDown: 'Volumen −', mute: 'Silencio', shot: 'Captura',
      touchHint: 'Un dedo mueve · toque = clic · dos dedos scroll y zoom',
      waiting: 'Esperando fotogramas…', privacy: 'Privacidad', sessionNote: 'Sesión: E2E AES-256',
      sound: 'Sonido', theme: 'Tema', fullscreen: 'Pantalla completa', copied: 'Copiado', clipReceived: 'Portapapeles del PC',
      paste: 'Pegar', free: 'Free', errId: 'Introduce el ID de 9 dígitos.', errPin: 'El PIN debe tener 6 dígitos.',
      errLock: 'Demasiados intentos. Espera 30 segundos.', errHost: 'El host está desconectado o el PIN es incorrecto.',
      errBad: 'No se pudo conectar. Revisa el ID y el PIN.'
    },
    de: {
      app: 'Link Control', appSub: 'Fernzugriff', loginTitle: 'Mit PC verbinden',
      loginHint: 'Geräte-ID und Einmal-PIN vom Computerbildschirm eingeben.',
      idLabel: 'Geräte-ID', pinLabel: 'Einmal-PIN', connect: 'Verbinden', connecting: 'Verbinde…',
      stop: 'Trennen', ready: 'Bereit', online: 'Online · E2E', offline: 'Offline',
      e2e: 'E2E AES-256 · Ohne Installation', f1t: 'Keine Verzögerung', f1d: '128×128-Kacheln, adaptives JPEG und Frame-ACK.',
      f2t: 'Verschlüsselung am Gerät', f2d: 'AES-256-CBC + HMAC-SHA256. Der Schlüssel bleibt im Browser.',
      f3t: 'Handy als Touchpad', f3d: 'Relativer Cursor, Gesten, Tastatur und Zwischenablage.',
      touchpad: 'Touchpad', keyboard: 'Tastatur', clipboard: 'Zwischenablage', pro: 'Pro $1',
      proHint: 'Pro-Funktionen werden in der Windows-App freigeschaltet (Microsoft Store, $1).',
      monitors: 'Monitor', crisp: 'Crisp', lock: 'PC sperren', desktop: 'Desktop', volUp: 'Lauter',
      volDown: 'Leiser', mute: 'Stumm', shot: 'Screenshot',
      touchHint: 'Ein Finger bewegt · Tippen = LMB · zwei Finger scrollen und zoomen',
      waiting: 'Warte auf Frames…', privacy: 'Datenschutz', sessionNote: 'Sitzung: E2E AES-256',
      sound: 'Ton', theme: 'Design', fullscreen: 'Vollbild', copied: 'Kopiert', clipReceived: 'Zwischenablage vom PC',
      paste: 'Einfügen', free: 'Free', errId: 'Bitte 9-stellige Geräte-ID eingeben.', errPin: 'Der PIN muss 6 Ziffern haben.',
      errLock: 'Zu viele Versuche. 30 Sekunden warten.', errHost: 'Host offline oder PIN falsch.',
      errBad: 'Verbindung fehlgeschlagen. ID und PIN prüfen.'
    },
    fr: {
      app: 'Link Control', appSub: 'Accès distant', loginTitle: 'Se connecter au PC',
      loginHint: 'Saisissez l’ID de l’appareil et le PIN à usage unique affiché sur l’ordinateur.',
      idLabel: 'ID de l’appareil', pinLabel: 'PIN à usage unique', connect: 'Se connecter', connecting: 'Connexion…',
      stop: 'Déconnecter', ready: 'Prêt', online: 'En ligne · E2E', offline: 'Hors ligne',
      e2e: 'E2E AES-256 · Sans installation', f1t: 'Zéro latence', f1d: 'Tuiles 128×128, JPEG adaptatif et contrôle ACK.',
      f2t: 'Chiffrement sur l’appareil', f2d: 'AES-256-CBC + HMAC-SHA256. La clé ne quitte jamais le navigateur.',
      f3t: 'Téléphone en touchpad', f3d: 'Curseur relatif, gestes, clavier et presse-papiers.',
      touchpad: 'Touchpad', keyboard: 'Clavier', clipboard: 'Presse-papiers', pro: 'Pro $1',
      proHint: 'Les fonctions Pro s’activent dans l’app Windows (Microsoft Store, $1).',
      monitors: 'Écran', crisp: 'Crisp', lock: 'Verrouiller', desktop: 'Bureau', volUp: 'Volume +',
      volDown: 'Volume −', mute: 'Muet', shot: 'Capture',
      touchHint: 'Un doigt déplace · tap = clic · deux doigts défilent et zooment',
      waiting: 'En attente des images…', privacy: 'Confidentialité', sessionNote: 'Session : E2E AES-256',
      sound: 'Son', theme: 'Thème', fullscreen: 'Plein écran', copied: 'Copié', clipReceived: 'Presse-papiers du PC',
      paste: 'Coller', free: 'Free', errId: 'Saisissez l’ID à 9 chiffres.', errPin: 'Le PIN doit contenir 6 chiffres.',
      errLock: 'Trop de tentatives. Attendez 30 secondes.', errHost: 'Hôte hors ligne ou PIN incorrect.',
      errBad: 'Connexion impossible. Vérifiez l’ID et le PIN.'
    },
    pt: {
      app: 'Link Control', appSub: 'Acesso remoto', loginTitle: 'Conectar ao PC',
      loginHint: 'Digite o ID do dispositivo e o PIN de uso único exibido no computador.',
      idLabel: 'ID do dispositivo', pinLabel: 'PIN de uso único', connect: 'Conectar', connecting: 'Conectando…',
      stop: 'Desconectar', ready: 'Pronto', online: 'Online · E2E', offline: 'Offline',
      e2e: 'E2E AES-256 · Sem instalação', f1t: 'Sem atraso', f1d: 'Blocos 128×128, JPEG adaptativo e controle de ACK.',
      f2t: 'Criptografia no dispositivo', f2d: 'AES-256-CBC + HMAC-SHA256. A chave nunca sai do navegador.',
      f3t: 'Celular como touchpad', f3d: 'Cursor relativo, gestos, teclado e área de transferência.',
      touchpad: 'Touchpad', keyboard: 'Teclado', clipboard: 'Área de transferência', pro: 'Pro $1',
      proHint: 'Os recursos Pro são ativados no app do Windows (Microsoft Store, $1).',
      monitors: 'Monitor', crisp: 'Crisp', lock: 'Bloquear PC', desktop: 'Área de trabalho', volUp: 'Volume +',
      volDown: 'Volume −', mute: 'Mudo', shot: 'Captura',
      touchHint: 'Um dedo move · toque = clique · dois dedos rolam e ampliam',
      waiting: 'Aguardando quadros…', privacy: 'Privacidade', sessionNote: 'Sessão: E2E AES-256',
      sound: 'Som', theme: 'Tema', fullscreen: 'Tela cheia', copied: 'Copiado', clipReceived: 'Área de transferência do PC',
      paste: 'Colar', free: 'Free', errId: 'Digite o ID de 9 dígitos.', errPin: 'O PIN deve ter 6 dígitos.',
      errLock: 'Muitas tentativas. Aguarde 30 segundos.', errHost: 'Host offline ou PIN incorreto.',
      errBad: 'Falha na conexão. Verifique o ID e o PIN.'
    },
    zh: {
      app: 'Link Control', appSub: '远程访问', loginTitle: '连接到电脑',
      loginHint: '输入电脑屏幕上显示的设备 ID 和一次性 PIN。',
      idLabel: '设备 ID', pinLabel: '一次性 PIN', connect: '连接', connecting: '正在连接…',
      stop: '断开连接', ready: '就绪', online: '在线 · E2E', offline: '离线',
      e2e: 'E2E AES-256 · 免安装', f1t: '零延迟', f1d: '128×128 分块、自适应 JPEG 与帧 ACK 控制。',
      f2t: '端侧加密', f2d: 'AES-256-CBC + HMAC-SHA256，密钥不离开浏览器。',
      f3t: '手机变触控板', f3d: '相对光标、手势、键盘与剪贴板。',
      touchpad: '触控板', keyboard: '键盘', clipboard: '剪贴板', pro: 'Pro $1',
      proHint: 'Pro 功能在 Windows 应用（Microsoft Store，$1）中解锁。',
      monitors: '显示器', crisp: 'Crisp', lock: '锁定电脑', desktop: '桌面', volUp: '音量 +',
      volDown: '音量 −', mute: '静音', shot: '截图',
      touchHint: '单指移动 · 轻点=左键 · 双指滚动与缩放',
      waiting: '等待画面…', privacy: '隐私', sessionNote: '会话：E2E AES-256',
      sound: '声音', theme: '主题', fullscreen: '全屏', copied: '已复制', clipReceived: '来自电脑的剪贴板',
      paste: '粘贴', free: 'Free', errId: '请输入 9 位设备 ID。', errPin: 'PIN 必须为 6 位数字。',
      errLock: '尝试次数过多，请等待 30 秒。', errHost: '主机离线或 PIN 错误。',
      errBad: '连接失败，请检查 ID 和 PIN。'
    },
    ja: {
      app: 'Link Control', appSub: 'リモートアクセス', loginTitle: 'PC に接続',
      loginHint: 'PC 画面に表示されたデバイス ID とワンタイム PIN を入力してください。',
      idLabel: 'デバイス ID', pinLabel: 'ワンタイム PIN', connect: '接続', connecting: '接続中…',
      stop: '切断', ready: '準備完了', online: 'オンライン · E2E', offline: 'オフライン',
      e2e: 'E2E AES-256 · インストール不要', f1t: 'ゼロ遅延', f1d: '128×128 タイル、適応 JPEG、フレーム ACK 制御。',
      f2t: '端末側で暗号化', f2d: 'AES-256-CBC + HMAC-SHA256。鍵はブラウザ外に出ません。',
      f3t: 'スマホがタッチパッドに', f3d: '相対カーソル、ジェスチャー、キーボード、クリップボード。',
      touchpad: 'タッチパッド', keyboard: 'キーボード', clipboard: 'クリップボード', pro: 'Pro $1',
      proHint: 'Pro 機能は Windows アプリ（Microsoft Store、$1）で有効になります。',
      monitors: 'モニター', crisp: 'Crisp', lock: 'PC をロック', desktop: 'デスクトップ', volUp: '音量 +',
      volDown: '音量 −', mute: 'ミュート', shot: 'スクリーンショット',
      touchHint: '1 本指で移動 · タップで左クリック · 2 本指でスクロールとズーム',
      waiting: 'フレームを待機中…', privacy: 'プライバシー', sessionNote: 'セッション: E2E AES-256',
      sound: 'サウンド', theme: 'テーマ', fullscreen: '全画面', copied: 'コピーしました', clipReceived: 'PC のクリップボード',
      paste: '貼り付け', free: 'Free', errId: '9 桁のデバイス ID を入力してください。', errPin: 'PIN は 6 桁です。',
      errLock: '試行回数が多すぎます。30 秒お待ちください。', errHost: 'ホストがオフラインか PIN が違います。',
      errBad: '接続できません。ID と PIN を確認してください。'
    },
    pl: {
      app: 'Link Control', appSub: 'Zdalny dostęp', loginTitle: 'Połącz z komputerem',
      loginHint: 'Wpisz ID urządzenia i jednorazowy PIN z ekranu komputera.',
      idLabel: 'ID urządzenia', pinLabel: 'Jednorazowy PIN', connect: 'Połącz', connecting: 'Łączenie…',
      stop: 'Rozłącz', ready: 'Gotowe', online: 'Online · E2E', offline: 'Offline',
      e2e: 'E2E AES-256 · Bez instalacji', f1t: 'Zero opóźnień', f1d: 'Kafle 128×128, adaptacyjny JPEG i kontrola ACK.',
      f2t: 'Szyfrowanie na urządzeniu', f2d: 'AES-256-CBC + HMAC-SHA256. Klucz nie opuszcza przeglądarki.',
      f3t: 'Telefon jako touchpad', f3d: 'Względny kursor, gesty, klawiatura i schowek.',
      touchpad: 'Touchpad', keyboard: 'Klawiatura', clipboard: 'Schowek', pro: 'Pro $1',
      proHint: 'Funkcje Pro odblokowuje aplikacja Windows (Microsoft Store, $1).',
      monitors: 'Monitor', crisp: 'Crisp', lock: 'Zablokuj PC', desktop: 'Pulpit', volUp: 'Głośniej',
      volDown: 'Ciszej', mute: 'Wycisz', shot: 'Zrzut ekranu',
      touchHint: 'Jeden palec przesuwa · tap = LPM · dwa palce przewijają i zoomują',
      waiting: 'Oczekiwanie na klatki…', privacy: 'Prywatność', sessionNote: 'Sesja: E2E AES-256',
      sound: 'Dźwięk', theme: 'Motyw', fullscreen: 'Pełny ekran', copied: 'Skopiowano', clipReceived: 'Schowek z PC',
      paste: 'Wklej', free: 'Free', errId: 'Wpisz 9-cyfrowe ID urządzenia.', errPin: 'PIN musi mieć 6 cyfr.',
      errLock: 'Zbyt wiele prób. Poczekaj 30 sekund.', errHost: 'Host offline lub błędny PIN.',
      errBad: 'Nie udało się połączyć. Sprawdź ID i PIN.'
    }
  };

  /* Stage-specific connection errors (merged into every language pack). */
  var CONNECT_ERRORS = {
    en: { errNet: 'Relay unreachable. Check your internet connection.', errHostOffline: 'PC is offline or the device ID is wrong.', errAuth: 'The PC rejected the session: wrong PIN.' },
    ru: { errNet: 'Нет связи с ретранслятором. Проверьте интернет.', errHostOffline: 'ПК не в сети или ID устройства неверный.', errAuth: 'ПК отклонил сессию: неверный PIN.' },
    uk: { errNet: 'Немає зв’язку з ретранслятором. Перевірте інтернет.', errHostOffline: 'ПК не в мережі або ID пристрою неправильний.', errAuth: 'ПК відхилив сесію: неправильний PIN.' },
    es: { errNet: 'Sin conexión con el relé. Revisa tu internet.', errHostOffline: 'El PC está desconectado o el ID es incorrecto.', errAuth: 'El PC rechazó la sesión: PIN incorrecto.' },
    de: { errNet: 'Relay nicht erreichbar. Internetverbindung prüfen.', errHostOffline: 'PC offline oder Geräte-ID falsch.', errAuth: 'PC hat die Sitzung abgelehnt: falscher PIN.' },
    fr: { errNet: 'Relais injoignable. Vérifiez votre connexion.', errHostOffline: 'PC hors ligne ou ID incorrect.', errAuth: 'Le PC a refusé la session : PIN incorrect.' },
    pt: { errNet: 'Relay inacessível. Verifique sua internet.', errHostOffline: 'PC offline ou ID incorreto.', errAuth: 'O PC recusou a sessão: PIN incorreto.' },
    zh: { errNet: '无法连接中继服务器，请检查网络。', errHostOffline: '电脑离线或设备 ID 错误。', errAuth: '电脑拒绝了会话：PIN 错误。' },
    ja: { errNet: 'リレーに接続できません。ネットワークを確認してください。', errHostOffline: 'PC がオフラインか、デバイス ID が違います。', errAuth: 'PC がセッションを拒否しました: PIN が違います。' },
    pl: { errNet: 'Brak połączenia z przekaźnikiem. Sprawdź internet.', errHostOffline: 'PC offline lub błędny ID urządzenia.', errAuth: 'PC odrzucił sesję: błędny PIN.' }
  };
  Object.keys(CONNECT_ERRORS).forEach(function (code) {
    if (I18N[code]) Object.assign(I18N[code], CONNECT_ERRORS[code]);
  });

  var FILE_LABELS = {
    en: 'Send file', ru: 'Отправить файл', uk: 'Надіслати файл', es: 'Enviar archivo',
    de: 'Datei senden', fr: 'Envoyer un fichier', pt: 'Enviar arquivo', zh: '发送文件',
    ja: 'ファイルを送信', pl: 'Wyślij plik'
  };
  Object.keys(FILE_LABELS).forEach(function (code) {
    if (I18N[code]) I18N[code].sendFile = FILE_LABELS[code];
  });

  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };

  var store = {
    get: function (k, d) { try { var v = localStorage.getItem(k); return v === null ? d : v; } catch (e) { return d; } },
    set: function (k, v) { try { localStorage.setItem(k, v); } catch (e) { } }
  };

  var S = {
    config: FALLBACK, lang: 'ru', sound: true, theme: 'dark',
    ws: null, keys: null, authed: false, isPro: false, session: false, connecting: false,
    deviceId: '', pin: '', sw: 0, sh: 0, seq: 0, monCount: 1, activeMon: 0,
    zoom: 1, panX: 0, panY: 0, cursor: { x: 0, y: 0 }, frameChain: Promise.resolve(),
    frameTimes: [], tileCount: 0, decodeErrors: 0, autoconnect: false,
    files: {}, clipText: '', crisp: false, lastMove: 0, lastWheel: 0,
    stage: 'idle', timers: [], localClose: false
  };

  function t(k) {
    var d = I18N[S.lang] || I18N.en;
    return d[k] || I18N.en[k] || k;
  }

  function applyLang(code) {
    S.lang = I18N[code] ? code : 'en';
    store.set('lc_lang', S.lang);
    document.documentElement.lang = S.lang;
    $$('[data-i18n]').forEach(function (el) { el.textContent = t(el.getAttribute('data-i18n')); });
    $$('[data-i18n-title]').forEach(function (el) { el.title = t(el.getAttribute('data-i18n-title')); });
    $('#lang').value = S.lang;
    setStatusPill(S.session ? 'online' : (S.connecting ? 'busy' : 'ready'));
  }

  function applyTheme(theme) {
    S.theme = theme === 'light' ? 'light' : 'dark';
    document.documentElement.setAttribute('data-theme', S.theme);
    store.set('lc_theme', S.theme);
    var meta = document.querySelector('meta[name="theme-color"]');
    if (meta) meta.setAttribute('content', S.theme === 'light' ? '#eaf0f8' : '#070b14');
  }

  function applySound(on) {
    S.sound = !!on;
    $('#soundBtn').setAttribute('aria-pressed', S.sound ? 'true' : 'false');
    store.set('lc_sound', S.sound ? '1' : '0');
  }

  var actx = null;
  function chime(kind) {
    if (!S.sound) return;
    try {
      actx = actx || new (window.AudioContext || window.webkitAudioContext)();
      if (actx.state === 'suspended') actx.resume();
      var now = actx.currentTime;
      var tones = kind === 'err' ? [311, 233] : kind === 'tap' ? [880] : [523.25, 783.99];
      tones.forEach(function (f, i) {
        var o = actx.createOscillator(), g = actx.createGain();
        o.type = 'sine'; o.frequency.value = f;
        var t0 = now + i * 0.075;
        g.gain.setValueAtTime(0.0001, t0);
        g.gain.exponentialRampToValueAtTime(0.12, t0 + 0.02);
        g.gain.exponentialRampToValueAtTime(0.0001, t0 + 0.32);
        o.connect(g); g.connect(actx.destination);
        o.start(t0); o.stop(t0 + 0.34);
      });
    } catch (e) { /* audio unsupported */ }
  }

  function setStatusPill(kind) {
    var chip = $('#statusChip'), txt = $('#statusText');
    chip.className = 'chip' + (kind === 'busy' ? ' busy' : kind === 'off' ? ' off' : '');
    txt.textContent = kind === 'online' ? t('online') : kind === 'busy' ? t('connecting') : kind === 'off' ? t('offline') : t('ready');
  }

  var toastTimer = 0;
  function toast(text, actionLabel, action) {
    var el = $('#toast'), btn = $('#toastAction');
    $('#toastText').textContent = text;
    if (actionLabel) {
      btn.hidden = false; btn.textContent = actionLabel;
      btn.onclick = function () { try { action(); } catch (e) { } el.hidden = true; };
    } else { btn.hidden = true; btn.onclick = null; }
    el.hidden = false;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { el.hidden = true; }, actionLabel ? 9000 : 3800);
  }

  /* ---------- crypto ---------- */
  function deriveKeys(pin, id, salt) {
    var enc = new TextEncoder();
    return crypto.subtle.importKey('raw', enc.encode(pin + ':' + id), 'PBKDF2', false, ['deriveBits'])
      .then(function (base) {
        return crypto.subtle.deriveBits({ name: 'PBKDF2', salt: salt, iterations: 10000, hash: 'SHA-256' }, base, 512);
      })
      .then(function (bits) {
        var raw = new Uint8Array(bits);
        return Promise.all([
          crypto.subtle.importKey('raw', raw.slice(0, 32), { name: 'AES-CBC' }, false, ['encrypt', 'decrypt']),
          crypto.subtle.importKey('raw', raw.slice(32, 64), { name: 'HMAC', hash: 'SHA-256' }, false, ['sign', 'verify'])
        ]);
      })
      .then(function (pair) { return { aes: pair[0], hmac: pair[1] }; });
  }

  function sendEnvelope(payload) {
    if (!S.keys || !S.ws || S.ws.readyState !== 1) return Promise.resolve();
    var iv = crypto.getRandomValues(new Uint8Array(16));
    return crypto.subtle.encrypt({ name: 'AES-CBC', iv: iv }, S.keys.aes, payload)
      .then(function (ct) {
        var body = new Uint8Array(1 + 16 + ct.byteLength + 32);
        body[0] = 0x10; body.set(iv, 1); body.set(new Uint8Array(ct), 17);
        return crypto.subtle.sign('HMAC', S.keys.hmac, body.subarray(0, 17 + ct.byteLength))
          .then(function (mac) {
            body.set(new Uint8Array(mac), 17 + ct.byteLength);
            try { S.ws.send(body); } catch (e) { }
          });
      })
      .catch(function () { });
  }

  function openEnvelope(buf) {
    if (!S.keys) return Promise.resolve(null);
    var iv = buf.slice(1, 17);
    var mac = buf.slice(buf.length - 32);
    var signed = buf.slice(0, buf.length - 32);
    return crypto.subtle.verify('HMAC', S.keys.hmac, mac, signed)
      .then(function (ok) {
        if (!ok) return null;
        return crypto.subtle.decrypt({ name: 'AES-CBC', iv: iv }, S.keys.aes, buf.slice(17, buf.length - 32));
      })
      .then(function (pt) { return pt ? new Uint8Array(pt) : null; })
      .catch(function () { return null; });
  }

  /* ---------- packets ---------- */
  function pAuth() { return new Uint8Array([0x20, 0x4c, 0x43, 0x30, 0x31]); }

  function pMouse(act, btn, nx, ny, wheel) {
    var b = new Uint8Array(9), d = new DataView(b.buffer);
    b[0] = 0x40; b[1] = act; b[2] = btn;
    d.setUint16(3, nx, true); d.setUint16(5, ny, true); d.setInt16(7, wheel, true);
    return b;
  }

  function pKey(act, vk, mods, text) {
    var utf8 = text ? new TextEncoder().encode(text) : new Uint8Array(0);
    var b = new Uint8Array(7 + utf8.length), d = new DataView(b.buffer);
    b[0] = 0x41; b[1] = act;
    d.setUint16(2, vk & 0xffff, true);
    b[4] = mods & 0xff;
    d.setUint16(5, utf8.length, true);
    b.set(utf8, 7);
    return b;
  }

  function pClip(text) {
    var utf8 = new TextEncoder().encode(text || '');
    var b = new Uint8Array(1 + utf8.length);
    b[0] = 0x50; b.set(utf8, 1);
    return b;
  }

  function pAck(seq) {
    var b = new Uint8Array(5), d = new DataView(b.buffer);
    b[0] = 0x31; d.setUint32(1, seq, true);
    return b;
  }

  function pPro(cmd, arg) { return new Uint8Array([0x60, cmd, arg || 0]); }

  function pFileMeta(id, total, name) {
    var nb = new TextEncoder().encode(name);
    var b = new Uint8Array(9 + nb.length), d = new DataView(b.buffer);
    b[0] = 0x61; d.setUint16(1, id, true); d.setUint32(3, total, true); d.setUint16(7, nb.length, true);
    b.set(nb, 9);
    return b;
  }

  function pFileChunk(id, offset, bytes) {
    var b = new Uint8Array(9 + bytes.length), d = new DataView(b.buffer);
    b[0] = 0x62; d.setUint16(1, id, true); d.setUint32(3, offset, true); d.setUint16(7, bytes.length, true);
    b.set(bytes, 9);
    return b;
  }

  function pFileEnd(id, ok) {
    var b = new Uint8Array(4), d = new DataView(b.buffer);
    b[0] = 0x63; d.setUint16(1, id, true); b[3] = ok ? 1 : 0;
    return b;
  }

  /* ---------- connection ---------- */
  function relayUrl() {
    var raw = (S.config.relay || FALLBACK.relay).replace(/\/+$/, '');
    if (raw.indexOf('wss://') === 0 || raw.indexOf('ws://') === 0) return raw;
    return raw.replace(/^https:\/\//, 'wss://').replace(/^http:\/\//, 'ws://');
  }

  function fail(msg) {
    var el = $('#loginError');
    el.textContent = msg; el.hidden = false;
    chime('err');
  }

  function resetError() { $('#loginError').hidden = true; }

  function clearTimers() { S.timers.forEach(function (id) { clearTimeout(id); }); S.timers = []; }
  function later(fn, ms) { var id = setTimeout(fn, ms); S.timers.push(id); return id; }

  function abortConnect(msg) {
    clearTimers();
    S.localClose = true;
    S.stage = 'idle';
    S.connecting = false;
    S.authed = false;
    S.keys = null;
    if (S.ws) { try { S.ws.close(); } catch (e) { } S.ws = null; }
    $('#connectBtn').disabled = false;
    setStatusPill('off');
    fail(msg);
  }

  function connect() {
    if (S.connecting || S.session) return;
    resetError();
    var id = ($('#devId').value || '').replace(/\D/g, '');
    var pin = ($('#pin').value || '').replace(/\D/g, '');
    if (id.length < 6) return fail(t('errId'));
    if (pin.length !== 6) return fail(t('errPin'));

    S.deviceId = id; S.pin = pin; S.connecting = true; S.keys = null; S.authed = false;
    S.stage = 'connect'; S.localClose = false;
    clearTimers();
    setStatusPill('busy');
    $('#connectBtn').disabled = true;

    var url = relayUrl() + '/ws/' + encodeURIComponent(id) + '?role=client';
    var ws;
    try { ws = new WebSocket(url); } catch (e) { S.connecting = false; $('#connectBtn').disabled = false; return fail(t('errNet')); }
    ws.binaryType = 'arraybuffer';
    S.ws = ws;

    later(function () { if (S.stage === 'connect') abortConnect(t('errNet')); }, 10000);

    ws.onopen = function () {
      if (S.ws !== ws) return;
      S.stage = 'hello';
      clearTimers();
      later(function () { if (S.stage === 'hello') abortConnect(t('errHostOffline')); }, 7000);
      var nonce = crypto.getRandomValues(new Uint8Array(16));
      var b = new Uint8Array(17);
      b[0] = 0x02; b.set(nonce, 1);
      ws.send(b);
    };
    ws.onmessage = function (ev) {
      if (typeof ev.data === 'string') return;
      handleBinary(new Uint8Array(ev.data));
    };
    ws.onclose = function () {
      if (S.ws !== ws) return;
      if (S.localClose) { S.localClose = false; return; }
      if (S.stage === 'session') { onClosed(t('errHost')); return; }
      var msg = S.stage === 'auth' ? t('errAuth') : S.stage === 'hello' ? t('errHostOffline') : t('errNet');
      onClosed(msg);
    };
    ws.onerror = function () { };
  }

  function handleBinary(buf) {
    var type = buf[0];
    if (type === 0x01) {
      var salt = buf.slice(1, 17);
      S.stage = 'auth';
      clearTimers();
      later(function () { if (S.stage === 'auth') abortConnect(t('errAuth')); }, 9000);
      deriveKeys(S.pin, S.deviceId, salt).then(function (keys) {
        S.keys = keys;
        return sendEnvelope(pAuth());
      });
      return;
    }
    if (type === 0x03) {
      abortConnect(t('errLock'));
      return;
    }
    if (type === 0x10) {
      openEnvelope(buf).then(function (payload) { if (payload) dispatch(payload); });
    }
  }

  function dispatch(p) {
    var type = p[0];
    var dv = new DataView(p.buffer, p.byteOffset, p.byteLength);
    if (type === 0x21) {
      onAuthOk(dv, p);
    } else if (type === 0x30) {
      onFrame(p);
    } else if (type === 0x32) {
      if (p.length >= 6) {
        S.cursor.x = dv.getUint16(1, true);
        S.cursor.y = dv.getUint16(3, true);
        placeCursor(!!p[5]);
      }
    } else if (type === 0x50) {
      var text = new TextDecoder().decode(p.slice(1));
      S.clipText = text;
      toast(t('clipReceived'), t('paste'), function () { navigator.clipboard.writeText(text).catch(function () { }); });
    } else if (type === 0x61) {
      onFileMeta(dv);
    } else if (type === 0x62) {
      onFileChunk(dv, p);
    } else if (type === 0x63) {
      onFileEnd(dv);
    }
  }

  function onAuthOk(dv, p) {
    clearTimers();
    S.stage = 'session';
    S.connecting = false;
    S.session = true;
    S.authed = true;
    S.isPro = p[1] === 1;
    S.monCount = p[2] || 1;
    S.activeMon = p[3] || 0;
    var w = dv.getUint16(4, true), h = dv.getUint16(6, true);
    S.sw = w; S.sh = h;
    S.cursor.x = Math.round(w / 2); S.cursor.y = Math.round(h / 2);
    var cv = $('#screen');
    cv.width = w; cv.height = h;
    var ctx = cv.getContext('2d', { alpha: false });
    ctx.fillStyle = '#05070d';
    ctx.fillRect(0, 0, w, h);

    $('#loginView').hidden = true;
    $('#sessionView').hidden = false;
    document.body.classList.add('in-session');
    $('#stopBtn').hidden = false;
    $('#connectBtn').disabled = false;
    $('#statusText').textContent = t('online');
    setStatusPill('online');
    $('#planTag').textContent = S.isPro ? 'PRO' : t('free');
    $('#planTag').className = 'tag' + (S.isPro ? ' pro' : '');
    $('#stageRes').textContent = w + ' × ' + h + (S.monCount > 1 ? ' · ' + S.monCount + ' ' + t('monitors') : '');
    $('#proHint').hidden = S.isPro;
    var proLabel = $('#proBtn').querySelector('.lbl');
    if (proLabel) proLabel.textContent = S.isPro ? 'PRO' : t('pro');
    chime('ok');
    if (S.isPro) toast('Pro · ' + t('monitors') + ' / Crisp / ' + t('lock'));
  }

  function onClosed(msg) {
    clearTimers();
    S.stage = 'idle';
    var was = S.session;
    S.session = false; S.connecting = false; S.authed = false; S.keys = null;
    S.ws = null; S.seq = 0; S.frameChain = Promise.resolve();
    S.zoom = 1; S.panX = 0; S.panY = 0;
    applyZoom();
    document.body.classList.remove('in-session');
    $('#connectBtn').disabled = false;
    $('#sessionView').hidden = true;
    $('#loginView').hidden = false;
    $('#stopBtn').hidden = true;
    $('#stageHint').style.display = '';
    setStatusPill(was ? 'off' : 'ready');
    if (msg) fail(msg);
  }

  function stopSession() {
    clearTimers();
    S.localClose = true;
    if (S.ws) { try { S.ws.close(1000, 'bye'); } catch (e) { } }
    S.ws = null;
    onClosed('');
    setStatusPill('ready');
    chime('tap');
  }

  /* ---------- rendering ---------- */
  function onFrame(p) {
    var dv = new DataView(p.buffer, p.byteOffset, p.byteLength);
    var o = 1;
    var seq = dv.getUint32(o, true); o += 4;
    var flags = p[o]; o += 1;
    var w = dv.getUint16(o, true); o += 2;
    var h = dv.getUint16(o, true); o += 2;
    var count = dv.getUint16(o, true); o += 2;
    var tiles = [];
    for (var i = 0; i < count; i++) {
      var x = dv.getUint16(o, true); o += 2;
      var y = dv.getUint16(o, true); o += 2;
      var tw = dv.getUint16(o, true); o += 2;
      var th = dv.getUint16(o, true); o += 2;
      var len = dv.getUint32(o, true); o += 4;
      if (o + len > p.length) break;
      tiles.push({ x: x, y: y, tw: tw, th: th, data: p.slice(o, o + len) });
      o += len;
    }
    if (!w || !h || tiles.length === 0) return;
    $('#stageHint').style.display = 'none';
    if ((flags & 2) === 0) sendEnvelope(pAck(seq));
    S.frameChain = S.frameChain.then(function () {
      return renderTiles(seq, flags, w, h, tiles);
    }).catch(function () { });
  }

  function decodeJpeg(bytes) {
    return new Promise(function (resolve, reject) {
      var blob = new Blob([bytes], { type: 'image/jpeg' });
      function viaImage() {
        var url = URL.createObjectURL(blob);
        var img = new Image();
        img.onload = function () { URL.revokeObjectURL(url); resolve(img); };
        img.onerror = function () { URL.revokeObjectURL(url); reject(new Error('jpeg')); };
        img.src = url;
      }
      if (typeof createImageBitmap === 'function') {
        createImageBitmap(blob).then(resolve, function () { viaImage(); });
      } else {
        viaImage();
      }
    });
  }

  function markFrame() {
    var now = Date.now();
    S.frameTimes.push(now);
    while (S.frameTimes.length > 0 && now - S.frameTimes[0] > 1000) S.frameTimes.shift();
    var el = $('#stageFps');
    if (el) el.textContent = 'E2E · ' + S.frameTimes.length + ' FPS';
  }

  function applyZoom() {
    var cv = $('#screen');
    if (!cv) return;
    cv.style.transform = 'translate(' + S.panX + 'px,' + S.panY + 'px) scale(' + S.zoom + ')';
    cv.style.maxWidth = S.zoom > 1 ? 'none' : '';
    cv.style.maxHeight = S.zoom > 1 ? 'none' : '';
  }

  function renderTiles(seq, flags, w, h, tiles) {
    var cv = $('#screen');
    var ctx = cv.getContext('2d', { alpha: false });
    if (cv.width !== w || cv.height !== h) { cv.width = w; cv.height = h; }
    if (flags & 1) {
      ctx.fillStyle = '#05070d';
      ctx.fillRect(0, 0, w, h);
    }

    var lastChunk = (flags & 2) === 0;
    var jobs = tiles.map(function (tile) {
      return decodeJpeg(tile.data).then(function (img) {
        return { img: img, tile: tile };
      }).catch(function () {
        S.decodeErrors++;
        return null;
      });
    });

    return Promise.all(jobs).then(function (decoded) {
      for (var i = 0; i < decoded.length; i++) {
        var item = decoded[i];
        if (!item) continue;
        ctx.drawImage(item.img, item.tile.x, item.tile.y, item.tile.tw, item.tile.th);
        if (item.img.close) item.img.close();
        S.tileCount++;
      }
      S.sw = w; S.sh = h; S.seq = seq;
      if (lastChunk) {
        markFrame();
      }
      if (S.decodeErrors > 0 && S.tileCount === 0) {
        var label = $('#stageFps');
        if (label) label.textContent = 'E2E · decode error';
      }
    });
  }

  function placeCursor(visible) {
    var cv = $('#screen'), rc = $('#remoteCursor'), stage = $('#stage');
    if (!S.sw || !S.sh) return;
    var r = cv.getBoundingClientRect(), sr = stage.getBoundingClientRect();
    var sx = r.width / S.sw, sy = r.height / S.sh;
    rc.style.left = (r.left - sr.left + S.cursor.x * sx) + 'px';
    rc.style.top = (r.top - sr.top + S.cursor.y * sy) + 'px';
    rc.hidden = !visible;
  }

  /* ---------- input ---------- */
  function normFromEvent(ev) {
    var cv = $('#screen'), r = cv.getBoundingClientRect();
    var x = Math.max(0, Math.min(1, (ev.clientX - r.left) / Math.max(r.width, 1)));
    var y = Math.max(0, Math.min(1, (ev.clientY - r.top) / Math.max(r.height, 1)));
    return { x: Math.round(x * 65535), y: Math.round(y * 65535) };
  }

  function btnFromEvent(ev) {
    if (ev.button === 2) return 2;
    if (ev.button === 1) return 3;
    return 1;
  }

  function wireStage() {
    var stage = $('#stage');
    stage.addEventListener('contextmenu', function (e) { e.preventDefault(); });
    stage.addEventListener('mousemove', function (e) {
      if (!S.authed) return;
      var now = Date.now();
      if (now - S.lastMove < 35) return;
      S.lastMove = now;
      var n = normFromEvent(e);
      sendEnvelope(pMouse(0, 0, n.x, n.y, 0));
    });
    stage.addEventListener('mousedown', function (e) {
      if (!S.authed) return;
      var n = normFromEvent(e);
      sendEnvelope(pMouse(1, btnFromEvent(e), n.x, n.y, 0));
      e.preventDefault();
    });
    stage.addEventListener('mouseup', function (e) {
      if (!S.authed) return;
      var n = normFromEvent(e);
      sendEnvelope(pMouse(2, btnFromEvent(e), n.x, n.y, 0));
      e.preventDefault();
    });
    stage.addEventListener('wheel', function (e) {
      if (!S.authed) return;
      var now = Date.now();
      if (now - S.lastWheel < 45) return;
      S.lastWheel = now;
      var n = normFromEvent(e);
      var delta = Math.max(-32768, Math.min(32767, Math.round(-e.deltaY)));
      sendEnvelope(pMouse(3, 0, n.x, n.y, delta));
      e.preventDefault();
    }, { passive: false });

    document.addEventListener('keydown', onKeyDown);
    document.addEventListener('keyup', onKeyUp);

    var sink = $('#kbdSink');

    function resetSink() {
      sink.value = '|';
      try { sink.setSelectionRange(1, 1); } catch (e) { }
    }

    sink.addEventListener('focus', resetSink);

    sink.addEventListener('beforeinput', function (e) {
      if (e.inputType === 'deleteContentBackward') {
        e.preventDefault();
        sendEnvelope(pKey(0, 8, 0, ''));
        setTimeout(function () { sendEnvelope(pKey(1, 8, 0, '')); }, 20);
      } else if (e.inputType === 'insertLineBreak' || e.inputType === 'insertParagraph') {
        e.preventDefault();
        sendEnvelope(pKey(0, 13, 0, ''));
        setTimeout(function () { sendEnvelope(pKey(1, 13, 0, '')); }, 20);
      }
    });

    sink.addEventListener('input', function () {
      var raw = sink.value;
      if (raw.length === 0) {
        sendEnvelope(pKey(0, 8, 0, ''));
        setTimeout(function () { sendEnvelope(pKey(1, 8, 0, '')); }, 20);
        resetSink();
        return;
      }
      var text = raw.replace(/\|/g, '');
      if (text) sendEnvelope(pKey(2, 0, 0, text));
      resetSink();
    });
  }

  var SPECIAL = {
    Enter: 13, Backspace: 8, Tab: 9, Escape: 27, Space: 32, ArrowLeft: 37, ArrowUp: 38,
    ArrowRight: 39, ArrowDown: 40, Delete: 46, Home: 36, End: 35, PageUp: 33, PageDown: 34,
    Insert: 45, Shift: 16, Control: 17, Alt: 18, Meta: 91, CapsLock: 20, ContextMenu: 93,
    F1: 112, F2: 113, F3: 114, F4: 115, F5: 116, F6: 117, F7: 118, F8: 119, F9: 120, F10: 121,
    F11: 122, F12: 123, '-': 189, '=': 187, ',': 188, '.': 190, '/': 191, ';': 186, "'": 222,
    '[': 219, ']': 221, '\\': 220, '`': 192
  };

  function vkOf(ev) {
    if (SPECIAL[ev.key]) return SPECIAL[ev.key];
    if (ev.key && ev.key.length === 1) {
      var c = ev.key.toUpperCase().charCodeAt(0);
      if (c >= 65 && c <= 90) return c;
      if (c >= 48 && c <= 57) return c;
    }
    return ev.keyCode || 0;
  }

  function modsOf(ev) {
    return (ev.shiftKey ? 1 : 0) | (ev.ctrlKey ? 2 : 0) | (ev.altKey ? 4 : 0) | (ev.metaKey ? 8 : 0);
  }

  function typingTarget(el) {
    if (!el) return false;
    var tag = (el.tagName || '').toLowerCase();
    return tag === 'input' || tag === 'textarea' || tag === 'select' || el.isContentEditable;
  }

  function onKeyDown(ev) {
    if (!S.authed || typingTarget(ev.target)) return;
    if (ev.key === 'F5' || (ev.ctrlKey && ev.key === 'r')) return;
    var vk = vkOf(ev);
    if (!vk) return;
    sendEnvelope(pKey(0, vk, modsOf(ev), ''));
    if (['Tab', 'ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Space', 'Backspace', 'Enter'].indexOf(ev.key) >= 0) ev.preventDefault();
  }

  function onKeyUp(ev) {
    if (!S.authed || typingTarget(ev.target)) return;
    var vk = vkOf(ev);
    if (vk) sendEnvelope(pKey(1, vk, modsOf(ev), ''));
  }

  /* ---------- touchpad ---------- */
  function wirePad() {
    var pad = $('#pad');
    var ptrs = new Map();
    var gesture = { max: 0, moved: false, t0: 0, pinch0: 0, zoom0: 1, centroid: null, scrolled: false };

    var accX = 0, accY = 0, moveTimer = 0, lastMoveAt = 0;

    function flushMove() {
      moveTimer = 0;
      if (!S.authed || (!accX && !accY)) { accX = 0; accY = 0; return; }
      var k = 1.55 * (S.sw / 1280);
      S.cursor.x = Math.max(0, Math.min(S.sw - 1, S.cursor.x + accX * k));
      S.cursor.y = Math.max(0, Math.min(S.sh - 1, S.cursor.y + accY * k));
      accX = 0; accY = 0;
      lastMoveAt = Date.now();
      var nx = Math.round((S.cursor.x / Math.max(S.sw, 1)) * 65535);
      var ny = Math.round((S.cursor.y / Math.max(S.sh, 1)) * 65535);
      sendEnvelope(pMouse(0, 0, nx, ny, 0));
    }

    function relMove(dx, dy) {
      accX += dx;
      accY += dy;
      var since = Date.now() - lastMoveAt;
      if (since >= 25) flushMove();
      else if (!moveTimer) moveTimer = setTimeout(flushMove, 25 - since);
    }

    function centroid() {
      var x = 0, y = 0, n = 0;
      ptrs.forEach(function (p) { x += p.x; y += p.y; n++; });
      return n ? { x: x / n, y: y / n, n: n } : null;
    }

    function spread() {
      var arr = Array.from(ptrs.values());
      if (arr.length < 2) return 0;
      return Math.hypot(arr[0].x - arr[1].x, arr[0].y - arr[1].y);
    }

    pad.addEventListener('pointerdown', function (e) {
      if (!S.session) return;
      pad.setPointerCapture(e.pointerId);
      ptrs.set(e.pointerId, { x: e.clientX, y: e.clientY });
      gesture.max = Math.max(gesture.max, ptrs.size);
      if (ptrs.size === 1) { gesture.moved = false; gesture.t0 = Date.now(); gesture.scrolled = false; gesture.centroid = null; }
      if (ptrs.size === 2) { gesture.pinch0 = spread(); gesture.zoom0 = S.zoom; gesture.centroid = centroid(); }
      e.preventDefault();
    });

    pad.addEventListener('pointermove', function (e) {
      var p = ptrs.get(e.pointerId);
      if (!p) return;
      var dx = e.clientX - p.x, dy = e.clientY - p.y;
      p.x = e.clientX; p.y = e.clientY;
      if (Math.abs(dx) + Math.abs(dy) > 1.5) gesture.moved = true;

      if (ptrs.size === 1) relMove(dx, dy);
      else if (ptrs.size === 2) {
        var c = centroid();
        if (gesture.centroid) {
          var sdx = c.x - gesture.centroid.x, sdy = c.y - gesture.centroid.y;
          if (Math.abs(sdy) > 2) {
            var now = Date.now();
            if (now - S.lastWheel > 45 && S.authed) {
              S.lastWheel = now;
              var nx = Math.round((S.cursor.x / Math.max(S.sw, 1)) * 65535);
              var ny = Math.round((S.cursor.y / Math.max(S.sh, 1)) * 65535);
              sendEnvelope(pMouse(3, 0, nx, ny, Math.round(-sdy * 6)));
            }
            gesture.scrolled = true;
          }
        }
        gesture.centroid = c;
        var sp = spread();
        if (gesture.pinch0 > 20 && sp > 20) {
          var z = Math.max(1, Math.min(4, gesture.zoom0 * (sp / gesture.pinch0)));
          if (Math.abs(z - S.zoom) > 0.03) {
            S.zoom = z;
            if (z <= 1.01) { S.zoom = 1; S.panX = 0; S.panY = 0; }
            applyZoom();
          }
        }
      }
      e.preventDefault();
    });

    function release(e) {
      if (!ptrs.has(e.pointerId)) return;
      ptrs.delete(e.pointerId);
      if (ptrs.size === 0) {
        var quick = Date.now() - gesture.t0 < 300;
        if (!gesture.moved && quick && S.authed) {
          click(gesture.max >= 2 ? 2 : 1);
        }
        gesture.max = 0;
      }
      if (ptrs.size < 2) gesture.pinch0 = 0;
      e.preventDefault();
    }

    pad.addEventListener('pointerup', release);
    pad.addEventListener('pointercancel', release);
  }

  function wireStageZoom() {
    var stage = $('#stage');
    var pts = new Map();
    var start = null;

    function dist() {
      var a = Array.from(pts.values());
      return Math.hypot(a[0].x - a[1].x, a[0].y - a[1].y);
    }
    function mid() {
      var a = Array.from(pts.values());
      return { x: (a[0].x + a[1].x) / 2, y: (a[0].y + a[1].y) / 2 };
    }

    stage.addEventListener('pointerdown', function (e) {
      if (e.pointerType === 'mouse' || !S.session) return;
      pts.set(e.pointerId, { x: e.clientX, y: e.clientY });
      if (pts.size === 2) {
        start = { d: Math.max(1, dist()), m: mid(), zoom: S.zoom, px: S.panX, py: S.panY };
      } else if (pts.size === 1 && S.zoom > 1) {
        start = { d: 1, m: { x: e.clientX, y: e.clientY }, zoom: S.zoom, px: S.panX, py: S.panY };
      }
    });

    stage.addEventListener('pointermove', function (e) {
      if (!pts.has(e.pointerId) || !start) return;
      pts.set(e.pointerId, { x: e.clientX, y: e.clientY });

      if (pts.size === 2) {
        var m = mid();
        var z = Math.max(1, Math.min(4, start.zoom * (dist() / start.d)));
        S.zoom = z;
        S.panX = start.px + (m.x - start.m.x);
        S.panY = start.py + (m.y - start.m.y);
        if (z <= 1.01) { S.zoom = 1; S.panX = 0; S.panY = 0; }
        applyZoom();
        e.preventDefault();
      } else if (pts.size === 1 && S.zoom > 1) {
        S.panX = start.px + (e.clientX - start.m.x);
        S.panY = start.py + (e.clientY - start.m.y);
        applyZoom();
        e.preventDefault();
      }
    });

    function release(e) {
      pts.delete(e.pointerId);
      if (pts.size < 2) start = null;
    }
    stage.addEventListener('pointerup', release);
    stage.addEventListener('pointercancel', release);
  }

  function click(button) {
    var nx = Math.round((S.cursor.x / Math.max(S.sw, 1)) * 65535);
    var ny = Math.round((S.cursor.y / Math.max(S.sh, 1)) * 65535);
    sendEnvelope(pMouse(1, button, nx, ny, 0));
    setTimeout(function () { sendEnvelope(pMouse(2, button, nx, ny, 0)); }, 45);
    chime('tap');
  }

  function wireButtons() {
    var lmb = $('#lmb'), rmb = $('#rmb');
    [['#lmb', 1], ['#rmb', 2]].forEach(function (pair) {
      var el = $(pair[0]), btn = pair[1];
      el.addEventListener('pointerdown', function (e) {
        el.classList.add('active');
        var nx = Math.round((S.cursor.x / Math.max(S.sw, 1)) * 65535);
        var ny = Math.round((S.cursor.y / Math.max(S.sh, 1)) * 65535);
        sendEnvelope(pMouse(1, btn, nx, ny, 0));
        e.preventDefault();
      });
      el.addEventListener('pointerup', function (e) {
        el.classList.remove('active');
        var nx = Math.round((S.cursor.x / Math.max(S.sw, 1)) * 65535);
        var ny = Math.round((S.cursor.y / Math.max(S.sh, 1)) * 65535);
        sendEnvelope(pMouse(2, btn, nx, ny, 0));
        e.preventDefault();
      });
      el.addEventListener('pointercancel', function () { el.classList.remove('active'); });
    });
  }

  /* ---------- files ---------- */
  function onFileMeta(dv) {
    var id = dv.getUint16(1, true);
    var total = dv.getUint32(3, true);
    var nameLen = dv.getUint16(7, true);
    var name = new TextDecoder().decode(new Uint8Array(dv.buffer, dv.byteOffset + 9, nameLen));
    S.files[id] = { name: name, total: total, chunks: [], got: 0 };
  }

  function onFileChunk(dv, p) {
    var id = dv.getUint16(1, true);
    var offset = dv.getUint32(3, true);
    var len = dv.getUint16(7, true);
    var rec = S.files[id];
    if (!rec) return;
    rec.chunks.push({ offset: offset, data: p.slice(9, 9 + len) });
    rec.got += len;
  }

  function onFileEnd(dv) {
    var id = dv.getUint16(1, true);
    var rec = S.files[id];
    if (!rec) return;
    delete S.files[id];
    var blob = new Blob(rec.chunks.map(function (c) { return c.data; }));
    var url = URL.createObjectURL(blob);
    toast(rec.name + ' · ' + Math.round(blob.size / 1024) + ' KB', 'Download', function () {
      var a = document.createElement('a');
      a.href = url; a.download = rec.name; a.click();
      setTimeout(function () { URL.revokeObjectURL(url); }, 30000);
    });
  }

  function uploadFile(file) {
    if (!S.authed) return;
    if (!S.isPro) { toast(t('proHint')); return; }
    var id = Math.floor(Math.random() * 65535);
    sendEnvelope(pFileMeta(id, file.size, file.name));
    var offset = 0, chunk = 32768;
    function next() {
      if (offset >= file.size) { sendEnvelope(pFileEnd(id, true)); toast(file.name + ' → PC'); return; }
      var blob = file.slice(offset, offset + chunk);
      blob.arrayBuffer().then(function (ab) {
        var bytes = new Uint8Array(ab);
        sendEnvelope(pFileChunk(id, offset, bytes));
        offset += bytes.length;
        setTimeout(next, 18);
      });
    }
    next();
  }

  function wireFiles() {
    var stage = $('#stage');
    stage.addEventListener('dragover', function (e) { e.preventDefault(); });
    stage.addEventListener('drop', function (e) {
      e.preventDefault();
      if (!e.dataTransfer.files.length) return;
      uploadFile(e.dataTransfer.files[0]);
    });
  }

  /* ---------- chrome ---------- */
  function wireChrome() {
    $('#lang').addEventListener('change', function (e) { applyLang(e.target.value); });
    $('#themeBtn').addEventListener('click', function () { applyTheme(S.theme === 'dark' ? 'light' : 'dark'); chime('tap'); });
    $('#soundBtn').addEventListener('click', function () { applySound(!S.sound); if (S.sound) chime('tap'); });
    $('#connectBtn').addEventListener('click', connect);
    $('#stopBtn').addEventListener('click', stopSession);
    $('#pin').addEventListener('keydown', function (e) { if (e.key === 'Enter') connect(); });
    $('#devId').addEventListener('keydown', function (e) { if (e.key === 'Enter') $('#pin').focus(); });
    $('#devId').addEventListener('input', function (e) {
      var d = e.target.value.replace(/\D/g, '').slice(0, 9);
      e.target.value = d.replace(/(\d{3})(\d{0,3})(\d{0,3})/, function (m, a, b, c) {
        return [a, b, c].filter(Boolean).join(' ');
      });
    });
    $('#fsBtn').addEventListener('click', function () {
      var el = $('.stagewrap');
      if (document.fullscreenElement) { document.exitFullscreen(); }
      else if (el.requestFullscreen) { el.requestFullscreen().catch(function () { }); }
    });
    $('#kbBtn').addEventListener('click', function () {
      var sink = $('#kbdSink');
      sink.value = '|';
      try { sink.setSelectionRange(1, 1); } catch (e) { }
      sink.focus();
    });
    $('#clipBtn').addEventListener('click', function () {
      if (!S.authed) return;

      function manual() {
        var text = window.prompt(t('paste') + ' → PC');
        if (text) {
          sendEnvelope(pClip(text));
          toast(t('copied') + ' → PC');
        }
      }

      if (navigator.clipboard && navigator.clipboard.readText) {
        navigator.clipboard.readText().then(function (text) {
          if (text) {
            sendEnvelope(pClip(text));
            toast(t('copied') + ' → PC');
          } else {
            manual();
          }
        }).catch(manual);
      } else {
        manual();
      }
    });
    $('#proBtn').addEventListener('click', function () {
      var row = $('#proRow');
      row.hidden = !row.hidden;
      if (!S.isPro) toast(t('proHint'));
    });
    var fileInput = $('#fileInput');
    if (fileInput) {
      fileInput.addEventListener('change', function (e) {
        if (e.target.files && e.target.files.length) {
          uploadFile(e.target.files[0]);
          e.target.value = '';
        }
      });
    }
    $$('#proRow [data-pro]').forEach(function (b) {
      b.addEventListener('click', function () {
        var cmd = parseInt(b.getAttribute('data-pro'), 10);
        if (!S.isPro) { toast(t('proHint')); return; }
        if (cmd === 2) { S.crisp = !S.crisp; sendEnvelope(pPro(2, S.crisp ? 1 : 0)); }
        else sendEnvelope(pPro(cmd, 0));
        chime('tap');
      });
    });
    $$('.qkey').forEach(function (b) {
      b.addEventListener('click', function () {
        var vk = parseInt(b.getAttribute('data-key'), 10);
        if (!S.authed) return;
        sendEnvelope(pKey(0, vk, 0, ''));
        setTimeout(function () { sendEnvelope(pKey(1, vk, 0, '')); }, 40);
        chime('tap');
      });
    });
    document.addEventListener('visibilitychange', function () {
      if (document.hidden && S.authed) { /* keep session */ }
    });
  }

  function hydrate() {
    var hash = (location.hash || '').replace(/^#/, '');
    var hp = new URLSearchParams(hash);
    var sp = new URLSearchParams(location.search);

    var id = (hp.get('id') || sp.get('id') || '').replace(/\D/g, '').slice(0, 9);
    var pin = (hp.get('pin') || sp.get('pin') || '').replace(/\D/g, '').slice(0, 6);

    if (id) {
      $('#devId').value = id.replace(/(\d{3})(\d{0,3})(\d{0,3})/, function (m, a, b, c) {
        return [a, b, c].filter(Boolean).join(' ');
      });
    }
    if (pin) $('#pin').value = pin;

    if (id.length >= 6 && pin.length === 6) {
      history.replaceState(null, '', location.pathname + location.search);
      S.autoconnect = true;
    } else if (id) {
      setTimeout(function () { $('#pin').focus(); }, 250);
    }
  }

  function boot() {
    applyTheme(store.get('lc_theme', 'dark'));
    applySound(store.get('lc_sound', '1') === '1');
    var saved = store.get('lc_lang', '');
    var nav = (navigator.language || 'en').slice(0, 2).toLowerCase();
    var lang = I18N[saved] ? saved : (I18N[nav] ? nav : 'ru');
    var sel = $('#lang');
    LANGS.forEach(function (p) {
      var o = document.createElement('option');
      o.value = p[0]; o.textContent = p[1];
      sel.appendChild(o);
    });
    $('#year').textContent = new Date().getFullYear();
    hydrate();
    wireChrome(); wireStage(); wireStageZoom(); wirePad(); wireButtons(); wireFiles();
    applyLang(lang);
    setStatusPill('ready');
    if (S.autoconnect) setTimeout(connect, 200);
    window.addEventListener('beforeunload', function () { if (S.ws) { try { S.ws.close(); } catch (e) { } } });
    window.addEventListener('resize', function () { if (S.session) placeCursor(!$('#remoteCursor').hidden); });

    fetch('config.json', { cache: 'no-store' })
      .then(function (r) { return r.ok ? r.json() : null; })
      .then(function (cfg) { if (cfg) S.config = Object.assign({}, FALLBACK, cfg); })
      .catch(function () { });
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot);
  else boot();
})();
