# Notas de release / Release notes

Toda versão publicada (mesmo de testes) tem as notas em **`docs/releases/<tag>.md`**, escritas **em inglês e em
português (inglês primeiro, depois português)**, e **bem explicadas**: o que mudou, como atualizar, o que ainda não funciona e como conferir o arquivo.
O workflow `preview-release.yml` **não cria a release** se esse arquivo não existir ou não tiver as duas línguas;
o texto do arquivo vira a descrição da release no GitHub.

Every published version (even a preview) has its notes in **`docs/releases/<tag>.md`**, written **in English and in
Portuguese (English first, then Portuguese)**, and **well explained**: what changed, how to update, what still does not work, and how to check the
file. The `preview-release.yml` workflow **refuses to create the release** if that file is missing or lacks either
language; the file's text becomes the release description on GitHub.

Como escrever / How to write: copie `_modelo.md`, troque o nome pela tag (por exemplo `v0.1.0-preview.3.md`) e
preencha as duas partes (`## English` primeiro, depois `## Português`) com o mesmo conteúdo. Liste o que o usuário vai **ver ou notar**, não só nomes de PR.
Copy `_modelo.md`, rename it to the tag, and fill in both parts (`## English` first, then `## Português`) with the same content. List what the user will
**see or notice**, not just PR names.

Toda versão traz, nos dois idiomas, **Pré-requisitos / Requirements**, **Limites conhecidos / Known limits**,
**Aparelhos testados / Devices tested** e **Jogos testados / Games tested** (jogos só por categoria, nunca pelo nome).
Os textos fixos e as regras estão na skill `sh-notas-release`; nunca invente resultado de teste.

Every release carries, in both languages, **Requirements**, **Known limits**, **Devices tested** and **Games tested**
(games by category only, never by name). The fixed wording and rules live in the `sh-notas-release` skill; never make up
a test result.
