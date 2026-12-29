import os
import re
import sys
import time
import shutil
import zipfile
import threading
import subprocess
import urllib.request
import webbrowser
import socket
import ssl
from pathlib import Path, PurePosixPath
import tkinter as tk
from tkinter import ttk, filedialog, messagebox

NAME = "NetPilot"
VERSION = "1.2.31"
URL = "https://codeload.github.com/bol-van/zapret-win-bundle/zip/refs/heads/master"
ROOT = Path(os.environ.get("LOCALAPPDATA", str(Path.home()))) / "NetPilot"
HOME = ROOT / "zapret"
CONFIGS = ROOT / "amnezia-configs"
CHECKS = [
    ("ChatGPT", "chatgpt.com", 443),
    ("Telegram", "t.me", 443),
    ("X", "x.com", 443),
    ("Discord", "discord.com", 443),
    ("Claude", "claude.ai", 443),
]

class App(tk.Tk):
    def __init__(self):
        super().__init__()
        self.title(f"{NAME} {VERSION}")
        self.geometry("920x700")
        self.minsize(820, 620)
        self.configure(bg="#0b1020")
        self.proc = None
        self.busy = False
        self.auto_busy = False
        self.profile = tk.StringVar()
        self.bundle = tk.StringVar()
        self.status = tk.StringVar(value="Остановлено")
        self.strategy = tk.StringVar(value="Автовыбор не выполнялся")
        self.config_status = tk.StringVar(value="Конфигурация AmneziaWG не добавлена")
        self._style()
        self._build()
        self.refresh()
        self.protocol("WM_DELETE_WINDOW", self.close)
        self.after(700, self.poll)

    def _style(self):
        s = ttk.Style(self)
        s.theme_use("clam")
        s.configure(".", font=("Segoe UI", 10))
        s.configure("TFrame", background="#0b1020")
        s.configure("Card.TFrame", background="#141d31")
        s.configure("TLabel", background="#0b1020", foreground="#dce6f7")
        s.configure("Muted.TLabel", background="#141d31", foreground="#93a4c1")
        s.configure("Card.TLabel", background="#141d31", foreground="#e8efff")
        s.configure("Head.TLabel", background="#141d31", foreground="#ffffff", font=("Segoe UI", 12, "bold"))
        s.configure("Title.TLabel", background="#0b1020", foreground="#ffffff", font=("Segoe UI", 25, "bold"))
        s.configure("Sub.TLabel", background="#0b1020", foreground="#9aabc8", font=("Segoe UI", 10))
        s.configure("TButton", padding=(12, 9), background="#263653", foreground="#eaf1ff", borderwidth=0)
        s.map("TButton", background=[("active", "#34496c"), ("disabled", "#1a263b")])
        s.configure("Accent.TButton", background="#3978f6", foreground="#ffffff", font=("Segoe UI", 10, "bold"))
        s.map("Accent.TButton", background=[("active", "#5590ff")])
        s.configure("Stop.TButton", background="#442638", foreground="#ffdce7")
        s.configure("TEntry", fieldbackground="#0e1728", foreground="#ffffff", insertcolor="#ffffff", padding=8)
        s.configure("Horizontal.TProgressbar", troughcolor="#0e1728", background="#3978f6", bordercolor="#0e1728")

    def _card(self, parent, title, subtitle=None):
        f = ttk.Frame(parent, style="Card.TFrame", padding=16)
        f.pack(fill="x", pady=(0, 12))
        ttk.Label(f, text=title, style="Head.TLabel").pack(anchor="w")
        if subtitle:
            ttk.Label(f, text=subtitle, style="Muted.TLabel", wraplength=800).pack(anchor="w", pady=(5, 10))
        return f

    def _build(self):
        outer = ttk.Frame(self, padding=(22, 18))
        outer.pack(fill="both", expand=True)
        top = ttk.Frame(outer)
        top.pack(fill="x", pady=(0, 16))
        ttk.Label(top, text="NETPILOT", style="Title.TLabel").pack(side="left")
        ttk.Label(top, text=f"  {VERSION}  •  Windows", style="Sub.TLabel").pack(side="left", padx=12, pady=(12, 0))
        ttk.Label(outer, text="Единый центр управления обходом блокировок", style="Sub.TLabel").pack(anchor="w", pady=(0, 16))

        c = self._card(outer, "01  Движок обхода", "Официальный Zapret2 запускается в фоне: отдельное консольное окно не появляется.")
        row = ttk.Frame(c, style="Card.TFrame"); row.pack(fill="x")
        ttk.Label(row, textvariable=self.bundle, style="Muted.TLabel").pack(side="left", fill="x", expand=True)
        ttk.Button(row, text="Установить / обновить", command=self.install).pack(side="right")

        c = self._card(outer, "02  Автоматический подбор стратегии", "NetPilot по очереди проверит доступные профили и оставит запущенным тот, который дал лучший результат.")
        row = ttk.Frame(c, style="Card.TFrame"); row.pack(fill="x")
        ttk.Label(row, textvariable=self.strategy, style="Muted.TLabel").pack(side="left", fill="x", expand=True)
        ttk.Button(row, text="Подобрать автоматически", style="Accent.TButton", command=self.auto_select).pack(side="right")
        row = ttk.Frame(c, style="Card.TFrame"); row.pack(fill="x", pady=(10, 0))
        ttk.Entry(row, textvariable=self.profile).pack(side="left", fill="x", expand=True)
        ttk.Button(row, text="Обзор", command=self.browse).pack(side="left", padx=(8, 0))
        row = ttk.Frame(c, style="Card.TFrame"); row.pack(anchor="w", pady=(10, 0))
        ttk.Button(row, text="Найти профили", command=self.find).pack(side="left")
        ttk.Button(row, text="Запустить", style="Accent.TButton", command=self.start).pack(side="left", padx=8)
        ttk.Button(row, text="Остановить", style="Stop.TButton", command=self.stop).pack(side="left")

        c = self._card(outer, "03  AmneziaWG", "Импортируйте свой рабочий конфиг. NetPilot проверит формат, сохранит резервную копию предыдущего файла и подготовит замену.")
        ttk.Label(c, textvariable=self.config_status, style="Muted.TLabel").pack(anchor="w", pady=(0, 8))
        row = ttk.Frame(c, style="Card.TFrame"); row.pack(fill="x")
        ttk.Button(row, text="Импортировать / заменить конфиг", command=self.import_config).pack(side="left")
        ttk.Button(row, text="Открыть папку конфигов", command=self.open_configs).pack(side="left", padx=8)
        ttk.Button(row, text="Клиент AmneziaWG", command=lambda: webbrowser.open("https://github.com/amnezia-vpn/amneziawg-windows-client/releases")).pack(side="right")

        bottom = ttk.Frame(outer); bottom.pack(fill="both", expand=True)
        status = ttk.Frame(bottom, style="Card.TFrame", padding=12); status.pack(fill="x", pady=(0, 10))
        ttk.Label(status, text="СОСТОЯНИЕ", style="Muted.TLabel").pack(side="left")
        ttk.Label(status, textvariable=self.status, style="Head.TLabel").pack(side="left", padx=12)
        self.bar = ttk.Progressbar(bottom, mode="indeterminate")
        self.log = tk.Text(bottom, height=7, bg="#080d18", fg="#b9c9e5", insertbackground="white", relief="flat", padx=10, pady=8, font=("Consolas", 9))
        self.log.pack(fill="both", expand=True)

    def say(self, value):
        self.log.insert("end", f"[{time.strftime('%H:%M:%S')}] {value}\n")
        self.log.see("end")

    def refresh(self):
        found = HOME.exists() and any(HOME.rglob("winws2.exe"))
        self.bundle.set("Движок установлен и найден" if found else "Движок ещё не установлен")
        configs = sorted(CONFIGS.glob("*.conf")) if CONFIGS.exists() else []
        self.config_status.set(f"Сохранено конфигураций: {len(configs)}" if configs else "Конфигурация AmneziaWG не добавлена")

    def install(self):
        if self.busy: return
        if HOME.exists() and not messagebox.askyesno(NAME, "Скачать свежий комплект Zapret и заменить текущий?"): return
        self.busy = True
        self.bar.pack(fill="x", pady=(0, 8)); self.bar.start(12)
        self.status.set("Загрузка движка…")
        threading.Thread(target=self._download_bundle, daemon=True).start()

    def _download_bundle(self):
        tmp, stage = ROOT / "bundle.zip", ROOT / "stage"
        try:
            ROOT.mkdir(parents=True, exist_ok=True)
            req = urllib.request.Request(URL, headers={"User-Agent": "NetPilot"})
            with urllib.request.urlopen(req, timeout=120) as r, open(tmp, "wb") as f: shutil.copyfileobj(r, f)
            if stage.exists(): shutil.rmtree(stage)
            stage.mkdir()
            with zipfile.ZipFile(tmp) as z:
                for item in z.infolist():
                    name = PurePosixPath(item.filename)
                    if name.is_absolute() or ".." in name.parts: raise ValueError("В архиве обнаружен небезопасный путь")
                    if len(name.parts) < 2: continue
                    dest = stage.joinpath(*name.parts[1:])
                    if item.is_dir(): dest.mkdir(parents=True, exist_ok=True)
                    else:
                        dest.parent.mkdir(parents=True, exist_ok=True)
                        with z.open(item) as src, open(dest, "wb") as out: shutil.copyfileobj(src, out)
            if not any(stage.rglob("winws2.exe")): raise RuntimeError("В архиве не найден winws2.exe")
            if HOME.exists(): shutil.rmtree(HOME)
            stage.rename(HOME)
            self.after(0, lambda: self._done(None))
        except Exception as exc: self.after(0, lambda e=str(exc): self._done(e))
        finally: tmp.unlink(missing_ok=True)

    def _done(self, error):
        self.busy = False; self.bar.stop(); self.bar.pack_forget()
        if error:
            self.status.set("Ошибка установки"); self.say(error); messagebox.showerror(NAME, error)
        else:
            self.status.set("Движок готов"); self.say("Zapret bundle проверен: winws2.exe найден."); self.refresh(); self.find(True)

    def candidates(self):
        if not HOME.exists(): return []
        items = [p for p in HOME.rglob("*") if p.is_file() and p.suffix.lower() in (".cmd", ".bat") and "preset" in p.name.lower()]
        items.sort(key=lambda p: (0 if "preset2" in p.name.lower() else 1, p.name.lower()))
        return items

    def find(self, silent=False):
        items = self.candidates()
        if not items:
            if not silent: messagebox.showinfo(NAME, "Профили не найдены. Сначала установите движок.")
            return
        self.profile.set(str(items[0]))
        self.say(f"Найдено профилей: {len(items)}; выбран {items[0].name}")
        if not silent: messagebox.showinfo(NAME, f"Найдено профилей: {len(items)}\nВыбран: {items[0].name}")

    def browse(self):
        value = filedialog.askopenfilename(filetypes=[("Профили CMD/BAT", "*.cmd *.bat")])
        if value: self.profile.set(value)

    def _spawn(self, path):
        startup = subprocess.STARTUPINFO()
        startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
        startup.wShowWindow = 0
        flags = getattr(subprocess, "CREATE_NO_WINDOW", 0) | getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0)
        return subprocess.Popen(["cmd.exe", "/d", "/c", str(path)], cwd=str(path.parent),
                                startupinfo=startup, creationflags=flags,
                                stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

    def start(self):
        path = Path(self.profile.get().strip('"'))
        if not path.is_file() or path.suffix.lower() not in (".cmd", ".bat"):
            messagebox.showwarning(NAME, "Выберите корректный CMD/BAT профиль."); return
        if self.proc and self.proc.poll() is None:
            messagebox.showinfo(NAME, "Профиль уже запущен."); return
        try:
            self.proc = self._spawn(path)
            self.status.set("Zapret работает в фоне")
            self.strategy.set(f"Выбран профиль: {path.name}")
            self.say("Запущен в скрытом режиме: " + path.name)
        except Exception as exc: messagebox.showerror(NAME, str(exc))

    def stop_process(self):
        if self.proc and self.proc.poll() is None:
            subprocess.run(["taskkill", "/PID", str(self.proc.pid), "/T", "/F"], capture_output=True, creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
        self.proc = None

    def _score(self):
        # A TCP connect alone cannot detect TLS/SNI DPI blocking. Complete a TLS
        # handshake and issue a small HTTPS request to each service.
        score = 0
        for label, host, port in CHECKS:
            try:
                request = urllib.request.Request("https://" + host + "/", headers={"User-Agent": "NetPilot-health-check"})
                with urllib.request.urlopen(request, timeout=4.0) as response:
                    if 200 <= response.status < 500: score += 1
            except urllib.error.HTTPError:
                # HTTP errors still prove DNS + TCP + TLS worked.
                score += 1
            except (OSError, ssl.SSLError, TimeoutError, ValueError):
                pass
        return score

    def auto_select(self):
        if self.auto_busy or self.busy: return
        choices = self.candidates()
        if not choices:
            messagebox.showinfo(NAME, "Сначала установите движок Zapret.")
            return
        if self.proc and self.proc.poll() is None: self.stop_process()
        self.auto_busy = True
        self.bar.pack(fill="x", pady=(0, 8)); self.bar.start(12)
        self.status.set("Проверка стратегий…")
        threading.Thread(target=self._auto_worker, args=(choices[:8],), daemon=True).start()

    def _auto_worker(self, choices):
        best = None; best_score = -1; results = []
        for candidate in choices:
            try:
                proc = self._spawn(candidate)
                time.sleep(3.0)
                if proc.poll() is not None:
                    results.append((candidate.name, -1)); continue
                score = self._score()
                results.append((candidate.name, score))
                if score > best_score:
                    if best: self._kill(best)
                    best, best_score = proc, score
                else: self._kill(proc)
                if score == len(CHECKS): break
            except Exception:
                results.append((candidate.name, -1))
        if best and best_score > 0:
            self.proc = best
            chosen = next((name for name, score in results if score == best_score), "profile")
            self.after(0, lambda: self._auto_done(chosen, best_score, results))
        else:
            if best: self._kill(best)
            self.after(0, lambda: self._auto_done(None, best_score, results))

    def _kill(self, proc):
        if proc and proc.poll() is None:
            subprocess.run(["taskkill", "/PID", str(proc.pid), "/T", "/F"], capture_output=True, creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))

    def _auto_done(self, chosen, score, results):
        self.auto_busy = False; self.bar.stop(); self.bar.pack_forget()
        for name, value in results: self.say(f"Проверка {name}: {value}/{len(CHECKS)}")
        if chosen:
            self.strategy.set(f"{chosen} — доступно сервисов: {score}/{len(CHECKS)}")
            self.status.set("Лучшая найденная стратегия запущена")
            match = next((p for p in self.candidates() if p.name == chosen), None)
            if match: self.profile.set(str(match))
            self.say("Автоподбор завершён. Оставлена стратегия " + chosen)
        else:
            self.strategy.set("Рабочая стратегия не найдена")
            self.status.set("Не удалось подтвердить доступность")
            self.say("Ни один профиль не улучшил проверку доступности. Проверьте сеть или используйте VPN.")

    def import_config(self):
        source = filedialog.askopenfilename(filetypes=[("AmneziaWG / WireGuard config", "*.conf"), ("Все файлы", "*.*")])
        if not source: return
        try:
            data = Path(source).read_text(encoding="utf-8-sig")
            if "[Interface]" not in data or "[Peer]" not in data:
                raise ValueError("В файле не найдены обязательные секции [Interface] и [Peer].")
            if not re.search(r"(?m)^\s*PrivateKey\s*=", data) or not re.search(r"(?m)^\s*PublicKey\s*=", data):
                raise ValueError("Не найдены PrivateKey или PublicKey. Это не похоже на конфиг WireGuard/AmneziaWG.")
            CONFIGS.mkdir(parents=True, exist_ok=True)
            target = CONFIGS / "active.conf"
            if target.exists():
                backup = CONFIGS / f"active.backup-{time.strftime('%Y%m%d-%H%M%S')}.conf"
                shutil.copy2(target, backup)
            temp = CONFIGS / "active.conf.tmp"
            temp.write_text(data, encoding="utf-8")
            temp.replace(target)
            self.refresh()
            self.say("Конфигурация проверена и сохранена; предыдущая версия оставлена в резервной копии.")
            messagebox.showinfo(NAME, "Конфигурация сохранена в папке NetPilot.\nОткройте её в клиенте AmneziaWG через импорт туннеля.")
            self.open_configs()
        except Exception as exc: messagebox.showerror(NAME, str(exc))

    def open_configs(self):
        CONFIGS.mkdir(parents=True, exist_ok=True)
        os.startfile(str(CONFIGS))

    def poll(self):
        if self.proc and self.proc.poll() is not None:
            self.say(f"Профиль завершился, код {self.proc.returncode}")
            self.proc = None; self.status.set("Остановлено")
        self.after(900, self.poll)

    def stop(self):
        self.stop_process()
        self.status.set("Остановлено")
        self.say("Zapret остановлен.")

    def close(self):
        if self.proc and self.proc.poll() is None:
            if not messagebox.askyesno(NAME, "Остановить Zapret и закрыть NetPilot?"): return
            self.stop()
        self.destroy()

if __name__ == "__main__":
    App().mainloop()
