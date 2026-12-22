"""Mostra um roteiro de teste manual em tela cheia no tablet e guarda no PC o que o João marcou.

    python tools/roteiro_tablet.py e23-prova-da-cortina            (docs/testes/e23-prova-da-cortina.md)
    python tools/roteiro_tablet.py <roteiro> --zerar               começa de novo (o andamento antigo vira .anterior)
    python tools/roteiro_tablet.py <roteiro> --resultado           só diz o que já foi marcado

Fica rodando até o João tocar em Terminar (ou --parado minutos sem toque) e então imprime o resultado; rodar de novo
continua de onde parou. O tablet vem pelo cabo (adb): a página é servida só neste PC e chega lá por "adb reverse". Se a
página sair da tela cheia ou da frente, o vigia a traz de volta; se o tablet dormir, o tablet_adb.ps1 o acorda.

O que o roteiro pode ter no cabeçalho, além do que a skill sh-roteiro-teste pede:
    - Voltas: JR1, JR2 x 10 (passos 1 a 4)        repete esses passos para cada um; os outros passos, uma vez só no fim
    - O que pode falhar: a barra | outra janela   os botões de "Falhou"
O trecho "No log: ..." no fim de um passo é para o Claude: não vai para a tela.
"""
import argparse
import datetime
import glob
import hashlib
import html
import http.server
import json
import os
import re
import secrets
import shutil
import subprocess
import sys
import threading
import time

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PASTA = os.path.join(os.environ.get("LOCALAPPDATA", ""), "SunshineHelper")
ESTILO = os.path.join(RAIZ, ".claude", "skills", "sunrise-ds", "tokens", "tokens.css")
PORTA = 8917   # a do tablet; no PC é uma livre qualquer
MOTIVOS = ["Não aconteceu o esperado", "Apareceu algo a mais", "Demorou demais", "Outra coisa"]
UMA_VEZ = "Uma vez só"
VOLTA_MINIMA = 20   # segundos: abrir e fechar um jogo leva mais que isso


# ---- O roteiro (docs/testes/<id>.md) -----------------------------------------------------------------------------------
def html_de(texto):
    """Só negrito, código e o texto dos links: o resto do Markdown não aparece nos roteiros."""
    t = html.escape(texto, quote=False)
    t = re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", t)
    t = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", t)
    return re.sub(r"`([^`]+)`", r"<code>\1</code>", t)


def ler_roteiro(texto):
    linhas = texto.replace("\r\n", "\n").split("\n")
    titulo = next((x[2:].strip() for x in linhas if x.startswith("# ")), "Roteiro")
    blocos = []   # [tipo, número do passo, texto]
    for linha in linhas:
        passo = re.match(r"(\d+)\. \[[ xX]\] (.*)", linha)
        campo = re.match(r"- ([^:]+): ?(.*)", linha)
        if linha.startswith("#") or not linha.strip():
            blocos.append(["fim", 0, ""])
        elif passo:
            blocos.append(["passo", int(passo[1]), passo[2]])
        elif campo and not any(b[0] in ("texto", "passo") for b in blocos):
            blocos.append(["campo", 0, linha[2:]])
        elif blocos and blocos[-1][0] != "fim":
            blocos[-1][2] += " " + linha.strip()
        else:
            blocos.append(["texto", 0, linha.strip()])
    campos = dict(b[2].split(":", 1) for b in blocos if b[0] == "campo")
    passos = [{"n": n, "html": html_de(re.sub(r"\s*No log:.*", "", t))} for tipo, n, t in blocos if tipo == "passo"]
    if not passos:
        raise ValueError('o roteiro não tem passo ("1. [ ] ...")')
    primeiro = next(i for i, b in enumerate(blocos) if b[0] == "passo")
    r = {
        "titulo": titulo,
        "passos": passos,
        "antes": [html_de(b[2]) for b in blocos[:primeiro] if b[0] == "texto"],
        "depois": [html_de(b[2]) for b in blocos[primeiro:] if b[0] == "texto"],
        "motivos": [m.strip() for m in campos.get("O que pode falhar", "").split("|") if m.strip()] or MOTIVOS,
        "itens": itens_de(passos, campos.get("Voltas", "").strip()),
    }
    r["versao"] = hashlib.sha256(json.dumps(r, sort_keys=True).encode()).hexdigest()[:12]
    return r


