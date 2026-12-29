import os,sys,time,shutil,zipfile,threading,subprocess,urllib.request,webbrowser
from pathlib import Path,PurePosixPath
import tkinter as tk
from tkinter import ttk,filedialog,messagebox
NAME="NetPilot Next"
URL="https://codeload.github.com/bol-van/zapret-win-bundle/zip/refs/heads/master"
HOME=Path(os.environ.get("LOCALAPPDATA",str(Path.home())))/"NetPilotNext"/"zapret-win-bundle"
class App(tk.Tk):
 def __init__(self):
  super().__init__(); self.title(NAME); self.geometry("780x610"); self.minsize(700,560); self.configure(bg="#10141d")
  self.proc=None; self.busy=False; self.profile=tk.StringVar(); self.bundle=tk.StringVar(); self.status=tk.StringVar(value="Остановлено")
  s=ttk.Style(self); s.theme_use("clam"); s.configure(".",font=("Segoe UI",10)); s.configure("TFrame",background="#10141d"); s.configure("P.TFrame",background="#1a2130"); s.configure("TLabel",background="#10141d",foreground="#e9eef7"); s.configure("P.TLabel",background="#1a2130",foreground="#e9eef7"); s.configure("H.TLabel",background="#1a2130",foreground="white",font=("Segoe UI",12,"bold")); s.configure("Title.TLabel",font=("Segoe UI",24,"bold")); s.configure("TButton",padding=8); s.configure("Accent.TButton",background="#3678f6",foreground="white")
  root=ttk.Frame(self,padding=20); root.pack(fill="both",expand=True)
  ttk.Label(root,text="NETPILOT",style="Title.TLabel").pack(anchor="w"); ttk.Label(root,text="DPI bypass для Windows 11").pack(anchor="w",pady=(0,14))
  p=ttk.Frame(root,style="P.TFrame",padding=15); p.pack(fill="x")
  ttk.Label(p,text="1. Официальный движок Zapret2",style="H.TLabel").pack(anchor="w")
  ttk.Label(p,text="Загрузка оригинального Windows bundle напрямую с GitHub. NetPilot не меняет DNS, маршруты, firewall или реестр.",style="P.TLabel",wraplength=700).pack(anchor="w",pady=8)
  rr=ttk.Frame(p,style="P.TFrame"); rr.pack(fill="x"); ttk.Label(rr,textvariable=self.bundle,style="P.TLabel").pack(side="left",fill="x",expand=True); ttk.Button(rr,text="Загрузить / обновить",command=self.install).pack(side="right")
  ttk.Button(p,text="Исходный проект",command=lambda:webbrowser.open("https://github.com/bol-van/zapret-win-bundle")).pack(anchor="w",pady=(8,0))
  p2=ttk.Frame(root,style="P.TFrame",padding=15); p2.pack(fill="x",pady=12); ttk.Label(p2,text="2. Профиль обхода",style="H.TLabel").pack(anchor="w")
  ttk.Label(p2,text="После загрузки выберите preset2_example или другой профиль CMD/BAT. Профиль запускается в отдельном окне.",style="P.TLabel",wraplength=700).pack(anchor="w",pady=8)
  rr=ttk.Frame(p2,style="P.TFrame"); rr.pack(fill="x"); ttk.Entry(rr,textvariable=self.profile).pack(side="left",fill="x",expand=True); ttk.Button(rr,text="Обзор…",command=self.browse).pack(side="left",padx=8)
  rr=ttk.Frame(p2,style="P.TFrame"); rr.pack(anchor="w",pady=(8,0)); ttk.Button(rr,text="Найти профили",command=self.find).pack(side="left"); ttk.Button(rr,text="Запустить",style="Accent.TButton",command=self.start).pack(side="left",padx=8); ttk.Button(rr,text="Остановить",command=self.stop).pack(side="left")
  p3=ttk.Frame(root,style="P.TFrame",padding=15); p3.pack(fill="x"); ttk.Label(p3,text="3. VPN при IP-блокировках",style="H.TLabel").pack(anchor="w")
  ttk.Label(p3,text="AmneziaWG/WireGuard требует собственного рабочего конфигурационного файла и сервера. Бесплатный сервер приложение не предоставляет.",style="P.TLabel",wraplength=700).pack(anchor="w",pady=8)
  ttk.Button(p3,text="Официальный клиент AmneziaWG",command=lambda:webbrowser.open("https://github.com/amnezia-vpn/amneziawg-windows-client/releases")).pack(anchor="w")
  ttk.Label(root,text="Состояние:",).pack(anchor="w",pady=(12,0)); ttk.Label(root,textvariable=self.status).pack(anchor="w")
  self.bar=ttk.Progressbar(root,mode="indeterminate"); self.log=tk.Text(root,height=5,bg="#0b0f16",fg="#b9c7dc",relief="flat",font=("Consolas",9)); self.log.pack(fill="both",expand=True,pady=(8,0))
  self.refresh(); self.protocol("WM_DELETE_WINDOW",self.close); self.after(800,self.poll)
 def say(self,x): self.log.insert("end",f"[{time.strftime('%H:%M:%S')}] {x}\n"); self.log.see("end")
 def refresh(self): self.bundle.set("Пакет установлен" if HOME.exists() and any(HOME.rglob("winws2.exe")) else "Пакет не установлен")
 def install(self):
  if self.busy:return
  if HOME.exists() and not messagebox.askyesno(NAME,"Заменить установленный комплект?"):return
  self.busy=True; self.bar.pack(fill="x",pady=5); self.bar.start(12); self.status.set("Загрузка…"); threading.Thread(target=self.worker,daemon=True).start()
 def worker(self):
  tmp=HOME.parent/"bundle.zip"; stage=HOME.parent/"stage"
  try:
   HOME.parent.mkdir(parents=True,exist_ok=True)
   req=urllib.request.Request(URL,headers={"User-Agent":"NetPilotNext"})
   with urllib.request.urlopen(req,timeout=90) as r,open(tmp,"wb") as f: shutil.copyfileobj(r,f)
   if stage.exists():shutil.rmtree(stage)
   stage.mkdir()
   with zipfile.ZipFile(tmp) as z:
    for i in z.infolist():
     n=PurePosixPath(i.filename)
     if n.is_absolute() or ".." in n.parts:raise ValueError("Небезопасный путь в архиве")
     if len(n.parts)<2:continue
     dst=stage.joinpath(*n.parts[1:])
     if i.is_dir():dst.mkdir(parents=True,exist_ok=True)
     else:
      dst.parent.mkdir(parents=True,exist_ok=True)
      with z.open(i) as a,open(dst,"wb") as b:shutil.copyfileobj(a,b)
   if not any(stage.rglob("winws2.exe")):raise RuntimeError("winws2.exe не найден")
   if HOME.exists():shutil.rmtree(HOME)
   stage.rename(HOME); self.after(0,lambda:self.done(None))
  except Exception as e:self.after(0,lambda err=str(e):self.done(err))
  finally:tmp.unlink(missing_ok=True)
 def done(self,e):
  self.busy=False; self.bar.stop(); self.bar.pack_forget()
  if e:self.status.set("Ошибка"); self.say(e); messagebox.showerror(NAME,e)
  else:self.status.set("Пакет готов"); self.say("Bundle проверен: winws2.exe найден."); self.refresh(); self.find(True)
 def find(self,silent=False):
  fs=[p for p in HOME.rglob("*") if p.is_file() and p.suffix.lower() in (".cmd",".bat") and "preset" in p.name.lower()] if HOME.exists() else []
  if not fs:
   if not silent:messagebox.showinfo(NAME,"Профили не найдены. Загрузите bundle.")
   return
  fs.sort(key=lambda p:(0 if "preset2_example" in p.name.lower() else 1,p.name.lower())); self.profile.set(str(fs[0])); self.say(f"Найдено профилей: {len(fs)}; выбран {fs[0].name}")
  if not silent:messagebox.showinfo(NAME,f"Найдено: {len(fs)}\nВыбран: {fs[0].name}")
 def browse(self):
  f=filedialog.askopenfilename(filetypes=[("CMD/BAT","*.cmd *.bat")])
  if f:self.profile.set(f)
 def start(self):
  p=Path(self.profile.get().strip('"'))
  if not p.is_file() or p.suffix.lower() not in (".cmd",".bat"):messagebox.showwarning(NAME,"Выберите CMD/BAT профиль.");return
  if self.proc and self.proc.poll() is None:messagebox.showinfo(NAME,"Уже запущено.");return
  try:self.proc=subprocess.Popen(["cmd.exe","/c",str(p)],cwd=str(p.parent),creationflags=getattr(subprocess,"CREATE_NEW_CONSOLE",0)); self.status.set("Запущено"); self.say("Запущен "+p.name)
  except Exception as e:messagebox.showerror(NAME,str(e))
 def poll(self):
  if self.proc and self.proc.poll() is not None:self.say(f"Профиль завершился, код {self.proc.returncode}");self.proc=None;self.status.set("Остановлено")
  self.after(800,self.poll)
 def stop(self):
  if self.proc and self.proc.poll() is None:subprocess.run(["taskkill","/PID",str(self.proc.pid),"/T","/F"],capture_output=True);self.say("Остановлено")
  self.proc=None;self.status.set("Остановлено")
 def close(self):
  if self.proc and self.proc.poll() is None:
   if not messagebox.askyesno(NAME,"Остановить профиль и закрыть?"):return
   self.stop()
  self.destroy()
if __name__=="__main__":App().mainloop()
