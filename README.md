# Translate Modal

Tradutor leve para Windows 10/11 (64-bit) que funciona por cima do **Discord**, **WhatsApp** e **Facebook / Messenger** — gratuito, sem conta e sem precisar de chave de API.

**Site & download:** https://translate.legendclient.com.br  
**Releases:** https://github.com/petadeteta22/translate-modal/releases/latest

## O que ele faz
- **Escrever:** com a chave verde ligada, escreva no seu idioma no chat e aperte `Enter` — a mensagem sai traduzida.
- **Ler:** selecione qualquer mensagem com o mouse e clique em **Traduzir** (ou aperte `F4`).
- **Idiomas da interface:** Português (`PT-BR`), English (`EN`), Español (`ES`) e Türkçe (`TR`), além de tradução para 14 idiomas.
- **Caixa "Teste aqui":** teste traduções dentro do próprio app sem enviar nada a ninguém.
- **Ganchos só dentro do chat:** `WH_KEYBOARD_LL` e `WH_MOUSE_LL` são instalados apenas enquanto um chat habilitado está em foco (desativados em jogos, banco e telas de senha).
- **Área de transferência limpa:** textos temporários são marcados para não entrar no histórico `Win+V` nem na nuvem do Windows, preservando imagens e arquivos copiados.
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
