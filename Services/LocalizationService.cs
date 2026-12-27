using System;
using System.Collections.Generic;

namespace PetaTranslator.Services;

/// <summary>
/// Full UI localization for Portuguese (pt-BR), English (en-US), Spanish (es-419), and Turkish (tr-TR).
/// </summary>
public static class L
{
    public static string CurrentLang { get; set; } = "pt-BR";

    private static string LangKey => CurrentLang.Split('-')[0].ToLowerInvariant() switch
    {
        "en" => "en",
        "es" => "es",
        "tr" => "tr",
        _ => "pt"
    };

    public static string T(string key)
    {
        if (Strings.TryGetValue(key, out var map))
        {
            if (map.TryGetValue(LangKey, out var val)) return val;
            if (map.TryGetValue("en", out var en)) return en;
        }
        return key;
    }

    public static string F(string key, params object[] args)
    {
        try { return string.Format(T(key), args); }
        catch { return T(key); }
    }

    /// <summary>What went wrong and what to do, in the user's language (no technical codes).</summary>
    public static string FriendlyError(Exception ex) => T(TranslationFailedException.Classify(ex) switch
    {
        FailureKind.Offline => "err.offline",
        FailureKind.Busy => "err.busy",
        FailureKind.Slow => "err.slow",
        _ => "err.other"
    });

    public static string FormatLanguageName(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return "";
        var p = code.Split('-', '_')[0].ToLowerInvariant();
        return T($"lang.{p}") is string s && s != $"lang.{p}" ? s : code;
    }

    public static string NativeShortTag(string nativeCode) => nativeCode.Split('-')[0].ToLowerInvariant() switch
    {
        "en" => "EN",
        "es" => "ES",
        "tr" => "TR",
        _ => "PT"
    };