def itens_de(passos, voltas):
    """O que se marca, na ordem: uma volta (vários passos) ou, sem "Voltas:", cada passo."""
    numeros = [p["n"] for p in passos]
    if not voltas:
        return [{"bloco": f"Passo {n}", "volta": 1, "de": 1, "passos": [n]} for n in numeros]
    m = re.fullmatch(r"(.+?) x (\d+) \(passos (\d+) a (\d+)\)", voltas)
    if not m:
        raise ValueError('"Voltas:" se escreve assim: JR1, JR2 x 10 (passos 1 a 4)')
    de, da_volta = int(m[2]), [n for n in numeros if int(m[3]) <= n <= int(m[4])]
    itens = [{"bloco": nome.strip(), "volta": v, "de": de, "passos": da_volta}
             for nome in m[1].split(",") for v in range(1, de + 1)]
    soltos = [n for n in numeros if n not in da_volta]
    return itens + [{"bloco": UMA_VEZ, "volta": i, "de": len(soltos), "passos": [n]} for i, n in enumerate(soltos, 1)]


# ---- O andamento -------------------------------------------------------------------------------------------------------
def estado_novo(r):
    return {"versao": r["versao"], "bloco": r["itens"][0]["bloco"], "eventos": []}


def atual(r, e):
    """O item da vez: o primeiro que falta no jogo escolhido; acabou esse jogo, o primeiro que falta em qualquer um."""
    feitos = {x["item"] for x in e["eventos"]}
    faltam = [i for i in range(len(r["itens"])) if i not in feitos]
    return next((i for i in faltam if r["itens"][i]["bloco"] == e["bloco"]), faltam[0] if faltam else None)


def aplicar(r, e, acao, hora):
    """Aplica um toque. False: não valia (toque dobrado, pedido estranho)."""
    tipo, i = acao.get("acao"), atual(r, e)
    if tipo == "desfazer" and e["eventos"]:
        e["bloco"] = r["itens"][e["eventos"].pop()["item"]]["bloco"]
        return True
    if tipo == "bloco" and any(x["bloco"] == acao.get("bloco") for x in r["itens"]):
        e["bloco"] = acao["bloco"]
        return True
    if tipo not in ("ok", "falha") or i is None or acao.get("item") != i:
        return False
    evento = {"item": i, "resultado": tipo, "hora": hora}
    if tipo == "falha":
        if acao.get("passo") not in r["itens"][i]["passos"] or acao.get("motivo") not in r["motivos"]:
            return False
        evento.update(passo=acao["passo"], motivo=acao["motivo"])
    e["eventos"].append(evento)
    e["bloco"] = r["itens"][i]["bloco"]
    return True


def resultado(r, e):
    por_item, partes = {x["item"]: x for x in e["eventos"]}, []
    for bloco in dict.fromkeys(x["bloco"] for x in r["itens"]):
        feitos = [(r["itens"][i], por_item[i]) for i in sorted(por_item) if r["itens"][i]["bloco"] == bloco]
        falhas = [f"volta {i['volta']}, passo {x['passo']}: {x['motivo']}" for i, x in feitos if x["resultado"] == "falha"]
        texto = f"{len(feitos) - len(falhas)} ok" if feitos else "não feito"
        partes.append(f"{bloco}: {texto}" + (f", {len(falhas)} falhou ({'; '.join(falhas)})" if falhas else ""))
    return "; ".join(partes)


