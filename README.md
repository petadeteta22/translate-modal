# Translate Modal

Tradutor leve para Windows 10/11 (64-bit) que funciona por cima do **Discord**, **WhatsApp** e **Facebook / Messenger** — gratuito, sem conta e sem precisar de chave de API.

## Download (Windows 10/11, 64-bit)

> **1. Instalador recomendado (1 clique, tema escuro, sem precisar extrair ZIP):**  
> **[TranslateModal-Setup-win-x64.exe (v1.2.1)](https://github.com/petadeteta22/translate-modal/releases/latest/download/TranslateModal-Setup-win-x64.exe)**
>
> **2. Versão portátil (ZIP — alternativa para quem não quer instalador):**  
> **[TranslateModal-win-x64.zip (v1.2.1)](https://github.com/petadeteta22/translate-modal/releases/latest/download/TranslateModal-win-x64.zip)**
>
> Site: https://translate.legendclient.com.br · Todas as versões: https://github.com/petadeteta22/translate-modal/releases/latest
>
> **NÃO clique no botão verde `<> Code → Download ZIP`!** Ele baixa apenas o código-fonte (`translate-modal-main`), **sem** `.exe`.

- **PT-BR:** Baixe **`TranslateModal-Setup-win-x64.exe`** e abra (se aparecer SmartScreen: **Mais informações** → **Executar assim mesmo**). Se preferir o ZIP portátil: extraia tudo e mova a pasta para Documentos antes de abrir **`TranslateModal.exe`** (pode aparecer só como `TranslateModal` com ícone Chibi).
- **EN:** Download **`TranslateModal-Setup-win-x64.exe`** and run it (SmartScreen: **More info** → **Run anyway**). Portable ZIP option: extract all and move the folder to Documents before opening **`TranslateModal.exe`** (may show as `TranslateModal` with the Chibi icon). Do **not** use `Code → Download ZIP`.
- **ES:** Descarga **`TranslateModal-Setup-win-x64.exe`** y ábrelo (SmartScreen: **Más información** → **Ejecutar de todas formas**). Opción ZIP portátil: extrae todo y mueve la carpeta a Documentos antes de abrir **`TranslateModal.exe`** (puede verse como `TranslateModal` con el icono Chibi). No uses `Code → Download ZIP`.
- **TR:** **`TranslateModal-Setup-win-x64.exe`** dosyasını indir ve çalıştır (SmartScreen çıkarsa: **Ek bilgi** → **Yine de çalıştır**). Taşınabilir ZIP: tümünü ayıkla ve klasörü Belgeler'e taşıyıp **`TranslateModal.exe`** dosyasını aç (uzantı gizliyse Chibi simgeli `TranslateModal` olarak görünür). `Code → Download ZIP` **indirme**, onda `.exe` yok.

## O que ele faz
- **Escrever:** com a chave verde ligada, escreva no seu idioma no chat e aperte `Enter` — a mensagem sai traduzida.
- **Ler:** selecione qualquer mensagem com o mouse e clique em **Traduzir** (ou aperte `F4` / `Alt + Clique`).
- **Idiomas da interface:** Português (`PT-BR`), English (`EN`), Español (`ES`) e Türkçe (`TR`), além de tradução para 14 idiomas (15 variantes regionais).
- **Caixa "Teste aqui":** teste traduções dentro do próprio app sem enviar nada a ninguém.
- **Ganchos só dentro do chat:** `WH_KEYBOARD_LL` e `WH_MOUSE_LL` são instalados apenas enquanto um chat habilitado está em foco (desativados em jogos, banco e telas de senha).
- **Área de transferência limpa:** textos temporários são marcados para não entrar no histórico `Win+V` nem na nuvem do Windows, preservando imagens e arquivos copiados.
- **Sempre pronto perto do relógio:** por padrão inicia junto com o Windows de forma silenciosa perto do relógio (setinha `^`), mostrando o selo no canto só quando um chat está aberto (pode desligar no instalador, na 1ª abertura ou em *Engrenagem → Abrir junto com o Windows*).
- **3 motores gratuitos em cadeia:** `Lara AI` → `Google+` → `MyMemory` (com suporte opcional a Pollinations AI ou chave própria do Groq, Gemini ou Ollama local em *Opções avançadas*).

## Atalhos
| Atalho | Ação |
| --- | --- |
| `Alt + T` | Abre / esconde a janela |
| `Alt + Shift + T` | Liga / desliga traduzir ao apertar Enter |
| `F4` | Traduz o texto selecionado (só com chat em foco) |
| `Alt + Clique` | Traduz a mensagem sob o mouse |
| `Esc` / `×` | Esconde na bandeja (continua funcionando) |

## Privacidade & SmartScreen
- O texto traduzido é enviado para serviços de tradução online (Lara, Google ou MyMemory). **Não traduza senhas nem dados pessoais/bancários.**
- Nenhuma chave de API pessoal é embutida no executável.
- Como o executável ainda não possui assinatura digital paga, o Windows pode exibir o aviso azul do SmartScreen (`Mais informações` → `Executar assim mesmo`). Confira o SHA-256 em cada release.

## Como compilar (.NET 10 SDK)
```powershell
dotnet publish PetaTranslator.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:EnableCompressionInSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none `
  -p:DebugSymbols=false `
  -o dist
```

## Licença
MIT — © 2026 Peta Legend
