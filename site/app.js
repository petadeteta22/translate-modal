const DOWNLOAD_URL = "https://github.com/petadeteta22/translate-modal/releases/latest/download/TranslateModal-Setup-win-x64.exe";
const PORTABLE_URL = "https://github.com/petadeteta22/translate-modal/releases/latest/download/TranslateModal-win-x64.zip";
const VIRUSTOTAL_URL = "";

const SEND_DEMO = {
  pt: { typed: "E aí, bora jogar hoje à noite?", sent: "Hey, bu akşam oyun oynayalım mı?", tag: "TR", incoming: "Akşam oyuna girecek misin dostum?", author: "Mehmet", you: "Você" },
  en: { typed: "Hey, wanna run a dungeon tonight?", sent: "Oye, ¿te apuntas a una mazmorra esta noche?", tag: "ES-LA", incoming: "¿Hacemos una dungeon esta noche?", author: "Mateo", you: "You" },
  es: { typed: "¿Hacemos la raid esta noche o mañana?", sent: "A gente vai fazer a raid hoje à noite ou amanhã?", tag: "PT-BR", incoming: "E aí, bora jogar hoje à noite?", author: "Lucas", you: "Tú" },
  tr: { typed: "Akşam oyuna girecek misin dostum?", sent: "E aí, mano, vai jogar hoje à noite?", tag: "PT-BR", incoming: "E aí, bora jogar hoje à noite?", author: "Lucas", you: "Sen" }
};