def relato(r, e):
    """O resultado para quem registra. Volta marcada logo depois da outra foi só um toque para avançar: não é prova."""
    horas = [datetime.datetime.fromisoformat(x["hora"]) for x in e["eventos"]]
    seguidas = sum(1 for x, antes, hora in zip(e["eventos"][1:], horas, horas[1:])
                   if x["resultado"] == "ok" and r["itens"][x["item"]]["bloco"] != UMA_VEZ and r["itens"][x["item"]]["de"] > 1
                   and (hora - antes).total_seconds() < VOLTA_MINIMA)
    aviso = f"\nATENÇÃO: {seguidas} voltas marcadas em menos de {VOLTA_MINIMA} s: conte no app.log as que aconteceram"
    return resultado(r, e) + (aviso if seguidas else "")


def guardar(arquivo, e):
    os.makedirs(os.path.dirname(arquivo), exist_ok=True)
    with open(arquivo + ".novo", "w", encoding="utf-8") as f:
        json.dump(e, f, ensure_ascii=False, indent=1)
    os.replace(arquivo + ".novo", arquivo)


def carregar(arquivo, r, zerar=False):
    """O andamento guardado; se o roteiro mudou, começa de novo e o antigo fica ao lado, como .anterior."""
    try:
        with open(arquivo, encoding="utf-8") as f:
            e = json.load(f)
    except (OSError, ValueError):
        return estado_novo(r)
    if e.get("versao") == r["versao"] and not zerar:
        return e
    os.replace(arquivo, arquivo + ".anterior")
    return estado_novo(r)


