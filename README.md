# RelatorioArquivos

[![Testes](https://github.com/bryansouza2010123-lgtm/RelatorioArquivos/actions/workflows/testes.yml/badge.svg)](https://github.com/bryansouza2010123-lgtm/RelatorioArquivos/actions/workflows/testes.yml)

Programa de console em C# (.NET) que analisa uma pasta do computador e gera relatórios sobre os arquivos que ela contém.

Ele faz dois tipos de relatório:

- **Lista de arquivos:** nomes, tamanhos, datas, espaço ocupado por tipo e os 10 maiores arquivos. Gera uma página HTML (com cartões, tabelas e barras) e um CSV que abre no Excel.
- **Conteúdo dos documentos:** lê o texto de dentro dos arquivos e monta uma página HTML pronta para apresentar, com resumo executivo, principais temas e uma prévia de cada documento.

## Funcionalidades

- Analisa só a pasta escolhida ou também todas as subpastas.
- Filtra por tipo de arquivo (por exemplo, só PDF e Word).
- Lê o conteúdo de:

  | Tipo | O que é extraído |
  |---|---|
  | `.txt`, `.md` | Texto (UTF-8 e também a codificação antiga do Windows) |
  | `.csv` | Tabela com prévia das primeiras linhas |
  | `.pdf` | Texto de todas as páginas |
  | `.docx` (Word) | Texto de todos os parágrafos |
  | `.xlsx` (Excel) | Todas as abas, com datas e números no padrão brasileiro |

- O relatório HTML traz:
  - cartões com os números principais (documentos, palavras, tempo de leitura);
  - um resumo executivo;
  - os temas mais citados, em barras;
  - um cartão por documento;
  - um anexo com o texto completo.

  Ele se ajusta a telas pequenas e pode ser impresso ou salvo em PDF com **Ctrl+P**.
- O menu se repete depois de cada relatório, lembra a última pasta usada e sai com `0`.
- Arquivos que não puderem ser lidos (corrompidos, protegidos) são listados no relatório, sem interromper o programa.

## Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download) ou mais recente.
- Windows, macOS ou Linux.

## Como usar

1. Baixe o projeto:

   ```
   git clone https://github.com/bryansouza2010123-lgtm/RelatorioArquivos.git
   cd RelatorioArquivos
   ```

2. Rode o programa. No primeiro uso, o .NET baixa a biblioteca de PDF automaticamente:

   ```
   dotnet run
   ```

3. Escolha o relatório no menu e responda as perguntas:

   ```
   ========== RelatorioArquivos ==========
     1 - Lista de arquivos (nomes, tamanhos, tipos)
     2 - Conteúdo dos documentos (lê .txt, .md, .csv, .pdf, .docx, .xlsx e gera HTML)
     0 - Sair
   Escolha: 2
   Caminho da pasta (Enter para usar C:\Users\voce\Documents): C:\Relatorios\Dezembro
   Incluir subpastas? (s/n): s
   Filtrar por tipo? Digite as extensões (ex.: pdf, docx) ou Enter para todos: pdf, xlsx
   ```

   No filtro, vários formatos funcionam: `pdf, docx`, `.PDF;.docx` ou `pdf docx`.

## Gerar o executável (.exe)

Para usar o programa com dois cliques, sem `dotnet run`, gere o executável:

```
dotnet publish RelatorioArquivos.csproj -p:PublishProfile=Executavel
```

Ele é criado em `bin\Executavel\RelatorioArquivos.exe`. É um arquivo único, com cerca de 38 MB, que já leva o .NET dentro. Por isso funciona em qualquer Windows 64 bits, mesmo sem o .NET instalado. Basta copiar o `.exe` para onde quiser.

A configuração fica em `Properties/PublishProfiles/Executavel.pubxml`.

> Ao abrir um `.exe` recebido de outra pessoa, o Windows pode mostrar o aviso "O Windows protegeu o computador" (SmartScreen). Isso acontece porque o programa não tem assinatura digital. Clique em **Mais informações** e depois em **Executar assim mesmo**.

## Onde ficam os relatórios

Os relatórios são salvos **dentro da pasta analisada**:

| Relatório | Arquivo gerado |
|---|---|
| Lista de arquivos | `relatorio_AAAAMMDD_HHMMSS.html` e `relatorio_AAAAMMDD_HHMMSS.csv` |
| Conteúdo dos documentos | `relatorio_conteudo_AAAAMMDD_HHMMSS.html` |

Esses arquivos são ignorados automaticamente nas próximas análises, para que um relatório não apareça dentro do outro.

## Estrutura do projeto

| Arquivo | Responsabilidade |
|---|---|
| `Program.cs` | Menu principal e perguntas ao usuário |
| `RelatorioLista.cs` | Relatório de lista de arquivos (tela, HTML e CSV) |
| `RelatorioConteudo.cs` | Análise do texto (palavras, temas, destaques) e geração do HTML |
| `LeitorDeConteudo.cs` | Extração de texto de cada tipo de arquivo |
| `FiltroDeTipos.cs` | Interpretação e aplicação do filtro por tipo |
| `HtmlComum.cs` | Visual (CSS), cabeçalho e rodapé compartilhados pelos dois relatórios HTML |
| `Testes/` | Projeto de testes automáticos (xUnit) |

`.docx` e `.xlsx` são lidos sem biblioteca extra. Os dois formatos são arquivos `.zip` com XML dentro, e o programa abre o zip e lê o XML diretamente.

### Dependências

- [PdfPig](https://github.com/UglyToad/PdfPig): leitura de texto de PDFs.

## Testes automáticos

O projeto tem testes automáticos com [xUnit](https://xunit.net/), na pasta `Testes/`. Para rodar todos:

```
dotnet test Testes
```

Os testes cobrem:

- o filtro por tipo;
- o reconhecimento dos relatórios gerados;
- a análise de texto (palavras, temas e destaques);
- a formatação de tamanhos;
- a leitura de texto UTF-8 e ANSI, Word, PDF (inclusive corrompido) e Excel, incluindo células vazias, datas e o sistema de datas de 1904;
- a formatação no padrão brasileiro mesmo quando o Windows está em outro idioma.

Cada teste cria os próprios arquivos numa pasta temporária e apaga tudo ao final.

Os testes também rodam sozinhos no GitHub Actions a cada `git push`, no Windows e no Linux (configuração em `.github/workflows/testes.yml`). O selo no topo desta página mostra o resultado da última execução.

## Limitações conhecidas

- **PDFs escaneados** (imagens de páginas) não têm texto para extrair e aparecem vazios.
- **Formatos antigos** `.doc` e `.xls` não são lidos.
- **Os "temas"** são as palavras mais frequentes de cada documento, não uma interpretação do assunto.
- **No CSV**, vírgulas ou ponto e vírgula dentro de aspas não são tratados.