const I18N = {
  pt: {
    page_title: "Translate Modal — Tradutor leve para Discord, WhatsApp e Facebook",
    skip: "Ir para o conteúdo",
    nav_steps: "Como usar",
    nav_keys: "Atalhos",
    nav_download: "Download",
    header_cta: "Baixar",
    eyebrow: "Windows 10/11 · v1.2.1",
    h1_a: "Escreva no seu idioma.",
    h1_b: "Envie no deles.",
    hero_lead: "Traduz o que você digita no Discord, WhatsApp e Facebook ao apertar Enter. Para ler respostas, selecione o texto ou aperte F4.",
    cta_download: "Baixar instalador (Windows)",
    cta_how: "Como funciona",
    hero_hint: "1 clique para instalar · Sem pedir administrador · SmartScreen: Mais informações → Executar assim mesmo.",
    hero_meta: "Grátis · Sem conta · Sem chave de API · 69 MB",
    shot_caption: "Janela real do Translate Modal 1.2.1 com tradução ao vivo",
    alt_hero: "Janela real do Translate Modal 1.2.1 em português",
    alt_pill: "Botão flutuante Traduzir",
    alt_bubble: "Bolha real com tradução da mensagem",
    alt_badge_on: "Indicador verde ligado no canto do chat",
    alt_badge_off: "Indicador cinza desligado no canto do chat",

    proof_title: "Na prática, sem sair do chat",
    proof_sub: "Veja como o envio automático no Enter e a leitura de mensagens funcionam lado a lado.",
    tab_send: "Enviar com Enter",
    tab_read: "Ler mensagem",
    proof_channel: "chat-geral",
    send_press: "Apertar Enter ↵",
    send_reset: "Testar de novo",
    send_tag: "traduzido automático",
    send_placeholder: "Mensagem enviada traduzida — o texto no chat sai direto no outro idioma.",
    corner_title: "Indicador no canto do chat",
    corner_desc: "Mostra o idioma ativo e se o Enter automático está ligado. Arraste para qualquer canto.",
    badge_on_label: "Automático ligado",
    badge_off_label: "Desligado / pausado",
    proof_note: "Componentes reais do programa exibidos sobre uma linha ilustrativa de conversa.",

    steps_title: "Três passos, sem configuração técnica",
    s1_t: "Baixe e abra o instalador",
    s1_d: "Um único .exe com tema escuro que instala sem pedir administrador e cria o atalho. Também há opção de ZIP portátil logo abaixo.",
    s2_t: "Escolha os dois idiomas",
    s2_d: "Na primeira abertura você seleciona seu idioma (PT, EN, ES ou TR) e o idioma da outra pessoa. Teste em Teste aqui sem enviar nada.",
    s3_t: "Use direto no chat",
    s3_d: "Com a chave verde ligada, digite no Discord, WhatsApp ou Facebook e aperte Enter. Ele lembra o idioma de cada conversa.",

    det_title: "Feito para não atrapalhar o resto do PC",
    det_sub: "Tradutores improvisados costumam deixar gancho global ligado sempre e encher o Win+V de lixo. Aqui isso foi tratado de raiz.",
    d1_t: "Ganchos só dentro do chat",
    d1_d: "Teclado e mouse só são monitorados enquanto um chat habilitado está em foco. Em jogos, banco ou senhas, nenhum gancho fica ativo.",
    d2_t: "Área de transferência limpa",
    d2_d: "Textos temporários ficam fora do histórico Win+V e da nuvem do Windows. Prints, imagens e arquivos copiados são restaurados.",
    d3_t: "Três motores grátis em cadeia",
    d3_d: "Lara AI como padrão, Google+ e MyMemory como reserva automática. Chave própria opcional (Groq, Gemini, Ollama) em Opções avançadas.",
    d4_t: "Sempre pronto perto do relógio",
    d4_d: "Abre com o Windows silenciosamente perto do relógio (setinha ^), minimiza no —, esconde no × e fecha de vez em Engrenagem → Fechar o programa.",

    keys_title: "Apps suportados e atalhos",
    keys_sub: "Funciona por cima dos apps que você já usa, com opção de adicionar outros nomes de janela nas opções avançadas.",
    tag_custom: "+ apps personalizados",
    kbd_click: "Clique",
    kbd_right: "Botão direito",
    kbd_drag: "Arrastar",
    k1: "Abrir ou esconder a janela",
    k2: "Ligar ou desligar o envio automático",
    k3: "Traduzir texto selecionado (só com chat em foco)",
    k4: "Traduzir mensagem direto sob o mouse",
    k5: "Esconder na bandeja (continua funcionando)",
    k6: "No ícone do canto: abre a janela",
    k7: "No ícone do canto: liga/desliga automático",
    k8: "No ícone do canto: move para onde quiser",

    limits_title: "O que ele não faz",
    l1: "Roda apenas no Windows 10 e 11 (64-bit) — sem versão Mac, Linux ou celular.",
    l2: "Precisa de internet para traduzir (não tem modelo offline embutido).",
    l3: "Não traduz texto dentro de imagens, áudio ou vídeo — apenas mensagens de texto.",
    l4: "Ainda não tem assinatura digital paga, então o Windows pode exibir a tela azul do SmartScreen.",

    log_title: "Novidades da versão",
    c1: "Novo instalador oficial com tema azul-obsidiana (PT/EN/ES/TR), sem pedir administrador, com desinstalador limpo e opção de iniciar com o Windows.",
    c2: "Inicia com o Windows por padrão perto do relógio, respeitando quem desligar no instalador ou em Configurações.",
    c3: "Avisos de privacidade e API atualizados para citar Lara, Google e MyMemory (e Pollinations opcional), mais dica do ícone Chibi.",
    c4: "Ganchos de teclado e mouse ativos apenas enquanto um chat habilitado está em foco, e clipboard fora do Win+V.",
    c5: "Janela limpa sem bordas falsas, botão Copiar no Teste aqui e verificador automático de atualização.",

    dl_title: "Baixar v1.2.1",
    dl_copy: "Instalador de 64 bits com tema escuro — não exige .NET nem conta. Se preferir sem instalar, use o ZIP portátil (mova para Documentos).",
    dl_btn: "Baixar instalador (69 MB)",
    dl_portable: "ZIP portátil (67 MB)",
    dl_discord: "Discord do Peta",
    dl_notice: "Link direto ainda não configurado. Enquanto isso, pegue o instalador oficial no Discord do Peta.",
    dl_meta: "TranslateModal-Setup-win-x64.exe · Windows 10/11 · 64-bit",
    dl_source_warn: "No GitHub, baixe sempre em Releases (não clique em Code → Download ZIP — esse não tem o .exe).",

    trust_title: "Privacidade e SmartScreen",
    t1: "O texto traduzido vai para serviços online (Lara, Google ou MyMemory). Não traduza senhas nem dados bancários.",
    t2: "Nenhuma chave pessoal vai dentro do executável. Chaves opcionais ficam salvas só no seu computador.",
    t3: "Sem assinatura digital paga por enquanto: clique em Mais informações → Executar assim mesmo somente se baixou do link oficial.",
    sha_heading: "Verificação de integridade (SHA-256)",
    cmd_label: "Comando PowerShell para conferir o arquivo baixado",
    copy: "Copiar",
    copied: "Copiado",
    copied_announce: "Copiado para a área de transferência.",
    vt_label: "Ver relatório no VirusTotal ↗",

    faq_title: "Dúvidas comuns",
    q1: "Precisa pagar ou criar conta?",
    a1: "Não. É gratuito e funciona sem login. As chaves de Groq, Gemini ou Ollama local são totalmente opcionais.",
    q2: "Atrapalha jogos ou anti-cheat?",
    a2: "Fora dos chats habilitados os ganchos de teclado e mouse são desinstalados automaticamente, então não ficam ativos enquanto você joga.",
    q3: "Por que o × não fecha o programa?",
    a3: "Para continuar traduzindo enquanto você conversa sem ocupar a tela. Para encerrar de vez: Engrenagem → Fechar o programa, ou botão direito no ícone da bandeja → Sair.",
    q4: "Posso desligar só numa conversa em português?",
    a4: "Sim. Na própria janela há o botão Não traduzir nesta conversa, que salva a exceção por canal.",
    footer_source: "Código-fonte (GitHub)",
    footer_contact: "Contato"
  },
  en: {
    page_title: "Translate Modal — Lightweight translator for Discord, WhatsApp & Facebook",
    skip: "Skip to content",
    nav_steps: "How it works",
    nav_keys: "Shortcuts",
    nav_download: "Download",
    header_cta: "Download",
    eyebrow: "Windows 10/11 · v1.2.1",
    h1_a: "Write in your language.",
    h1_b: "Send in theirs.",
    hero_lead: "Translates what you type in Discord, WhatsApp, and Facebook when you press Enter. Select text or hit F4 to read replies.",
    cta_download: "Download Installer (Windows)",
    cta_how: "How it works",
    hero_hint: "1-click setup · No admin required · SmartScreen: More info → Run anyway.",
    hero_meta: "Free · No account · No API key · 69 MB",
    shot_caption: "Actual Translate Modal 1.2.1 window with live translation",
    alt_hero: "Actual Translate Modal 1.2.1 window in English",
    alt_pill: "Floating Translate button",
    alt_bubble: "Actual translation bubble",
    alt_badge_on: "Green corner indicator active",
    alt_badge_off: "Gray corner indicator paused",

    proof_title: "In practice, right inside the chat",
    proof_sub: "See how auto-send on Enter and inline message reading work side by side.",
    tab_send: "Send with Enter",
    tab_read: "Read message",
    proof_channel: "general-chat",
    send_press: "Press Enter ↵",
    send_reset: "Try again",
    send_tag: "auto-translated",
    send_placeholder: "Message sent translated — goes straight out in the other language.",
    corner_title: "Corner chat indicator",
    corner_desc: "Shows the active target language and whether auto-send is on. Drag anywhere.",
    badge_on_label: "Auto-translate on",
    badge_off_label: "Off / paused",
    proof_note: "Actual rendered app components placed over an illustrative chat message.",

    steps_title: "Three steps, no technical setup",
    s1_t: "Download and run the installer",
    s1_d: "One dark-themed .exe installs with no admin prompt and adds a Start menu shortcut. Portable ZIP also available below.",
    s2_t: "Pick both languages",
    s2_d: "Choose your language (PT, EN, ES, or TR) and the other person's. Test safely in Try it here.",
    s3_t: "Type right in the chat",
    s3_d: "With the green switch on, write in Discord, WhatsApp, or Facebook and press Enter. Remembers each chat.",

    det_title: "Built to stay out of the rest of your PC",
    det_sub: "Quick scripts leave global hooks running everywhere and clutter Win+V history. This handles both properly.",
    d1_t: "Hooks only while chatting",
    d1_d: "Keyboard and mouse hooks attach only when an enabled chat is focused. Zero hooks in games, banking, or passwords.",
    d2_t: "Clean clipboard",
    d2_d: "Temporary text swaps stay out of Win+V history and cloud sync. Screenshots, images, and files are preserved.",
    d3_t: "Three free fallback engines",
    d3_d: "Lara AI by default, Google+ and MyMemory as automatic fallbacks. Optional BYOK (Groq, Gemini, Ollama) in Advanced.",
    d4_t: "Always ready near the clock",
    d4_d: "Starts silently with Windows near the clock (^ arrow), minimizes with —, hides with ×, and exits cleanly via Gear → Quit the program.",

    keys_title: "Supported apps & shortcuts",
    keys_sub: "Works over the chat apps you already use, with custom window filters under Advanced.",
    tag_custom: "+ custom apps",
    kbd_click: "Click",
    kbd_right: "Right-click",
    kbd_drag: "Drag",
    k1: "Open or hide the window",
    k2: "Toggle auto-translate on Enter",
    k3: "Translate selected text (chat focused only)",
    k4: "Translate message under mouse cursor",
    k5: "Hide to tray (keeps running)",
    k6: "Corner badge: open window",
    k7: "Corner badge: toggle auto-translate",
    k8: "Corner badge: move anywhere",

    limits_title: "What it doesn't do",
    l1: "Windows 10 and 11 (64-bit) only — no Mac, Linux, or mobile build.",
    l2: "Requires internet to translate (no bundled offline model).",
    l3: "Does not translate text inside images, audio, or video — text messages only.",
    l4: "Not code-signed yet, so Windows may show SmartScreen on first launch.",

    log_title: "What's new",
    c1: "New obsidian-blue Windows installer (PT/EN/ES/TR), no admin prompt, clean uninstall, and optional auto-start checkbox.",
    c2: "Starts with Windows near the clock by default, respecting opt-out in the installer or Settings.",
    c3: "Privacy and API notices updated for Lara, Google, and MyMemory (plus optional Pollinations), and Chibi icon hint.",
    c4: "Keyboard and mouse hooks attach only while an enabled chat is focused; temporary clipboard skips Win+V.",
    c5: "Clean borderless window, Copy button in Try it here, and automatic update checker active.",

    dl_title: "Download v1.2.1",
    dl_copy: "64-bit dark-themed installer — no .NET install or account needed. Prefer portable? Grab the ZIP below (move it to Documents).",
    dl_btn: "Download installer (69 MB)",
    dl_portable: "Portable ZIP (67 MB)",
    dl_discord: "Peta's Discord",
    dl_notice: "Direct download URL isn't wired up yet. Grab the official installer from Peta's Discord meanwhile.",
    dl_meta: "TranslateModal-Setup-win-x64.exe · Windows 10/11 · 64-bit",
    dl_source_warn: "On GitHub, always grab the Releases ZIP (don't click Code → Download ZIP — it has no .exe).",

    trust_title: "Privacy & SmartScreen",
    t1: "Translated text goes to online services (Lara, Google, or MyMemory). Do not translate passwords or banking data.",
    t2: "No personal API keys are embedded in the binary. Optional keys stay strictly on your machine.",
    t3: "Unsigned for now: click More info → Run anyway only when downloaded from the official link.",
    sha_heading: "Integrity check (SHA-256)",
    cmd_label: "PowerShell command to verify the downloaded file",
    copy: "Copy",
    copied: "Copied",
    copied_announce: "Copied to clipboard.",
    vt_label: "View VirusTotal report ↗",

    faq_title: "Common questions",
    q1: "Is it free? Do I need an account?",
    a1: "Yes, free with no sign-up. Groq, Gemini, and local Ollama keys are completely optional.",
    q2: "Does it affect games or anti-cheat?",
    a2: "Input hooks uninstall automatically whenever focus leaves an enabled chat, so nothing stays active while gaming.",
    q3: "Why doesn't × exit the app?",
    a3: "So it keeps translating in the background without taking screen space. Quit via Gear → Quit the program, or tray right-click → Quit.",
    q4: "Can I pause it in one specific chat?",
    a4: "Yes. Click Don't translate in this chat inside the window to save an exception for that channel.",
    footer_source: "Source code (GitHub)",
    footer_contact: "Contact"
  },
  es: {
    page_title: "Translate Modal — Traductor ligero para Discord, WhatsApp y Facebook",
    skip: "Ir al contenido",
    nav_steps: "Cómo usar",
    nav_keys: "Atajos",
    nav_download: "Descargar",
    header_cta: "Descargar",
    eyebrow: "Windows 10/11 · v1.2.1",
    h1_a: "Escribe en tu idioma.",
    h1_b: "Envía en el suyo.",
    hero_lead: "Traduce lo que escribes en Discord, WhatsApp y Facebook al pulsar Enter. Selecciona texto o pulsa F4 para leer respuestas.",
    cta_download: "Descargar instalador (Windows)",
    cta_how: "Cómo funciona",
    hero_hint: "1 clic para instalar · Sin pedir administrador · SmartScreen: Más información → Ejecutar de todas formas.",
    hero_meta: "Gratis · Sin cuenta · Sin clave API · 69 MB",
    shot_caption: "Ventana real de Translate Modal 1.2.1 con traducción en vivo",
    alt_hero: "Ventana real de Translate Modal 1.2.1 en español",
    alt_pill: "Botón flotante Traducir",
    alt_bubble: "Burbuja real de traducción",
    alt_badge_on: "Indicador verde activado",
    alt_badge_off: "Indicador gris pausado",

    proof_title: "En la práctica, sin salir del chat",
    proof_sub: "Mira cómo el envío automático con Enter y la lectura en burbuja funcionan juntos.",
    tab_send: "Enviar con Enter",
    tab_read: "Leer mensaje",
    proof_channel: "chat-general",
    send_press: "Pulsar Enter ↵",
    send_reset: "Probar otra vez",
    send_tag: "traducido automático",
    send_placeholder: "Mensaje enviado traducido — sale directo en el otro idioma.",
    corner_title: "Indicador en la esquina",
    corner_desc: "Muestra el idioma activo y si el envío automático está encendido. Arrástralo donde quieras.",
    badge_on_label: "Automático activado",
    badge_off_label: "Desactivado / pausado",
    proof_note: "Componentes reales del programa sobre una línea ilustrativa de conversación.",

    steps_title: "Tres pasos, sin ajustes técnicos",
    s1_t: "Descarga y abre el instalador",
    s1_d: "Un solo .exe oscuro instala sin pedir administrador y crea el acceso directo. También hay ZIP portátil abajo.",
    s2_t: "Elige los dos idiomas",
    s2_d: "Selecciona tu idioma (PT, EN, ES o TR) y el de la otra persona. Prueba en Prueba aquí sin enviar nada.",
    s3_t: "Úsalo en el chat",
    s3_d: "Con el interruptor verde activo, escribe en Discord, WhatsApp o Facebook y pulsa Enter. Recuerda cada chat.",

    det_title: "Hecho para no estorbar al resto del PC",
    det_sub: "Los traductores improvisados dejan ganchos globales activos y llenan Win+V. Aquí se resolvió de raíz.",
    d1_t: "Ganchos solo en el chat",
    d1_d: "Teclado y ratón solo se escuchan con un chat habilitado en foco. En juegos, banca o contraseñas no queda ninguno activo.",
    d2_t: "Portapapeles limpio",
    d2_d: "Los textos temporales no entran en Win+V ni en la nube de Windows. Conserva capturas, imágenes y archivos.",
    d3_t: "Tres motores gratis en cadena",
    d3_d: "Lara AI por defecto, Google+ y MyMemory como respaldo. Clave propia opcional (Groq, Gemini, Ollama) en Avanzadas.",
    d4_t: "Siempre listo junto al reloj",
    d4_d: "Inicia con Windows junto al reloj (flecha ^), minimiza con —, oculta con × y cierra en Engranaje → Cerrar el programa.",

    keys_title: "Apps compatibles y atajos",
    keys_sub: "Funciona sobre las apps que ya usas, con filtros personalizados en Opciones avanzadas.",
    tag_custom: "+ apps personalizadas",
    kbd_click: "Clic",
    kbd_right: "Clic derecho",
    kbd_drag: "Arrastrar",
    k1: "Abrir u ocultar la ventana",
    k2: "Activar o desactivar envío automático",
    k3: "Traducir selección (solo con chat en foco)",
    k4: "Traducir mensaje bajo el ratón",
    k5: "Ocultar en la bandeja (sigue activo)",
    k6: "Icono de esquina: abrir ventana",
    k7: "Icono de esquina: activar/desactivar automático",
    k8: "Icono de esquina: mover donde quieras",

    limits_title: "Lo que no hace",
    l1: "Solo Windows 10 y 11 (64-bit) — sin versión para Mac, Linux ni móvil.",
    l2: "Necesita internet para traducir (sin modelo offline incluido).",
    l3: "No traduce texto en imágenes, audio ni vídeo — solo mensajes de texto.",
    l4: "Aún sin firma digital paga, así que Windows puede mostrar SmartScreen.",

    log_title: "Novedades",
    c1: "Nuevo instalador oscuro para Windows (PT/EN/ES/TR), sin administrador, con desinstalador limpio y opción de autoarranque.",
    c2: "Inicia con Windows junto al reloj por defecto, respetando si lo desactivas en el instalador o en Configuración.",
    c3: "Avisos de privacidad y API actualizados para Lara, Google y MyMemory (y Pollinations opcional), más aviso del icono Chibi.",
    c4: "Ganchos de entrada activos solo con un chat habilitado en foco; portapapeles fuera de Win+V.",
    c5: "Ventana limpia sin bordes falsos, botón Copiar en Prueba aquí y comprobador automático de actualización.",

    dl_title: "Descargar v1.2.1",
    dl_copy: "Instalador de 64 bits con tema oscuro — sin instalar .NET ni crear cuenta. ¿Prefieres portátil? Usa el ZIP (muévelo a Documentos).",
    dl_btn: "Descargar instalador (69 MB)",
    dl_portable: "ZIP portátil (67 MB)",
    dl_discord: "Discord de Peta",
    dl_notice: "Enlace directo aún sin configurar. Mientras tanto, consigue el instalador oficial en el Discord de Peta.",
    dl_meta: "TranslateModal-Setup-win-x64.exe · Windows 10/11 · 64-bit",
    dl_source_warn: "En GitHub, descarga siempre desde Releases (no pulses Code → Download ZIP — no trae el .exe).",

    trust_title: "Privacidad y SmartScreen",
    t1: "El texto traducido va a servicios en línea (Lara, Google o MyMemory). No traduzcas contraseñas ni datos bancarios.",
    t2: "No hay claves API personales dentro del ejecutable. Las opcionales quedan solo en tu PC.",
    t3: "Sin firma por ahora: pulsa Más información → Ejecutar de todas formas solo desde el enlace oficial.",
    sha_heading: "Verificación de integridad (SHA-256)",
    cmd_label: "Comando PowerShell para comprobar el archivo descargado",
    copy: "Copiar",
    copied: "Copiado",
    copied_announce: "Copiado al portapapeles.",
    vt_label: "Ver informe en VirusTotal ↗",

    faq_title: "Preguntas frecuentes",
    q1: "¿Es gratis? ¿Pide cuenta?",
    a1: "Sí, gratis y sin registro. Las claves de Groq, Gemini u Ollama local son opcionales.",
    q2: "¿Afecta juegos o anti-cheat?",
    a2: "Al salir de un chat habilitado, los ganchos se desinstalan automáticamente.",
    q3: "¿Por qué la × no cierra el programa?",
    a3: "Para seguir traduciendo sin ocupar pantalla. Para salir: Engranaje → Cerrar el programa, o bandeja → Salir.",
    q4: "¿Puedo pausarlo en un solo chat?",
    a4: "Sí. Pulsa No traducir en este chat para guardar la excepción de ese canal.",
    footer_source: "Código fuente (GitHub)",
    footer_contact: "Contacto"
  },
  tr: {
    page_title: "Translate Modal — Discord, WhatsApp ve Facebook için hafif çevirmen",
    skip: "İçeriğe geç",
    nav_steps: "Kullanım",
    nav_keys: "Kısayollar",
    nav_download: "İndir",
    header_cta: "İndir",
    eyebrow: "Windows 10/11 · v1.2.1",
    h1_a: "Kendi dilinde yaz.",
    h1_b: "Onun dilinde gitsin.",
    hero_lead: "Discord, WhatsApp ve Facebook'ta Enter'a bastığında mesajını çevirip gönderir. Okumak için seç veya F4'e bas.",
    cta_download: "Kurulumu İndir (Windows)",
    cta_how: "Nasıl çalışır",
    hero_hint: "Tek tıkla kurulum · Yönetici izni istemez · SmartScreen çıkarsa: Ek bilgi → Yine de çalıştır.",
    hero_meta: "Ücretsiz · Hesapsız · API anahtarsız · 69 MB",
    shot_caption: "Canlı çeviriyle gerçek Translate Modal 1.2.1 penceresi",
    alt_hero: "Türkçe gerçek Translate Modal 1.2.1 penceresi",
    alt_pill: "Çevir düğmesi",
    alt_bubble: "Gerçek çeviri balonu",
    alt_badge_on: "Yeşil köşe göstergesi açık",
    alt_badge_off: "Gri köşe göstergesi kapalı",

    proof_title: "Sohbet içinde gerçek görünüm",
    proof_sub: "Enter ile otomatik gönderme ve mesaj okuma balonunun nasıl çalıştığını yan yana gör.",
    tab_send: "Enter ile gönder",
    tab_read: "Mesaj oku",
    proof_channel: "genel-sohbet",
    send_press: "Enter'a bas ↵",
    send_reset: "Tekrar dene",
    send_tag: "otomatik çevrildi",
    send_placeholder: "Mesaj çevrilerek gönderildi — doğrudan karşı dilde gider.",
    corner_title: "Köşe göstergesi",
    corner_desc: "Etkin dili ve otomatik çevirinin açık olup olmadığını gösterir. İstediğin yere sürükle.",
    badge_on_label: "Otomatik açık",
    badge_off_label: "Kapalı / duraklatıldı",
    proof_note: "Örnek sohbet satırı üzerinde gerçek program bileşenleri.",

    steps_title: "Üç adım, teknik ayar yok",
    s1_t: "Kurulumu indir ve aç",
    s1_d: "Koyu temalı tek bir .exe yönetici izni istemeden kurulur ve kısayol oluşturur. Taşınabilir ZIP de aşağıda var.",
    s2_t: "İki dili seç",
    s2_d: "Kendi dilini (TR, PT, EN, ES) ve karşındakinin dilini seç. Burada dene kutusunda güvenle dene.",
    s3_t: "Doğrudan sohbette kullan",
    s3_d: "Yeşil anahtar açıkken Discord, WhatsApp veya Facebook'ta yaz ve Enter'a bas. Her sohbeti hatırlar.",

    det_title: "Bilgisayarın geri kalanına karışmaz",
    det_sub: "Basit araçlar klavye kancasını her yerde açık bırakır ve Win+V'yi doldurur. Burada ikisi de düzgün çözüldü.",
    d1_t: "Kancalar sadece sohbette",
    d1_d: "Klavye ve fare kancaları yalnızca etkin sohbet öndeyken kurulur. Oyun, banka veya şifre ekranlarında çalışmaz.",
    d2_t: "Temiz pano",
    d2_d: "Geçici metinler Win+V geçmişine ve buluta kaydedilmez. Kopyalı resimler ve dosyalar korunur.",
    d3_t: "Üç ücretsiz motor",
    d3_d: "Varsayılan Lara AI, yedek Google+ ve MyMemory. İsteğe bağlı kendi Groq, Gemini veya Ollama anahtarın Gelişmiş'te.",
    d4_t: "Saatin yanında hep hazır",
    d4_d: "Windows açılınca saatin yanında (^ oku) sessizce başlar, — ile küçülür, × ile gizlenir, Çark → Programı kapat ile kapanır.",

    keys_title: "Desteklenen uygulamalar ve kısayollar",
    keys_sub: "Kullandığın sohbet uygulamalarının üstünde çalışır; Gelişmiş ayarlarda özel uygulama ekleyebilirsin.",
    tag_custom: "+ özel uygulamalar",
    kbd_click: "Tıkla",
    kbd_right: "Sağ tık",
    kbd_drag: "Sürükle",
    k1: "Pencereyi aç veya gizle",
    k2: "Enter ile otomatik çeviriyi aç/kapat",
    k3: "Seçili metni çevir (sohbet öndeyken)",
    k4: "Fare altındaki mesajı çevir",
    k5: "Tepsiye gizle (çalışmaya devam eder)",
    k6: "Köşe simgesi: pencereyi açar",
    k7: "Köşe simgesi: otomatiği açar/kapatır",
    k8: "Köşe simgesi: istediğin yere taşır",

    limits_title: "Neleri yapmaz",
    l1: "Sadece Windows 10 ve 11 (64-bit) — Mac, Linux veya mobil sürüm yok.",
    l2: "Çeviri için internet gerekir (çevrimdışı model gömülü değil).",
    l3: "Görsel, ses veya video içindeki metni çevirmez — yalnızca metin mesajları.",
    l4: "Henüz ücretli dijital imza olmadığı için Windows SmartScreen uyarısı çıkabilir.",

    log_title: "Yenilikler",
    c1: "Koyu mavi temalı yeni Windows kurulumu (TR/PT/EN/ES), yönetici izni istemez, temiz kaldırılır ve otomatik başlatma seçilir.",
    c2: "Varsayılan olarak Windows açılınca saatin yanında başlar; kurulumda veya Ayarlar'da kapatanlara saygı duyar.",
    c3: "Gizlilik ve API notları Lara, Google ve MyMemory (isteğe bağlı Pollinations) için güncellendi; Chibi simge ipucu eklendi.",
    c4: "Klavye ve fare kancaları sadece etkin sohbet öndeyken aktif; geçici pano Win+V'ye girmez.",
    c5: "Görev çubuğunda görünen çerçevesiz pencere, Burada dene Kopyala düğmesi ve otomatik sürüm kontrolü aktif.",

    dl_title: "v1.2.1 İndir",
    dl_copy: "64-bit koyu temalı kurulum — .NET veya hesap gerekmez. Kurulumsuz istersen ZIP'i al (Belgeler'e taşı).",
    dl_btn: "Kurulumu İndir (69 MB)",
    dl_portable: "Taşınabilir ZIP (67 MB)",
    dl_discord: "Peta Discord",
    dl_notice: "Doğrudan indirme bağlantısı henüz eklenmedi. Şimdilik resmi kurulumu Peta'nın Discord sunucusundan al.",
    dl_meta: "TranslateModal-Setup-win-x64.exe · Windows 10/11 · 64-bit",
    dl_source_warn: "GitHub'da her zaman Releases ZIP'ini indir (Code → Download ZIP'e tıklama — içinde .exe yok).",

    trust_title: "Gizlilik ve SmartScreen",
    t1: "Çevrilen metin çevrimiçi hizmetlere (Lara, Google veya MyMemory) gider. Şifre veya banka bilgisi çevirme.",
    t2: "Dosya içinde kişisel API anahtarı yoktur. İsteğe bağlı anahtarlar sadece senin PC'nde kalır.",
    t3: "İmzasız sürüm: sadece resmi bağlantıdan aldıysan Ek bilgi → Yine de çalıştır de.",
    sha_heading: "Bütünlük doğrulaması (SHA-256)",
    cmd_label: "İndirilen dosyayı kontrol etmek için PowerShell komutu",
    copy: "Kopyala",
    copied: "Kopyalandı",
    copied_announce: "Panoya kopyalandı.",
    vt_label: "VirusTotal raporunu gör ↗",

    faq_title: "Sık sorulanlar",
    q1: "Ücretsiz mi? Hesap gerekiyor mu?",
    a1: "Evet, tamamen ücretsiz ve hesapsız. Groq, Gemini veya yerel Ollama anahtarları isteğe bağlıdır.",
    q2: "Oyunları veya anti-cheat'i etkiler mi?",
    a2: "Sohbetten çıktığın anda giriş kancaları otomatik kaldırılır; oyun oynarken aktif kalmaz.",
    q3: "× tuşu neden kapatmıyor?",
    a3: "Ekran kaplamadan çeviriye devam edebilmek için. Tamamen kapatmak için Çark → Programı kapat veya tepsi sağ tık → Çıkış.",
    q4: "Tek bir sohbette kapatabilir miyim?",
    a4: "Evet. Penceredeki Bu sohbette çevirme düğmesi o kanal için istisna kaydeder.",
    footer_source: "Kaynak kod (GitHub)",
    footer_contact: "İletişim"
  }
};

