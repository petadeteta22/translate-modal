# Translate Modal

Tradutor leve para Windows 10/11 (64-bit) que funciona por cima do **Discord**, **WhatsApp** e **Facebook / Messenger** — gratuito, sem conta e sem precisar de chave de API.

## Download (Windows 10/11, 64-bit)

> **Baixe o programa pronto por este link direto (com o `.exe` dentro):**  
> **[TranslateModal-win-x64.zip (v1.2.1)](https://github.com/petadeteta22/translate-modal/releases/latest/download/TranslateModal-win-x64.zip)**  
> Site: https://translate.legendclient.com.br · Todas as versões: https://github.com/petadeteta22/translate-modal/releases/latest
>
> **NÃO clique no botão verde `<> Code → Download ZIP`!** Ele baixa apenas o código-fonte (`translate-modal-main`), **sem** `TranslateModal.exe`.

- **PT-BR:** Baixe `TranslateModal-win-x64.zip` → botão direito → **Extrair tudo** → abra **`TranslateModal.exe`** (se extensões estiverem ocultas, aparece só como `TranslateModal` com o ícone Chibi; SmartScreen: **Mais informações** → **Executar assim mesmo**).
- **EN:** Download `TranslateModal-win-x64.zip` → right-click → **Extract all** → open **`TranslateModal.exe`** (may show as `TranslateModal` with the Chibi icon; do **not** use `Code → Download ZIP`; SmartScreen: **More info** → **Run anyway**).
- **ES:** Descarga `TranslateModal-win-x64.zip` → clic derecho → **Extraer todo** → abre **`TranslateModal.exe`** (puede aparecer como `TranslateModal` con el icono Chibi; no uses `Code → Download ZIP`; SmartScreen: **Más información** → **Ejecutar de todas formas**).
- **TR:** `TranslateModal-win-x64.zip` dosyasını indir → sağ tık → **Tümünü ayıkla** → **`TranslateModal.exe`** dosyasını aç (uzantılar gizliyse Chibi simgeli `TranslateModal` olarak görünür; `Code → Download ZIP` **indirme**, onda `.exe` yok; SmartScreen çıkarsa: **Ek bilgi** → **Yine de çalıştır**).

## O que ele faz
- **Escrever:** com a chave verde ligada, escreva no seu idioma no chat e aperte `Enter` — a mensagem sai traduzida.
- **Ler:** selecione qualquer mensagem com o mouse e clique em **Traduzir** (ou aperte `F4`).
- **Idiomas da interface:** Português (`PT-BR`), English (`EN`), Español (`ES`) e Türkçe (`TR`), além de tradução para 14 idiomas.
- **Caixa "Teste aqui":** teste traduções dentro do próprio app sem enviar nada a ninguém.
- **Ganchos só dentro do chat:** `WH_KEYBOARD_LL` e `WH_MOUSE_LL` são instalados apenas enquanto um chat habilitado está em foco (desativados em jogos, banco e telas de senha).
- **Área de transferência limpa:** textos temporários são marcados para não entrar no histórico `Win+V` nem na nuvem do Windows, preservando imagens e arquivos copiados.
- **Widget desde o boot:** por padrão inicia junto com o Windows silenciosamente na bandeja (`--background`), mostrando o selo no canto só quando um chat está aberto (pode desligar em *Engrenagem → Abrir junto com o Windows*).
- **3 motores gratuitos em cadeia:** `Lara AI` → `Google+` → `MyMemory` (com suporte opcional a chave própria do Groq, Gemini ou Ollama local em *Opções avançadas*).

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
