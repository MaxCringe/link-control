using System;
using System.Collections.Generic;

namespace LinkControl.Core
{
    internal static class I18n
    {
        public static readonly string[] Codes = { "en", "ru", "uk", "es", "de", "fr", "pt", "zh", "ja", "pl" };
        public static readonly string[] Names = { "English", "Русский", "Українська", "Español", "Deutsch", "Français", "Português", "中文", "日本語", "Polski" };

        private static readonly string[] Keys =
        {
            "app", "sub", "id", "pin", "online", "offline", "starting", "copy", "copied",
            "mouseKb", "clipboard", "stop", "start", "session", "privacy", "pro", "free",
            "proHint", "upgrade", "language", "sound", "theme", "locked", "clients", "files",
            "dropHint", "newPin"
        };

        private static readonly Dictionary<string, Dictionary<string, string>> Table =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public static string Current { get; private set; }

        static I18n()
        {
            Add("en", new[]
            {
                "Link Control", "Remote access from anywhere", "Device ID", "One-time PIN",
                "Online · E2E", "Offline", "Connecting…", "Copy", "Copied",
                "Mouse & keyboard control", "Shared clipboard", "Stop access", "Start access",
                "Session: E2E AES-256", "Privacy", "PRO", "FREE",
                "Pro adds a permanent password, tray mode, file transfer, monitor switch, Crisp and phone commands.",
                "Open Microsoft Store", "Language", "Sound", "Theme",
                "Too many attempts. Access is locked for 30 seconds.", "Clients", "Files",
                "Drop a file into the window to send it to the phone", "PIN refreshed"
            });
            Add("ru", new[]
            {
                "Link Control", "Удалённый доступ из любой точки мира", "ID устройства", "Одноразовый PIN",
                "Онлайн · E2E", "Не в сети", "Подключение…", "Копировать", "Скопировано",
                "Управление мышью и клавиатурой", "Общий буфер обмена", "Остановить доступ", "Начать доступ",
                "Сессия: E2E AES-256", "Конфиденциальность", "PRO", "FREE",
                "Pro: постоянный пароль, режим трея, передача файлов, переключение мониторов, Crisp и команды с телефона.",
                "Открыть Microsoft Store", "Язык", "Звук", "Тема",
                "Слишком много попыток. Доступ заблокирован на 30 секунд.", "Клиентов", "Файлы",
                "Перетащите файл в окно, чтобы отправить его на телефон", "PIN обновлён"
            });
            Add("uk", new[]
            {
                "Link Control", "Віддалений доступ з будь-якої точки світу", "ID пристрою", "Одноразовий PIN",
                "Онлайн · E2E", "Не в мережі", "Підключення…", "Копіювати", "Скопійовано",
                "Керування мишею та клавіатурою", "Спільний буфер обміну", "Зупинити доступ", "Почати доступ",
                "Сесія: E2E AES-256", "Конфіденційність", "PRO", "FREE",
                "Pro: постійний пароль, режим трею, передача файлів, перемикання моніторів, Crisp і команди з телефона.",
                "Відкрити Microsoft Store", "Мова", "Звук", "Тема",
                "Забагато спроб. Доступ заблоковано на 30 секунд.", "Клієнтів", "Файли",
                "Перетягніть файл у вікно, щоб надіслати його на телефон", "PIN оновлено"
            });
            Add("es", new[]
            {
                "Link Control", "Acceso remoto desde cualquier lugar", "ID del dispositivo", "PIN de un solo uso",
                "En línea · E2E", "Sin conexión", "Conectando…", "Copiar", "Copiado",
                "Control de ratón y teclado", "Portapapeles compartido", "Detener acceso", "Iniciar acceso",
                "Sesión: E2E AES-256", "Privacidad", "PRO", "FREE",
                "Pro añade contraseña permanente, bandeja, archivos, cambio de monitor, Crisp y comandos desde el móvil.",
                "Abrir Microsoft Store", "Idioma", "Sonido", "Tema",
                "Demasiados intentos. Acceso bloqueado 30 segundos.", "Clientes", "Archivos",
                "Suelta un archivo en la ventana para enviarlo al móvil", "PIN actualizado"
            });
            Add("de", new[]
            {
                "Link Control", "Fernzugriff von überall", "Geräte-ID", "Einmal-PIN",
                "Online · E2E", "Offline", "Verbinde…", "Kopieren", "Kopiert",
                "Maus- und Tastatursteuerung", "Gemeinsame Zwischenablage", "Zugriff beenden", "Zugriff starten",
                "Sitzung: E2E AES-256", "Datenschutz", "PRO", "FREE",
                "Pro bietet Dauerpasswort, Tray-Modus, Dateien, Monitorwechsel, Crisp und Handy-Befehle.",
                "Microsoft Store öffnen", "Sprache", "Ton", "Design",
                "Zu viele Versuche. Zugriff für 30 Sekunden gesperrt.", "Clients", "Dateien",
                "Datei ins Fenster ziehen, um sie ans Handy zu senden", "PIN aktualisiert"
            });
            Add("fr", new[]
            {
                "Link Control", "Accès distant depuis n’importe où", "ID de l’appareil", "PIN à usage unique",
                "En ligne · E2E", "Hors ligne", "Connexion…", "Copier", "Copié",
                "Contrôle souris et clavier", "Presse-papiers partagé", "Arrêter l’accès", "Démarrer l’accès",
                "Session : E2E AES-256", "Confidentialité", "PRO", "FREE",
                "Pro ajoute un mot de passe permanent, le mode tray, les fichiers, le changement d’écran, Crisp et les commandes mobiles.",
                "Ouvrir Microsoft Store", "Langue", "Son", "Thème",
                "Trop de tentatives. Accès bloqué 30 secondes.", "Clients", "Fichiers",
                "Déposez un fichier dans la fenêtre pour l’envoyer au téléphone", "PIN actualisé"
            });
            Add("pt", new[]
            {
                "Link Control", "Acesso remoto de qualquer lugar", "ID do dispositivo", "PIN de uso único",
                "Online · E2E", "Offline", "Conectando…", "Copiar", "Copiado",
                "Controle de mouse e teclado", "Área de transferência compartilhada", "Parar acesso", "Iniciar acesso",
                "Sessão: E2E AES-256", "Privacidade", "PRO", "FREE",
                "Pro adiciona senha permanente, bandeja, arquivos, troca de monitor, Crisp e comandos do celular.",
                "Abrir Microsoft Store", "Idioma", "Som", "Tema",
                "Muitas tentativas. Acesso bloqueado por 30 segundos.", "Clientes", "Arquivos",
                "Arraste um arquivo para a janela para enviá-lo ao celular", "PIN atualizado"
            });
            Add("zh", new[]
            {
                "Link Control", "随时随地远程访问", "设备 ID", "一次性 PIN",
                "在线 · E2E", "离线", "正在连接…", "复制", "已复制",
                "鼠标和键盘控制", "共享剪贴板", "停止访问", "开始访问",
                "会话：E2E AES-256", "隐私", "PRO", "FREE",
                "Pro 提供固定密码、托盘模式、文件传输、显示器切换、Crisp 与手机快捷指令。",
                "打开 Microsoft Store", "语言", "声音", "主题",
                "尝试次数过多，访问已锁定 30 秒。", "客户端", "文件",
                "将文件拖入窗口即可发送到手机", "PIN 已更新"
            });
            Add("ja", new[]
            {
                "Link Control", "どこからでもリモートアクセス", "デバイス ID", "ワンタイム PIN",
                "オンライン · E2E", "オフライン", "接続中…", "コピー", "コピーしました",
                "マウスとキーボード操作", "クリップボード共有", "アクセス停止", "アクセス開始",
                "セッション: E2E AES-256", "プライバシー", "PRO", "FREE",
                "Pro では固定パスワード、トレイ常駐、ファイル転送、モニター切替、Crisp、スマホ操作が使えます。",
                "Microsoft Store を開く", "言語", "サウンド", "テーマ",
                "試行回数が多すぎます。30 秒間ロックされます。", "クライアント", "ファイル",
                "ファイルをウィンドウにドロップしてスマホへ送信", "PIN を更新しました"
            });
            Add("pl", new[]
            {
                "Link Control", "Zdalny dostęp z dowolnego miejsca", "ID urządzenia", "Jednorazowy PIN",
                "Online · E2E", "Offline", "Łączenie…", "Kopiuj", "Skopiowano",
                "Sterowanie myszą i klawiaturą", "Wspólny schowek", "Zatrzymaj dostęp", "Rozpocznij dostęp",
                "Sesja: E2E AES-256", "Prywatność", "PRO", "FREE",
                "Pro dodaje stałe hasło, tryb tray, pliki, przełączanie monitorów, Crisp i polecenia z telefonu.",
                "Otwórz Microsoft Store", "Język", "Dźwięk", "Motyw",
                "Zbyt wiele prób. Dostęp zablokowany na 30 sekund.", "Klienci", "Pliki",
                "Przeciągnij plik do okna, aby wysłać go na telefon", "PIN zaktualizowany"
            });

            Current = "ru";
        }

        private static void Add(string code, string[] values)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, string> fallback = Table.ContainsKey("en") ? Table["en"] : null;
            for (int i = 0; i < Keys.Length; i++)
            {
                if (i < values.Length) map[Keys[i]] = values[i];
                else if (fallback != null && fallback.ContainsKey(Keys[i])) map[Keys[i]] = fallback[Keys[i]];
                else map[Keys[i]] = Keys[i];
            }
            Table[code] = map;
        }

        public static void SetLanguage(string code)
        {
            if (!Table.ContainsKey(code)) code = "en";
            Current = code;
        }

        public static string T(string key)
        {
            Dictionary<string, string> map;
            if (Table.TryGetValue(Current, out map) && map.ContainsKey(key)) return map[key];
            if (Table.TryGetValue("en", out map) && map.ContainsKey(key)) return map[key];
            return key;
        }
    }
}