let currentLang = "pt";
let sendDemoSent = false;

function renderSendDemo() {
  const s = SEND_DEMO[currentLang] || SEND_DEMO.pt;
  document.getElementById("sendIncomingAuthor").textContent = s.author;
  document.getElementById("sendIncomingText").textContent = s.incoming;
  document.getElementById("sendYouAuthor").textContent = s.you;

  const sentRow = document.getElementById("sendSentRow");
  const barText = document.getElementById("sendBarText");
  const btn = document.getElementById("sendActionBtn");

  if (sendDemoSent) {
    sentRow.hidden = false;
    document.getElementById("sendOutText").textContent = s.sent;
    document.getElementById("sendOutTag").textContent = `${s.tag} · ${I18N[currentLang].send_tag}`;
    barText.textContent = I18N[currentLang].send_placeholder;
    barText.classList.add("is-muted");
    btn.textContent = I18N[currentLang].send_reset;
    btn.classList.add("reset");
  } else {
    sentRow.hidden = true;
    barText.textContent = s.typed;
    barText.classList.remove("is-muted");
    btn.textContent = I18N[currentLang].send_press;
    btn.classList.remove("reset");
  }
}

function applyLang(lang, persist = true) {
  if (!I18N[lang]) lang = "pt";
  currentLang = lang;
  const dict = I18N[lang];
  document.documentElement.lang = lang === "pt" ? "pt-BR" : lang === "es" ? "es-419" : lang === "tr" ? "tr-TR" : "en-US";
  if (dict.page_title) document.title = dict.page_title;

  document.querySelectorAll("[data-i18n]").forEach((el) => {
    const key = el.getAttribute("data-i18n");
    if (dict[key]) el.textContent = dict[key];
  });

  // Swap real 2x WPF renders to the selected language
  const heroImg = document.getElementById("heroShotImg");
  heroImg.src = `assets/app-hero-${lang}.webp`;
  heroImg.alt = dict.alt_hero;

  const stageBadge = document.getElementById("stageBadgeImg");
  stageBadge.src = `assets/badge-on-${lang}.webp`;
  stageBadge.alt = dict.alt_badge_on;

  const pillImg = document.getElementById("selPillImg");
  pillImg.src = `assets/sel-pill-${lang}.webp`;
  pillImg.alt = dict.alt_pill;

  const bubbleImg = document.getElementById("bubbleImg");
  bubbleImg.src = `assets/bubble-read-${lang}.webp`;
  bubbleImg.alt = dict.alt_bubble;

  const bOn = document.getElementById("badgeOnImg");
  bOn.src = `assets/badge-on-${lang}.webp`;
  bOn.alt = dict.alt_badge_on;

  const bOff = document.getElementById("badgeOffImg");
  bOff.src = `assets/badge-off-${lang}.webp`;
  bOff.alt = dict.alt_badge_off;

  const s = SEND_DEMO[lang];
  document.getElementById("readIncomingAuthor").textContent = s.author;
  document.getElementById("readIncomingText").textContent = s.incoming;

  document.querySelectorAll(".lang-switch button").forEach((b) => {
    b.setAttribute("aria-pressed", String(b.dataset.lang === lang));
  });

  sendDemoSent = false;
  renderSendDemo();

  if (persist) {
    try { localStorage.setItem("tm_lang", lang); } catch {}
  }
}