# ---- A página ----------------------------------------------------------------------------------------------------------
class Sessao:
    def __init__(self, roteiro, arquivo, nomes=None, zerar=False):
        self.roteiro, self.arquivo, self.nomes = roteiro, arquivo, nomes or {}
        self.estado = carregar(arquivo, roteiro, zerar)
        self.segredo = secrets.token_urlsafe(12)   # outra página aberta no PC ou no tablet não marca nada
        self.fim, self.trava = threading.Event(), threading.Lock()
        self.sinal, self.toque = None, time.monotonic()   # último aviso da página; último toque do João
        self.visivel = self.cheia = False

    def tela(self):
        r = self.roteiro
        return {**r, "nomes": self.nomes, "eventos": self.estado["eventos"], "atual": atual(r, self.estado),
                "resultado": resultado(r, self.estado), "fim": self.fim.is_set()}

    def receber(self, caminho, dados):
        with self.trava:
            if caminho == "vivo":
                self.sinal = time.monotonic()
                self.visivel, self.cheia = bool(dados.get("visivel")), bool(dados.get("cheia"))
                return {"fim": self.fim.is_set()}
            self.toque = time.monotonic()
            if dados.get("acao") == "terminar":
                self.fim.set()
            elif aplicar(self.roteiro, self.estado, dados, datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S")):
                guardar(self.arquivo, self.estado)
            return self.tela()


def criar_servidor(sessao):
    class Pedido(http.server.BaseHTTPRequestHandler):
        def responder(self, corpo, tipo, codigo=200):
            self.send_response(codigo)
            self.send_header("Content-Type", tipo + "; charset=utf-8")
            self.send_header("Content-Length", str(len(corpo)))
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            self.wfile.write(corpo)

        def caminho(self):
            partes = self.path.split("?")[0].split("/", 2)
            return partes[2] if len(partes) == 3 and secrets.compare_digest(partes[1].encode(), sessao.segredo.encode()) else None

        def do_GET(self):
            arquivos = {"": (os.path.join(RAIZ, "tools", "roteiro_tablet.html"), "text/html"), "tokens.css": (ESTILO, "text/css")}
            caminho = self.caminho()
            if caminho in arquivos:
                with open(arquivos[caminho][0], "rb") as f:
                    return self.responder(f.read(), arquivos[caminho][1])
            if caminho == "tela":
                return self.responder(json.dumps(sessao.tela()).encode(), "application/json")
            self.responder(b"", "text/plain", 404)

        def do_POST(self):
            caminho, tamanho = self.caminho(), int(self.headers.get("Content-Length") or 0)
            if caminho not in ("acao", "vivo") or tamanho > 4096:
                return self.responder(b"", "text/plain", 404)
            try:
                dados = json.loads(self.rfile.read(tamanho))
            except ValueError:
                dados = None
            if not isinstance(dados, dict):
                return self.responder(b"", "text/plain", 400)
            self.responder(json.dumps(sessao.receber(caminho, dados)).encode(), "application/json")

        def log_message(self, *_):
            pass

    return http.server.ThreadingHTTPServer(("127.0.0.1", 0), Pedido)


# ---- O tablet ----------------------------------------------------------------------------------------------------------
def o_que_fazer(sem_sinal, visivel, cheia, desde_abrir):
    """Para o roteiro continuar em tela cheia: None, "abrir" (saiu da frente ou sumiu) ou "tocar" (saiu da tela cheia)."""
    if desde_abrir < 12:   # ainda carregando
        return None
    if sem_sinal > 10 or not visivel:
        return "abrir"
    return None if cheia else "tocar"


class Tablet:
    def __init__(self, serial=None):
        locais = [shutil.which("adb"), os.path.expandvars(r"%LOCALAPPDATA%\Android\Sdk\platform-tools\adb.exe")]
        locais += glob.glob(os.path.expandvars(r"%LOCALAPPDATA%\Microsoft\WinGet\Packages\Google.PlatformTools*\platform-tools\adb.exe"))
        self.adb = next((x for x in locais if x and os.path.exists(x)), None)
        if not self.adb:
            raise RuntimeError("não achei o adb neste PC (winget install Google.PlatformTools)")
        self.serial = serial
        prontos = [x.split("\t")[0] for x in self.rodar("devices").splitlines()[1:] if x.endswith("\tdevice")]
        if serial not in prontos and len(prontos) != 1:
            raise RuntimeError("o tablet não está no cabo (ou há mais de um aparelho: use --serial)")
        self.serial = serial or prontos[0]

    def rodar(self, *args):
        alvo = ["-s", self.serial] if self.serial else []
        p = subprocess.run([self.adb, *alvo, *args], capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=20,
                           creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
        if p.returncode:
            raise RuntimeError(f"adb {args[0]} falhou")   # sem a saída: pode ter o número do aparelho
        return p.stdout.replace("\r\n", "\n")

    def acordar(self):
        estado = self.rodar("shell", "dumpsys power | grep mWakefulness=; dumpsys window | grep isKeyguardShowing")
        if "Awake" in estado and "isKeyguardShowing=true" not in estado:
            return
        script = os.path.join(RAIZ, "tools", "tablet_adb.ps1")
        p = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, "unlock", "-Serial", self.serial],
                           capture_output=True, timeout=60, creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
        if p.returncode:
            raise RuntimeError("não consegui desbloquear o tablet")

    def abrir(self, porta_pc, segredo):
        self.acordar()
        self.rodar("reverse", f"tcp:{PORTA}", f"tcp:{porta_pc}")
        # O nome do aplicativo faz o Chrome reaproveitar a mesma aba.
        self.rodar("shell", f"am start -a android.intent.action.VIEW -d 'http://localhost:{PORTA}/{segredo}/' "
                            "-e com.android.browser.application_id sunshinehelper com.android.chrome")

    def tocar_no_meio(self):
        """O navegador só dá a tela cheia depois de um toque; fora dela, a página inteira é um botão para isso."""
        m = re.search(r"cur=(\d+)x(\d+)", self.rodar("shell", "dumpsys window displays"))
        if m:
            self.rodar("shell", f"input tap {int(m[1]) // 2} {int(m[2]) // 2}")

    def largar(self):
        self.rodar("shell", "input keyevent KEYCODE_HOME")
        self.rodar("reverse", "--remove", f"tcp:{PORTA}")


def vigiar(sessao, tablet, porta, parado_min):
    """Até Terminar. Devolve por que acabou."""
    aberto, avisou = -99.0, False
    while not sessao.fim.wait(2):
        agora = time.monotonic()
        if agora - sessao.toque > parado_min * 60:
            return f"{parado_min} min sem toque"
        with sessao.trava:
            fazer = o_que_fazer(agora - (sessao.sinal or -99), sessao.visivel, sessao.cheia, agora - aberto)
        try:
            if fazer == "abrir":
                tablet.abrir(porta, sessao.segredo)
                aberto = time.monotonic()
            elif fazer == "tocar":
                tablet.tocar_no_meio()
            avisou = False
        except (RuntimeError, OSError, subprocess.TimeoutExpired) as e:   # cabo fora: tenta de novo sozinho
            if not avisou:
                print(f"tablet: {e}; tento de novo", flush=True)
            avisou = True
    return "o João terminou"


def nomes_de(mapa):
    """{JR1: nome do jogo ("nomes", opcional) ou, na falta dele, o do programa ("jogos")}."""
    nomes = {}
    for programa, jr in mapa.get("jogos", {}).items():
        nomes.setdefault(jr, re.sub(r"\.exe$", "", programa, flags=re.I))
    return {**nomes, **mapa.get("nomes", {})}


def nomes_locais():
    """Do matriz-local.json deste PC, só para a tela do tablet: nome de jogo nunca vai para o repositório."""
    try:
        with open(os.path.join(PASTA, "matriz-local.json"), encoding="utf-8-sig") as f:
            return nomes_de(json.load(f))
    except (OSError, ValueError):
        return {}


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    p = argparse.ArgumentParser(description="Roteiro de teste manual em tela cheia no tablet.")
    p.add_argument("roteiro", help="nome em docs/testes (sem .md) ou caminho")
    p.add_argument("--zerar", action="store_true", help="começa de novo")
    p.add_argument("--resultado", action="store_true", help="só mostra o que já foi marcado")
    p.add_argument("--parado", type=int, default=60, help="minutos sem toque até largar o tablet")
    p.add_argument("--serial", help="aparelho, se houver mais de um no cabo")
    a = p.parse_args()
    caminho = a.roteiro if os.path.exists(a.roteiro) else os.path.join(RAIZ, "docs", "testes", a.roteiro.removesuffix(".md") + ".md")
    ident = os.path.basename(caminho).removesuffix(".md")
    try:
        with open(caminho, encoding="utf-8") as f:
            roteiro = ler_roteiro(f.read())
        arquivo = os.path.join(PASTA, "roteiros", ident + ".json")
        if a.resultado:
            print(relato(roteiro, carregar(arquivo, roteiro)))
            return 0
        tablet = Tablet(a.serial)
        sessao = Sessao(roteiro, arquivo, nomes_locais(), a.zerar)
        servidor = criar_servidor(sessao)
        threading.Thread(target=servidor.serve_forever, daemon=True).start()
        print(f"roteiro no tablet: {ident} · {len(roteiro['itens'])} itens · guardado em %LOCALAPPDATA%\\SunshineHelper\\roteiros", flush=True)
        try:
            motivo = vigiar(sessao, tablet, servidor.server_address[1], a.parado)
            sessao.fim.set()
            time.sleep(2)   # a página mostra a despedida
        finally:
            tablet.largar()
            servidor.shutdown()
        print(f"acabou: {motivo}\n{relato(roteiro, sessao.estado)}")
        return 0
    except (OSError, ValueError, RuntimeError, subprocess.TimeoutExpired) as e:
        print(f"erro: {e}")
        return 1


if __name__ == "__main__":
    sys.exit(main())
