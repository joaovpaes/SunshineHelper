# Modelos de issue (para o João copiar para `.github/ISSUE_TEMPLATE/`)

Nada em `.github/` foi criado: estes são os textos. Em inglês, para quem vem de fora.

## Test report

```markdown
---
name: Test report
about: Tell us how a test version worked (or didn't) on your setup
labels: test-report
---

**Device** (model and OS):
**Client** (Moonlight app and version):
**Network** (Wi-Fi 5 GHz / cable; router if relevant):
**Host PC** (GPU, monitor and refresh rate; Sunshine version):
**Test version** (e.g. v0.1.0-preview.24):

**What you did** (steps):

**Result** (worked / partly / failed) and what you saw:

**Did you have to go to the PC to fix something afterwards?** (yes / no; what)

**Diagnostic package** (attach if something failed):
```

## Good first issue

```markdown
---
name: Good first issue
about: A small, well-scoped task for a first contribution
labels: good first issue
---

**What** (one sentence):
**Where** (files or folders):
**Done when** (how we know it works; tests expected):
**Not in this task** (to keep the PR small):
**Hints** (links to ADRs, ROADMAP IDs):
```
