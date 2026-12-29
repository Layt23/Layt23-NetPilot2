import subprocess
import tkinter as tk
from tkinter import ttk, filedialog, messagebox
from pathlib import Path
import webbrowser

class App(tk.Tk):
    def __init__(self):
        super().__init__()
        self.title("NetPilot Next")
        self.geometry("720x490")
        self.minsize(650, 440)
        self.configure(bg="#10141d")
        self.proc = None
        self.path = tk.StringVar()
        self.status = tk.StringVar(value="Остановлено")
        style = ttk.Style(self)
        style.theme_use("clam")
        style.configure(".", font=("Segoe UI", 10))
        style.configure("TFrame", background="#10141d")
        style.configure("Panel.TFrame", background="#1a2130")
        style.configure("TLabel", background="#10141d", foreground="#e9eef7")
        style.configure("Panel.TLabel", background="#1a2130", foreground="#e9eef7")
        style.configure("Title.TLabel", font=("Segoe UI", 22, "bold"))
        style.configure("TButton", padding=9)
        style.configure("Accent.TButton", background="#3678f6", foreground="white")
        outer = ttk.Frame(self, padding=22); outer.pack(fill="both", expand=True)
        ttk.Label(outer, text="NETPILOT", style="Title.TLabel").pack(anchor="w")
        ttk.Label(outer, text="DPI bypass + optional VPN tunnel").pack(anchor="w", pady=(2,18))
        p = ttk.Frame(outer, style="Panel.TFrame", padding=18); p.pack(fill="x")
        ttk.Label(p, text="1. Zapret2 — обход DPI", style="Panel.TLabel").pack(anchor="w")
        ttk.Label(p, text="Выберите доверенный BAT-профиль из официального пакета Zapret2. Системные DNS, маршруты и firewall автоматически не меняются.", style="Panel.TLabel", wraplength=650).pack(anchor="w", pady=10)
        r = ttk.Frame(p, style="Panel.TFrame"); r.pack(fill="x")
        ttk.Entry(r, textvariable=self.path).pack(side="left", fill="x", expand=True)
        ttk.Button(r, text="Обзор…", command=self.browse).pack(side="left", padx=8)
        r2 = ttk.Frame(p, style="Panel.TFrame"); r2.pack(anchor="w", pady=(12,0))
        ttk.Button(r2, text="Запустить профиль", style="Accent.TButton", command=self.start).pack(side="left")
        ttk.Button(r2, text="Остановить", command=self.stop).pack(side="left", padx=8)
        p2 = ttk.Frame(outer, style="Panel.TFrame", padding=18); p2.pack(fill="x", pady=14)
        ttk.Label(p2, text="2. AmneziaWG / WireGuard — VPN-туннель", style="Panel.TLabel").pack(anchor="w")
        ttk.Label(p2, text="Нужен собственный рабочий .conf. Импортируйте его в официальный клиент. Приложение не предоставляет VPN-сервер.", style="Panel.TLabel", wraplength=650).pack(anchor="w", pady=10)
        ttk.Button(p2, text="Открыть AmneziaWG", command=lambda: webbrowser.open("https://github.com/amnezia-vpn/amneziawg-windows-client/releases")).pack(anchor="w")
        ttk.Label(outer, text="Состояние:").pack(anchor="w")
        ttk.Label(outer, textvariable=self.status).pack(anchor="w")
        ttk.Label(outer, text="Важно: DPI-обход не заменяет VPN при IP-блокировках. Для UDP/голосового Discord может понадобиться туннель.", wraplength=660).pack(anchor="w", pady=12)
        self.protocol("WM_DELETE_WINDOW", self.close)

    def browse(self):
        f = filedialog.askopenfilename(filetypes=[("Windows batch", "*.bat")])
        if f: self.path.set(f)

    def start(self):
        p = Path(self.path.get().strip('"'))
        if not p.is_file() or p.suffix.lower() != ".bat":
            messagebox.showwarning("NetPilot", "Выберите существующий BAT-профиль Zapret2."); return
        if self.proc and self.proc.poll() is None:
            messagebox.showinfo("NetPilot", "Профиль уже запущен."); return
        try:
            self.proc = subprocess.Popen(["cmd.exe", "/c", str(p)], cwd=str(p.parent), creationflags=getattr(subprocess, "CREATE_NEW_CONSOLE", 0))
            self.status.set("Запущено")
        except Exception as e:
            messagebox.showerror("NetPilot", str(e))

    def stop(self):
        if self.proc and self.proc.poll() is None:
            subprocess.run(["taskkill", "/PID", str(self.proc.pid), "/T", "/F"], capture_output=True)
        self.proc = None
        self.status.set("Остановлено")

    def close(self):
        if self.proc and self.proc.poll() is None:
            if not messagebox.askyesno("NetPilot", "Профиль запущен. Закрыть окно, не останавливая его?"): return
        self.destroy()

if __name__ == "__main__":
    App().mainloop()
