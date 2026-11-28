# PSP Runtime Performance V0.40 — pacote de código-fonte

Este pacote reúne melhorias experimentais de desempenho para o runtime aberto
psp-recomp e um componente reutilizável de instalação para criar um atalho no
Windows. Não é um jogo independente nem um instalador pronto.

## O que foi verificado

- Aplicação do patch sobre a revisão original indicada no README.
- Equivalência de 16.777.216 combinações sintéticas de mistura de cores.
- Testes do componente de atalho em pastas temporárias no Windows.
- Preservação de atalhos existentes com outro destino.
- Criação de um único atalho para o executável principal, sem parâmetros extras.

## O que ainda não foi validado

- Transição pelo menu original para o jogo bônus após desbloqueio normal.
- Instalação limpa e reproduzível feita a partir dos arquivos originais do jogador.
- Compatibilidade integral, áudio contínuo e integração ao RecompLauncher.

Não há desbloqueio automático nem atalho separado para o jogo bônus.
A versão local V0.39, os arquivos originais e os saves não foram substituídos.
Nenhum jogo, ISO, recurso gráfico, áudio original, save ou executável está
incluído neste ZIP. Consulte README.md, VALIDATION.md, RELEASE-CHECKLIST.md,
CREDITS.md e LICENSE para detalhes.
## Assistente de instalação reutilizável

Acrescentamos o código do assistente com dois campos: ISO original e destino.
Ele valida o formato básico da ISO, usa uma pasta temporária, preserva uma
instalação anterior e cria o atalho principal somente após concluir.
Os testes com arquivos sintéticos passaram.

O componente que prepara uma instalação real somente a partir da ISO ainda
não está implementado. Portanto, este ZIP contém código-fonte e testes,
não um instalador executável do remaster nem uma release para RecompLauncher.
## Primeira etapa da preparação da ISO

A inspeção encontrou um ELF MIPS sem criptografia na mídia original local.
O leitor genérico em preparation/ prepara essa entrada a partir de uma ISO
compatível, sem modificar a imagem e sem distribuir recursos de jogos.
Os testes sintéticos passaram. Isso ainda não produz um remaster jogável:
faltam as etapas de compilação, recursos autorizados e a integração final.
## Verificação da mídia original

O verificador compara tamanho e SHA-1 ou SHA-256 de uma mídia original com
metadados confiáveis e informa o progresso sem modificar o arquivo. Os testes
sintéticos e a verificação da mídia original local passaram. Ainda não é uma
preparação completa, um instalador público ou uma release RecompLauncher.

## Adaptador de preparacao
A conexao entre o assistente e um preparador externo foi implementada e
testada com arquivos sinteticos. Falha, tempo limite e ausencia do executavel
principal impedem a conclusao da instalacao. O preparador real, a transicao
ao jogo bonus e a instalacao publica ainda nao foram validados.