    private static readonly Dictionary<string, Dictionary<string, string>> Strings = new()
    {
        // Window / Header
        ["app.title"] = new() { ["pt"] = "Translate", ["en"] = "Translate", ["es"] = "Translate", ["tr"] = "Translate" },
        ["app.settings"] = new() { ["pt"] = "Configurações", ["en"] = "Settings", ["es"] = "Configuración", ["tr"] = "Ayarlar" },
        ["app.back"] = new() { ["pt"] = "← Voltar", ["en"] = "← Back", ["es"] = "← Volver", ["tr"] = "← Geri" },
        ["app.already_running"] = new()
        {
            ["pt"] = "O Translate já está rodando na bandeja do Windows.\n\n• Alt+T → Abrir/fechar\n• Alt+Shift+T → Ligar/desligar automático\n• Selecionar texto → botão \"Traduzir\" (ou F4)",
            ["en"] = "Translate is already running in the Windows system tray.\n\n• Alt+T → Open/close\n• Alt+Shift+T → Toggle auto-translate\n• Select text → click \"Translate\" (or press F4)",
            ["es"] = "Translate ya está abierto en la bandeja de Windows.\n\n• Alt+T → Abrir/cerrar\n• Alt+Shift+T → Activar/desactivar automático\n• Seleccionar texto → botón \"Traducir\" (o F4)",
            ["tr"] = "Translate zaten Windows sistem tepsisinde çalışıyor.\n\n• Alt+T → Aç/kapat\n• Alt+Shift+T → Otomatik çeviriyi aç/kapat\n• Metin seç → \"Çevir\" butonuna tıkla (veya F4)"
        },

        // Tooltips header
        ["tip.minimize"] = new()
        {
            ["pt"] = "Minimizar para a barra de tarefas",
            ["en"] = "Minimize to taskbar",
            ["es"] = "Minimizar a la barra de tareas",
            ["tr"] = "Görev çubuğuna küçült"
        },
        ["tip.help"] = new() { ["pt"] = "Como usar", ["en"] = "How to use", ["es"] = "Cómo usar", ["tr"] = "Nasıl kullanılır" },
        ["tip.settings"] = new() { ["pt"] = "Configurações", ["en"] = "Settings", ["es"] = "Configuración", ["tr"] = "Ayarlar" },
        ["tip.close"] = new() { ["pt"] = "Esconder (continua funcionando)", ["en"] = "Hide (keeps running)", ["es"] = "Ocultar (sigue funcionando)", ["tr"] = "Gizle (çalışmaya devam eder)" },

        // First-run guide
        ["guide.title"] = new() { ["pt"] = "Como usar", ["en"] = "How to use", ["es"] = "Cómo usar", ["tr"] = "Nasıl kullanılır" },
        ["guide.ok"] = new() { ["pt"] = "Entendi ✓", ["en"] = "Got it ✓", ["es"] = "Entendido ✓", ["tr"] = "Anladım ✓" },
        ["guide.step1.b"] = new() { ["pt"] = "1. Escrever:", ["en"] = "1. Write:", ["es"] = "1. Escribir:", ["tr"] = "1. Yaz:" },
        ["guide.step1.t"] = new() { ["pt"] = " com a chave verde ligada, escreva no seu idioma no Discord, WhatsApp ou Facebook e aperte Enter. A mensagem sai traduzida.", ["en"] = " with the green switch on, write in your language on Discord, WhatsApp or Facebook and press Enter. It is sent translated.", ["es"] = " con el interruptor verde activado, escribe en tu idioma en Discord, WhatsApp o Facebook y pulsa Enter. Se envía traducido.", ["tr"] = " yeşil anahtar açıkken Discord, WhatsApp veya Facebook'ta kendi dilinde yaz ve Enter'a bas. Mesajın çevrilip gönderilir." },
        ["guide.step2.b"] = new() { ["pt"] = "2. Ler:", ["en"] = "2. Read:", ["es"] = "2. Leer:", ["tr"] = "2. Oku:" },
        ["guide.step2.t"] = new() { ["pt"] = " selecione a mensagem com o mouse e clique em \"Traduzir\" (ou aperte F4).", ["en"] = " select the message with the mouse and click \"Translate\" (or press F4).", ["es"] = " selecciona el mensaje con el ratón y haz clic en \"Traducir\" (o pulsa F4).", ["tr"] = " mesajı fareyle seç, çıkan \"Çevir\" düğmesine tıkla (veya F4)." },
        ["guide.step3.b"] = new() { ["pt"] = "3. Esconder:", ["en"] = "3. Hide:", ["es"] = "3. Ocultar:", ["tr"] = "3. Gizle:" },
        ["guide.step3.t"] = new() { ["pt"] = " feche esta janela no ×; o tradutor continua ligado. Para abrir de novo, clique no ícone perto do relógio (setinha ^), no canto do chat ou aperte Alt+T.", ["en"] = " close this window with ×; the translator keeps running. To reopen it, click the icon near the clock (^ arrow), the chat corner, or press Alt+T.", ["es"] = " cierra esta ventana con ×; el traductor sigue activo. Para abrirla otra vez, haz clic en el icono junto al reloj (flecha ^), la esquina del chat o pulsa Alt+T.", ["tr"] = " bu pencereyi × ile kapat, çeviri çalışmaya devam eder. Tekrar açmak için saatin yanındaki simgeye (^ oku), sohbet köşesine tıkla veya Alt+T'ye bas." },

        // Main Modal
        ["auto.title"] = new() { ["pt"] = "Traduzir ao apertar Enter", ["en"] = "Translate when I press Enter", ["es"] = "Traducir al pulsar Enter", ["tr"] = "Enter'a basınca çevir" },
        ["auto.hint.on"] = new() { ["pt"] = "Ligado: escreva no chat e aperte Enter.", ["en"] = "On: write in the chat and press Enter.", ["es"] = "Activado: escribe en el chat y pulsa Enter.", ["tr"] = "Açık: sohbette yaz ve Enter'a bas." },
        ["auto.hint.off"] = new() { ["pt"] = "Desligado: suas mensagens saem sem tradução.", ["en"] = "Off: your messages are sent without translation.", ["es"] = "Desactivado: tus mensajes salen sin traducir.", ["tr"] = "Kapalı: mesajların çevrilmeden gönderilir." },
        ["auto.hint.paused"] = new() { ["pt"] = "Não traduz nesta conversa.", ["en"] = "Not translating in this chat.", ["es"] = "No traduce en este chat.", ["tr"] = "Bu sohbette çeviri yapılmıyor." },
        ["pause.btn"] = new() { ["pt"] = "Não traduzir nesta conversa", ["en"] = "Don't translate in this chat", ["es"] = "No traducir en este chat", ["tr"] = "Bu sohbette çevirme" },
        ["pause.btn.on"] = new() { ["pt"] = "Voltar a traduzir nesta conversa", ["en"] = "Translate in this chat again", ["es"] = "Volver a traducir en este chat", ["tr"] = "Bu sohbette yeniden çevir" },
        ["pause.tip"] = new() { ["pt"] = "Use em conversas com gente que já fala seu idioma", ["en"] = "Use it in chats with people who already speak your language", ["es"] = "Úsalo en chats con gente que ya habla tu idioma", ["tr"] = "Zaten senin dilini konuşan kişilerle olan sohbetlerde kullan" },
        ["lbl.from"] = new() { ["pt"] = "SEU IDIOMA", ["en"] = "YOUR LANGUAGE", ["es"] = "TU IDIOMA", ["tr"] = "SENİN DİLİN" },
        ["lbl.to"] = new() { ["pt"] = "IDIOMA DA OUTRA PESSOA", ["en"] = "OTHER PERSON'S LANGUAGE", ["es"] = "IDIOMA DE LA OTRA PERSONA", ["tr"] = "KARŞINDAKİNİN DİLİ" },
        ["lbl.tone"] = new() { ["pt"] = "ESTILO", ["en"] = "TONE", ["es"] = "ESTILO", ["tr"] = "ÜSLUP" },
        ["tone.natural"] = new() { ["pt"] = "Natural", ["en"] = "Natural", ["es"] = "Natural", ["tr"] = "Doğal" },
        ["tone.gamer"] = new() { ["pt"] = "Gamer", ["en"] = "Gamer", ["es"] = "Gamer", ["tr"] = "Oyuncu" },
        ["tone.formal"] = new() { ["pt"] = "Formal", ["en"] = "Formal", ["es"] = "Formal", ["tr"] = "Resmi" },
        ["footer.tip"] = new() { ["pt"] = "Para ler uma mensagem: selecione e clique em Traduzir (ou F4)", ["en"] = "To read a message: select it and click Translate (or F4)", ["es"] = "Para leer un mensaje: selecciónalo y haz clic en Traducir (o F4)", ["tr"] = "Mesaj okumak için: mesajı seç, Çevir'e tıkla (veya F4)" },

        // Selection popup & inline receive bubble
        ["sel.translate"] = new() { ["pt"] = "Traduzir", ["en"] = "Translate", ["es"] = "Traducir", ["tr"] = "Çevir" },
        ["sel.tip"] = new() { ["pt"] = "Traduzir texto selecionado", ["en"] = "Translate selected text", ["es"] = "Traducir texto seleccionado", ["tr"] = "Seçili metni çevir" },
        ["recv.loading"] = new() { ["pt"] = "Traduzindo...", ["en"] = "Translating...", ["es"] = "Traduciendo...", ["tr"] = "Çevriliyor..." },
        ["recv.reading"] = new() { ["pt"] = "(lendo...)", ["en"] = "(reading...)", ["es"] = "(leyendo...)", ["tr"] = "(okunuyor...)" },
        ["recv.from"] = new() { ["pt"] = "traduzido de {0}", ["en"] = "translated from {0}", ["es"] = "traducido de {0}", ["tr"] = "{0} dilinden çevrildi" },
        ["recv.generic"] = new() { ["pt"] = "traduzido", ["en"] = "translated", ["es"] = "traducido", ["tr"] = "çevrildi" },
        ["recv.reply_to"] = new() { ["pt"] = "resposta → {0}", ["en"] = "reply → {0}", ["es"] = "respuesta → {0}", ["tr"] = "yanıt → {0}" },
        ["recv.copy"] = new() { ["pt"] = "Copiar", ["en"] = "Copy", ["es"] = "Copiar", ["tr"] = "Kopyala" },
        ["recv.copied"] = new() { ["pt"] = "Copiado ✓", ["en"] = "Copied ✓", ["es"] = "Copiado ✓", ["tr"] = "Kopyalandı ✓" },
        ["recv.dismiss"] = new() { ["pt"] = "Fechar", ["en"] = "Dismiss", ["es"] = "Cerrar", ["tr"] = "Kapat" },
        ["recv.fail"] = new() { ["pt"] = "(falha)", ["en"] = "(failed)", ["es"] = "(error)", ["tr"] = "(hata)" },

        // Floating corner indicator & toasts
        ["toast.translating"] = new() { ["pt"] = "Traduzindo...", ["en"] = "Translating...", ["es"] = "Traduciendo...", ["tr"] = "Çevriliyor..." },
        ["toast.error_kept"] = new() { ["pt"] = "Sua mensagem não foi enviada; o texto continua no chat.", ["en"] = "Your message was not sent; the text is still in the chat.", ["es"] = "Tu mensaje no se envió; el texto sigue en el chat.", ["tr"] = "Mesajın gönderilmedi, yazdığın metin sohbette duruyor." },
        ["toast.error_copied"] = new() { ["pt"] = "Sua mensagem não foi enviada; o texto foi copiado (Ctrl+V para colar).", ["en"] = "Your message was not sent; the text was copied (press Ctrl+V to paste).", ["es"] = "Tu mensaje no se envió; el texto se copió (Ctrl+V para pegar).", ["tr"] = "Mesajın gönderilmedi, yazdığın metin kopyalandı (yapıştırmak için Ctrl+V)." },
        ["toast.focus_lost"] = new() { ["pt"] = "Você saiu do chat durante a tradução. A tradução foi copiada (Ctrl+V para colar).", ["en"] = "You left the chat while translating. The translation was copied (press Ctrl+V to paste).", ["es"] = "Saliste del chat durante la traducción. Se copió la traducción (Ctrl+V para pegar).", ["tr"] = "Çeviri sırasında sohbetten çıktın. Çeviri kopyalandı (yapıştırmak için Ctrl+V)." },
        ["toast.paused_here"] = new() { ["pt"] = "{0} (pausado aqui)", ["en"] = "{0} (paused here)", ["es"] = "{0} (pausado aquí)", ["tr"] = "{0} (duraklatıldı)" },
        ["float.tip"] = new()
        {
            ["pt"] = "Tradutor ({0} → {1}) • {2}\nAuto: {3}\nClique: abrir  |  Direito: ligar/desligar  |  Arraste: mover",
            ["en"] = "Translator ({0} → {1}) • {2}\nAuto: {3}\nClick: open  |  Right-click: toggle auto  |  Drag: move",
            ["es"] = "Traductor ({0} → {1}) • {2}\nAuto: {3}\nClic: abrir  |  Derecho: activar/desactivar  |  Arrastrar: mover",
            ["tr"] = "Çevirmen ({0} → {1}) • {2}\nOtomatik: {3}\nTıkla: aç  |  Sağ tık: aç/kapat  |  Sürükle: taşı"
        },
        ["state.on"] = new() { ["pt"] = "LIGADO", ["en"] = "ON", ["es"] = "ACTIVADO", ["tr"] = "AÇIK" },
        ["state.off"] = new() { ["pt"] = "desligado", ["en"] = "off", ["es"] = "desactivado", ["tr"] = "kapalı" },
        ["state.paused"] = new() { ["pt"] = "pausado nesta conversa", ["en"] = "paused in this chat", ["es"] = "pausado en este chat", ["tr"] = "bu sohbette duraklatıldı" },

        // Settings
        ["set.sec.general"] = new() { ["pt"] = "GERAL", ["en"] = "GENERAL", ["es"] = "GENERAL", ["tr"] = "GENEL" },
        ["set.ui_lang"] = new() { ["pt"] = "Seu idioma:", ["en"] = "Your language:", ["es"] = "Tu idioma:", ["tr"] = "Senin dilin:" },
        ["set.startup"] = new() { ["pt"] = "Abrir junto com o Windows (fica perto do relógio)", ["en"] = "Start with Windows (stays near the clock)", ["es"] = "Iniciar con Windows (queda junto al reloj)", ["tr"] = "Windows açılınca başlat (saatin yanında bekler)" },
        ["set.auto_match"] = new() { ["pt"] = "Lembrar o idioma de cada conversa", ["en"] = "Remember the language of each chat", ["es"] = "Recordar el idioma de cada chat", ["tr"] = "Her sohbetin dilini hatırla" },
        ["set.auto_match_desc"] = new() { ["pt"] = "Ao traduzir uma mensagem, sua resposta passa a sair no idioma dela.", ["en"] = "When you translate a message, your reply switches to its language.", ["es"] = "Al traducir un mensaje, tu respuesta pasa a salir en ese idioma.", ["tr"] = "Bir mesajı çevirdiğinde, yanıtın da o dile çevrilir." },
        ["set.slang"] = new() { ["pt"] = "Entender gírias brasileiras (vc, pq, blz, vlw, tmj, kkk)", ["en"] = "Normalize Brazilian chat slang (when source is PT-BR)", ["es"] = "Normalizar jerga brasileña (cuando el origen es PT-BR)", ["tr"] = "Brezilya sohbet argosunu düzenle (kaynak PT-BR ise)" },
        ["set.float"] = new() { ["pt"] = "Mostrar o ícone no canto do chat", ["en"] = "Show the icon in the corner of the chat", ["es"] = "Mostrar el icono en la esquina del chat", ["tr"] = "Sohbetin köşesinde simgeyi göster" },
        ["set.chibi"] = new() { ["pt"] = "Usar avatar Chibi no sinal do canto", ["en"] = "Use Chibi avatar on corner indicator", ["es"] = "Usar avatar Chibi en el indicador", ["tr"] = "Köşe simgesinde Chibi avatarı kullan" },
        ["set.pos_label"] = new() { ["pt"] = "Posição rápida do sinal (ou arraste livremente):", ["en"] = "Quick corner position (or drag freely):", ["es"] = "Posición rápida (o arrastra libremente):", ["tr"] = "Hızlı konum (veya istediğin yere sürükle):" },
        ["set.pos_corner"] = new() { ["pt"] = "Canto inf. direito", ["en"] = "Bottom-right corner", ["es"] = "Esquina inf. derecha", ["tr"] = "Sağ alt köşe" },
        ["set.pos_chat1"] = new() { ["pt"] = "Chat (sem lateral)", ["en"] = "Chat (no sidebar)", ["es"] = "Chat (sin panel)", ["tr"] = "Sohbet (yan panelsiz)" },
        ["set.pos_chat2"] = new() { ["pt"] = "Chat (com lateral)", ["en"] = "Chat (with sidebar)", ["es"] = "Chat (con panel)", ["tr"] = "Sohbet (yan panelli)" },
        ["set.clear_mem"] = new() { ["pt"] = "Limpar idiomas salvos por conversa ({0})", ["en"] = "Clear saved chat languages ({0})", ["es"] = "Borrar idiomas guardados por chat ({0})", ["tr"] = "Kayıtlı sohbet dillerini temizle ({0})" },
        ["set.cleared"] = new() { ["pt"] = "Memória limpa ✓", ["en"] = "Cleared ✓", ["es"] = "Borrado ✓", ["tr"] = "Temizlendi ✓" },

        ["set.sec.read"] = new() { ["pt"] = "LER MENSAGENS", ["en"] = "READ MESSAGES", ["es"] = "LEER MENSAJES", ["tr"] = "MESAJLARI OKU" },
        ["set.sel_popup"] = new() { ["pt"] = "Mostrar botão \"Traduzir\" ao selecionar texto", ["en"] = "Show \"Translate\" button when selecting text", ["es"] = "Mostrar botón \"Traducir\" al seleccionar texto", ["tr"] = "Metin seçince \"Çevir\" düğmesini göster" },
        ["set.alt_click"] = new() { ["pt"] = "Alt + Clique direto em cima da mensagem", ["en"] = "Alt + Click directly on a message", ["es"] = "Alt + Clic directo sobre un mensaje", ["tr"] = "Mesajın üzerine Alt + Tıkla ile çevir" },
        ["set.f4_hint"] = new() { ["pt"] = "Atalho: selecione o texto e aperte F4", ["en"] = "Shortcut: select the text and press F4", ["es"] = "Atajo: selecciona el texto y pulsa F4", ["tr"] = "Kısayol: metni seç ve F4'e bas" },

        ["set.sec.apps"] = new() { ["pt"] = "ONDE FUNCIONA", ["en"] = "WHERE IT WORKS", ["es"] = "DÓNDE FUNCIONA", ["tr"] = "NEREDE ÇALIŞIR" },
        ["set.all_browsers"] = new() { ["pt"] = "Qualquer site no navegador", ["en"] = "Any browser website", ["es"] = "Cualquier web en el navegador", ["tr"] = "Tarayıcıdaki tüm siteler" },
        ["set.custom_apps"] = new() { ["pt"] = "Outros apps ou sites (vírgula — ex: Telegram, Slack):", ["en"] = "Other apps or sites (comma — e.g. Telegram, Slack):", ["es"] = "Otras apps o sitios (coma — ej: Telegram, Slack):", ["tr"] = "Diğer uygulamalar/siteler (virgülle — örn: Telegram, Slack):" },
        ["set.save"] = new() { ["pt"] = "Salvar", ["en"] = "Save", ["es"] = "Guardar", ["tr"] = "Kaydet" },
        ["set.saved"] = new() { ["pt"] = "Salvo ✓", ["en"] = "Saved ✓", ["es"] = "Guardado ✓", ["tr"] = "Kaydedildi ✓" },

        ["set.adv_open"] = new() { ["pt"] = "Opções avançadas ▾", ["en"] = "Advanced options ▾", ["es"] = "Opciones avanzadas ▾", ["tr"] = "Gelişmiş ayarlar ▾" },
        ["set.adv_close"] = new() { ["pt"] = "Opções avançadas ▴", ["en"] = "Advanced options ▴", ["es"] = "Opciones avanzadas ▴", ["tr"] = "Gelişmiş ayarlar ▴" },
        ["set.engine"] = new() { ["pt"] = "MOTOR DE TRADUÇÃO", ["en"] = "TRANSLATION ENGINE", ["es"] = "MOTOR DE TRADUCCIÓN", ["tr"] = "ÇEVİRİ MOTORU" },
        ["set.api_note"] = new()
        {
            ["pt"] = "Opcional: já funciona grátis sem chave (Lara, Google e MyMemory). Chaves ficam salvas só no seu PC.",
            ["en"] = "Optional: works free without a key (Lara, Google and MyMemory). Keys are saved only on your PC.",
            ["es"] = "Opcional: funciona gratis sin clave (Lara, Google y MyMemory). Las claves se guardan solo en tu PC.",
            ["tr"] = "İsteğe bağlı: anahtar olmadan ücretsiz çalışır (Lara, Google ve MyMemory). Anahtarlar sadece senin PC'nde saklanır."
        },

        // Tray menu
        ["tray.open"] = new() { ["pt"] = "Abrir Translate (Alt+T)", ["en"] = "Open Translate (Alt+T)", ["es"] = "Abrir Translate (Alt+T)", ["tr"] = "Translate'i Aç (Alt+T)" },
        ["tray.auto"] = new() { ["pt"] = "Traduzir automático no Enter (Alt+Shift+T)", ["en"] = "Auto-translate on Enter (Alt+Shift+T)", ["es"] = "Traducir automático con Enter (Alt+Shift+T)", ["tr"] = "Enter ile otomatik çevir (Alt+Shift+T)" },
        ["tray.float"] = new() { ["pt"] = "Mostrar sinal no canto", ["en"] = "Show corner indicator", ["es"] = "Mostrar indicador en esquina", ["tr"] = "Köşe simgesini göster" },
        ["tray.chibi"] = new() { ["pt"] = "Usar Chibi no sinal", ["en"] = "Use Chibi on indicator", ["es"] = "Usar Chibi en el indicador", ["tr"] = "Simgede Chibi kullan" },
        ["tray.pos"] = new() { ["pt"] = "Posição do sinal", ["en"] = "Indicator position", ["es"] = "Posición del indicador", ["tr"] = "Simge konumu" },
        ["tray.exit"] = new() { ["pt"] = "Sair", ["en"] = "Quit", ["es"] = "Salir", ["tr"] = "Çıkış" },

        ["app.unzip"] = new() { ["pt"] = "O programa foi aberto de dentro do ZIP e não consegue guardar seus ajustes.\n\n1. Clique com o botão direito no ZIP → \"Extrair tudo\".\n2. Abra o TranslateModal.exe da pasta que aparecer.", ["en"] = "The program was opened from inside the ZIP, so it cannot save your settings.\n\n1. Right-click the ZIP → \"Extract all\".\n2. Open TranslateModal.exe from the new folder.", ["es"] = "El programa se abrió desde dentro del ZIP y no puede guardar tus ajustes.\n\n1. Clic derecho en el ZIP → \"Extraer todo\".\n2. Abre TranslateModal.exe desde la carpeta nueva.", ["tr"] = "Program ZIP dosyasının içinden açıldı, bu yüzden ayarların kaydedilemez.\n\n1. ZIP dosyasına sağ tıkla → \"Tümünü ayıkla\".\n2. Açılan klasördeki TranslateModal.exe dosyasını çalıştır." },
        ["hide.notice"] = new() { ["pt"] = "Continuo funcionando aqui. Clique neste ícone para abrir. Para fechar de vez: botão direito → Sair.", ["en"] = "Still running here. Click this icon to open. To close it for good: right-click → Quit.", ["es"] = "Sigo funcionando aquí. Haz clic en este icono para abrir. Para cerrar del todo: clic derecho → Salir.", ["tr"] = "Program burada çalışmaya devam ediyor. Açmak için bu simgeye tıkla. Tamamen kapatmak için: sağ tık → Çıkış." },
        ["err.offline"] = new() { ["pt"] = "Sem internet. Confira sua conexão e tente de novo.", ["en"] = "No internet. Check your connection and try again.", ["es"] = "Sin internet. Revisa tu conexión e inténtalo de nuevo.", ["tr"] = "İnternet bağlantısı yok. Bağlantını kontrol edip tekrar dene." },
        ["err.busy"] = new() { ["pt"] = "Muitas traduções seguidas. Espere alguns minutos e tente de novo.", ["en"] = "Too many translations in a row. Wait a few minutes and try again.", ["es"] = "Demasiadas traducciones seguidas. Espera unos minutos e inténtalo de nuevo.", ["tr"] = "Art arda çok fazla çeviri yapıldı. Birkaç dakika bekleyip tekrar dene." },
        ["err.slow"] = new() { ["pt"] = "A tradução demorou demais. Tente de novo.", ["en"] = "The translation took too long. Try again.", ["es"] = "La traducción tardó demasiado. Inténtalo de nuevo.", ["tr"] = "Çeviri çok uzun sürdü. Tekrar dene." },
        ["err.other"] = new() { ["pt"] = "Não deu para traduzir. Tente de novo daqui a pouco.", ["en"] = "Could not translate. Try again in a moment.", ["es"] = "No se pudo traducir. Inténtalo de nuevo en un momento.", ["tr"] = "Çeviri yapılamadı. Biraz sonra tekrar dene." },
        ["recv.select_first"] = new() { ["pt"] = "Selecione uma mensagem com o mouse e tente de novo.", ["en"] = "Select a message with the mouse and try again.", ["es"] = "Selecciona un mensaje con el ratón e inténtalo de nuevo.", ["tr"] = "Önce fareyle bir mesaj seç, sonra tekrar dene." },
        ["first.title"] = new() { ["pt"] = "Que idioma a outra pessoa fala?", ["en"] = "What language does the other person speak?", ["es"] = "¿Qué idioma habla la otra persona?", ["tr"] = "Karşındaki kişi hangi dili konuşuyor?" },
        ["first.auto"] = new() { ["pt"] = "Traduzir minhas mensagens quando eu apertar Enter", ["en"] = "Translate my messages when I press Enter", ["es"] = "Traducir mis mensajes cuando pulse Enter", ["tr"] = "Enter'a bastığımda mesajlarımı çevir" },
        ["first.startup"] = new() { ["pt"] = "Abrir junto com o Windows (fica perto do relógio)", ["en"] = "Start with Windows (stays near the clock)", ["es"] = "Iniciar con Windows (queda junto al reloj)", ["tr"] = "Windows açılınca başlat (saatin yanında bekler)" },
        ["first.privacy"] = new() { ["pt"] = "O texto vai para serviços de tradução na internet (Lara, Google ou MyMemory). Não traduza senhas nem dados pessoais.", ["en"] = "The text goes to online translation services (Lara, Google or MyMemory). Do not translate passwords or personal data.", ["es"] = "El texto va a servicios de traducción en internet (Lara, Google o MyMemory). No traduzcas contraseñas ni datos personales.", ["tr"] = "Metin, internetteki çeviri hizmetlerine (Lara, Google veya MyMemory) gönderilir. Şifre veya kişisel bilgi çevirme." },
        ["first.start"] = new() { ["pt"] = "Começar", ["en"] = "Start", ["es"] = "Empezar", ["tr"] = "Başla" },
        ["try.label"] = new() { ["pt"] = "Teste aqui (não envia para ninguém):", ["en"] = "Try it here (nothing is sent to anyone):", ["es"] = "Prueba aquí (no se envía a nadie):", ["tr"] = "Burada dene (kimseye gönderilmez):" },
        ["try.placeholder"] = new() { ["pt"] = "Digite uma frase para testar...", ["en"] = "Type a phrase to try...", ["es"] = "Escribe una frase para probar...", ["tr"] = "Denemek için bir cümle yaz..." },
        ["footer.hotkey_taken"] = new() { ["pt"] = "Outro programa já usa Alt+T. Para abrir, clique no ícone perto do relógio.", ["en"] = "Another program already uses Alt+T. To open, click the icon near the clock.", ["es"] = "Otro programa ya usa Alt+T. Para abrir, haz clic en el icono junto al reloj.", ["tr"] = "Alt+T başka bir programda kullanılıyor. Açmak için saatin yanındaki simgeye tıkla." },
        ["footer.toggle_hotkey_taken"] = new() { ["pt"] = "Outro programa já usa Alt+Shift+T. Use a chave verde acima para ligar/desligar.", ["en"] = "Another program already uses Alt+Shift+T. Use the green switch above to toggle.", ["es"] = "Otro programa ya usa Alt+Shift+T. Usa el interruptor verde de arriba.", ["tr"] = "Alt+Shift+T başka bir programda kullanılıyor. Aç/kapat için yukarıdaki yeşil anahtarı kullan." },
        ["footer.both_hotkeys_taken"] = new() { ["pt"] = "Alt+T e Alt+Shift+T já estão em uso por outro programa. Use a bandeja e a chave verde.", ["en"] = "Alt+T and Alt+Shift+T are already used by another program. Use the tray icon and green switch.", ["es"] = "Alt+T y Alt+Shift+T ya están en uso. Usa la bandeja y el interruptor verde.", ["tr"] = "Alt+T ve Alt+Shift+T başka bir programda kullanılıyor. Sistem tepsisini ve yeşil anahtarı kullan." },
        ["set.quit"] = new() { ["pt"] = "Fechar o programa", ["en"] = "Quit the program", ["es"] = "Cerrar el programa", ["tr"] = "Programı kapat" },
        ["update.available"] = new() { ["pt"] = "Nova versão disponível (v{0}) — Baixar", ["en"] = "New version available (v{0}) — Download", ["es"] = "Nueva versión disponible (v{0}) — Descargar", ["tr"] = "Yeni sürüm mevcut (v{0}) — İndir" },
        // Language display names
        ["lang.pt"] = new() { ["pt"] = "Português", ["en"] = "Portuguese", ["es"] = "Portugués", ["tr"] = "Portekizce" },
        ["lang.en"] = new() { ["pt"] = "Inglês", ["en"] = "English", ["es"] = "Inglés", ["tr"] = "İngilizce" },
        ["lang.es"] = new() { ["pt"] = "Espanhol", ["en"] = "Spanish", ["es"] = "Español", ["tr"] = "İspanyolca" },
        ["lang.tr"] = new() { ["pt"] = "Turco", ["en"] = "Turkish", ["es"] = "Turco", ["tr"] = "Türkçe" },
        ["lang.zh"] = new() { ["pt"] = "Chinês", ["en"] = "Chinese", ["es"] = "Chino", ["tr"] = "Çince" },
        ["lang.ja"] = new() { ["pt"] = "Japonês", ["en"] = "Japanese", ["es"] = "Japonés", ["tr"] = "Japonca" },
        ["lang.ko"] = new() { ["pt"] = "Coreano", ["en"] = "Korean", ["es"] = "Coreano", ["tr"] = "Korece" },
        ["lang.ru"] = new() { ["pt"] = "Russo", ["en"] = "Russian", ["es"] = "Ruso", ["tr"] = "Rusça" },
        ["lang.fr"] = new() { ["pt"] = "Francês", ["en"] = "French", ["es"] = "Francés", ["tr"] = "Fransızca" },
        ["lang.de"] = new() { ["pt"] = "Alemão", ["en"] = "German", ["es"] = "Alemán", ["tr"] = "Almanca" },
        ["lang.it"] = new() { ["pt"] = "Italiano", ["en"] = "Italian", ["es"] = "Italiano", ["tr"] = "İtalyanca" },
        ["lang.pl"] = new() { ["pt"] = "Polonês", ["en"] = "Polish", ["es"] = "Polaco", ["tr"] = "Lehçe" },
        ["lang.id"] = new() { ["pt"] = "Indonésio", ["en"] = "Indonesian", ["es"] = "Indonesio", ["tr"] = "Endonezce" },
        ["lang.ar"] = new() { ["pt"] = "Árabe", ["en"] = "Arabic", ["es"] = "Árabe", ["tr"] = "Arapça" },
    };
}
