# Gerenciador de Arquivos Automatizado

> Aplicação Windows Forms (.NET 8) para gerenciamento hierárquico de pastas e documentos com estrutura baseada em XML.

---

## ✨ Funcionalidades

- **Árvore hierárquica** de pastas e subpastas com *Lazy Loading*
- **Gerenciamento de arquivos** via XML — cria, renomeia, exclui pastas e documentos sem mover arquivos físicos
- **Novo Projeto** — inicializa uma estrutura do zero a partir de um nome e pasta base
- **Escanear Diretório** — lê uma pasta existente no disco e gera o XML automaticamente
- **Sincronizar com Disco** — compara o XML com o estado real do sistema de arquivos e atualiza sem perder metadados
- **Pesquisa avançada** — localiza arquivos por nome, código ou conteúdo textual (txt, md, csv, xml, py, json…)
- **Interface nativa Windows** com tema escuro e menu de contexto personalizado
- **Executável portátil** — nenhuma instalação necessária além do .NET Runtime

---

## 🖥️ Pré-requisitos

| Componente | Versão mínima |
|---|---|
| Windows | 10 / 11 (x64) |
| [.NET Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) | 8.0 |

> O executável gerado (`GerenciadorArquivos.exe`) é **framework-dependent** — o .NET 8 deve estar instalado na máquina.

---

## 🚀 Como usar

### Opção 1 — Executável portátil (recomendado)

1. Baixe o arquivo `GerenciadorArquivos.exe` da seção [Releases](../../releases).
2. Coloque-o na **raiz da pasta** que deseja gerenciar (junto com o arquivo `.xml` do projeto, se já existir).
3. Execute `GerenciadorArquivos.exe`.

### Opção 2 — Compilar a partir do código-fonte

```bash
# Clonar o repositório
git clone https://github.com/SEU_USUARIO/GerenciadorArquivos.git
cd GerenciadorArquivos

# Compilar
dotnet build

# Publicar executável portátil (single-file, framework-dependent)
dotnet publish -c Release -r win-x64 --no-self-contained
```

O executável será gerado em `bin\Release\net8.0-windows\win-x64\publish\`.

---

## 📂 Estrutura do projeto

```
GerenciadorArquivos/
├── Models/          # Modelos de dados (FolderFileAttachment, SearchResult)
├── Services/        # XmlManager (CRUD no XML) e SearchEngine (pesquisa)
├── UI/              # Forms e Dialogs (MainForm, FolderDialogsForm, etc.)
├── Utils/           # AppConstants, AppUtils, AppTheme
└── Program.cs       # Ponto de entrada
```

---

## 📄 Licença

Distribuído sob a licença **MIT**. Consulte o arquivo [LICENSE](LICENSE) para mais detalhes.