document.querySelectorAll(".lang-switch button").forEach((btn) => {
  btn.addEventListener("click", () => applyLang(btn.dataset.lang, true));
});

// URL ?lang=tr|en|es|pt takes precedence, then saved choice, then browser language
const urlLang = new URLSearchParams(window.location.search).get("lang")?.toLowerCase();
let savedLang = null;
try { savedLang = localStorage.getItem("tm_lang"); } catch {}
const navLang = (navigator.language || "pt").slice(0, 2).toLowerCase();
const initialLang = [urlLang, savedLang, navLang, "pt"].find((l) => l && I18N[l]);
applyLang(initialLang || "pt", false);

// Tabbed interactive showcase (#na-pratica)
document.querySelectorAll(".seg-tabs button").forEach((tab) => {
  tab.addEventListener("click", () => {
    const target = tab.dataset.tab;
    document.querySelectorAll(".seg-tabs button").forEach((t) => {
      t.setAttribute("aria-selected", String(t === tab));
    });
    document.getElementById("panelSend").hidden = target !== "send";
    document.getElementById("panelRead").hidden = target !== "read";
  });
});

document.getElementById("sendActionBtn").addEventListener("click", () => {
  sendDemoSent = !sendDemoSent;
  renderSendDemo();
});

// Header mini CTA appears once past hero
const headerCta = document.getElementById("headerCta");
const heroEl = document.querySelector(".hero");
if (headerCta && heroEl && "IntersectionObserver" in window) {
  new IntersectionObserver(([entry]) => {
    headerCta.classList.toggle("show", !entry.isIntersecting);
  }, { threshold: 0.12 }).observe(heroEl);
}

if (VIRUSTOTAL_URL) {
  const vt = document.getElementById("vtLink");
  vt.href = VIRUSTOTAL_URL;
  vt.hidden = false;
}

const liveRegion = document.getElementById("copyLive");
document.querySelectorAll(".copy-btn").forEach((btn) => {
  btn.addEventListener("click", async () => {
    try {
      await navigator.clipboard.writeText(btn.dataset.copy);
      btn.textContent = I18N[currentLang].copied;
      if (liveRegion) liveRegion.textContent = I18N[currentLang].copied_announce;
      setTimeout(() => { btn.textContent = I18N[currentLang].copy; }, 1400);
    } catch {}
  });
});

document.querySelectorAll("[data-dl]").forEach((el) => {
  el.addEventListener("click", (e) => {
    if (!DOWNLOAD_URL) {
      e.preventDefault();
      document.getElementById("dlNotice").hidden = false;
      document.getElementById("download").scrollIntoView({ behavior: "smooth" });
    } else {
      el.setAttribute("href", DOWNLOAD_URL);
    }
  });
});
