"""E6: scripts/ci-check-signature.ps1 contra arquivos sem assinatura, assinados e alterados depois de assinar. Só no Windows, que é quem confere."""
import os, pathlib, shutil, subprocess, sys, tempfile, unittest

SCRIPT = pathlib.Path(__file__).resolve().parent.parent / "scripts" / "ci-check-signature.ps1"
ASSINADO = pathlib.Path(os.environ.get("ProgramFiles", ""), "dotnet", "dotnet.exe")   # assinatura dentro do arquivo, da Microsoft


@unittest.skipUnless(sys.platform == "win32" and ASSINADO.is_file(), "a assinatura só se confere no Windows com o .NET instalado")
class Assinatura(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.pasta = pathlib.Path(tempfile.mkdtemp())
        cls.addClassCleanup(shutil.rmtree, cls.pasta, True)
        cls.bom, cls.alterado, cls.sem = (cls.pasta / nome for nome in ("bom.exe", "alterado.exe", "sem.exe"))
        shutil.copy(ASSINADO, cls.bom)
        dados = bytearray(ASSINADO.read_bytes())
        dados[len(dados) // 3] ^= 0xFF
        cls.alterado.write_bytes(dados)
        subprocess.run(["powershell", "-NoProfile", "-Command", f"Add-Type -TypeDefinition 'static class P {{ static void Main() {{ }} }}' "
                        f"-OutputType ConsoleApplication -OutputAssembly '{cls.sem}'"], check=True, capture_output=True, timeout=60)

    def conferir(self, *arquivos):
        lista = ",".join(f"'{a}'" for a in arquivos)
        r = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", f"& '{SCRIPT}' -Path {lista}"],
                           capture_output=True, encoding="utf-8", errors="replace", timeout=60)
        return r.returncode == 0, " ".join((r.stdout + r.stderr).split())

    def test_sem_assinatura_passa_e_lembra_das_notas(self):
        ok, texto = self.conferir(self.sem, self.sem)
        self.assertTrue(ok, texto)
        self.assertIn("no file is signed", texto)

    def test_tudo_assinado_passa(self):
        ok, texto = self.conferir(self.bom)
        self.assertTrue(ok, texto)
        self.assertIn("every file is signed", texto)

    def test_arquivo_alterado_depois_de_assinar_reprova(self):
        ok, texto = self.conferir(self.alterado)
        self.assertFalse(ok, texto)
        self.assertIn("refuses the signature of: alterado.exe", texto)

    def test_assinado_so_em_parte_reprova(self):
        ok, texto = self.conferir(self.bom, self.sem)
        self.assertFalse(ok, texto)
        self.assertIn("without a signature: sem.exe", texto)

    def test_arquivo_que_falta_reprova(self):
        self.assertFalse(self.conferir(self.sem, self.pasta / "nao-existe.exe")[0])


if __name__ == "__main__":
    unittest.main()
