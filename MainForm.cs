using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text;
namespace NetPilot;
internal sealed class MainForm:Form
{
    private readonly Button start=new(){Text="Начать диагностику",AutoSize=true};
    private readonly Button stop=new(){Text="Остановить",AutoSize=true,Enabled=false};
    private readonly Button export=new(){Text="Экспорт отчёта",AutoSize=true};
    private readonly Label status=new(){Text="Ожидание запуска",AutoSize=true};
    private readonly DataGridView grid=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
    private readonly System.Windows.Forms.Timer timer=new(){Interval=1000};
    private readonly ConcurrentDictionary<string,Flow> flows=new();
    private CancellationTokenSource? cts;
    private IntPtr handle=IntPtr.Zero;
    internal MainForm()
    {
        Text="NetPilot 1.0.0 — диагностика игровых соединений";Width=1100;Height=650;MinimumSize=new(850,450);
        var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(10)};
        bar.Controls.AddRange([start,stop,export,status]);
        foreach(var c in new[]{"Процесс","PID","Протокол","Локальный endpoint","Удалённый endpoint","Направление","Пакеты","Байт","Последняя активность"})grid.Columns.Add(c,c);
        Controls.Add(grid);Controls.Add(bar);
        start.Click+=async(_,_)=>await StartCapture();stop.Click+=(_,_)=>StopCapture();export.Click+=(_,_)=>Export();
        timer.Tick+=(_,_)=>RefreshRows();timer.Start();FormClosing+=(_,_)=>StopCapture();
    }
    private async Task StartCapture()
    {
        if(!OperatingSystem.IsWindows())return;
        cts=new CancellationTokenSource();var token=cts.Token;start.Enabled=false;stop.Enabled=true;status.Text="Открываю WinDivert…";
        _=Task.Run(()=>Capture(token),token);
        await Task.Delay(250);
        if(!token.IsCancellationRequested)status.Text="Пассивный захват запущен";
    }
    private void Capture(CancellationToken token)
    {
        IntPtr h=WinDivertNative.WinDivertOpen("tcp or udp",0,0,WinDivertNative.FlagSniff);
        if(h==new IntPtr(-1)){PostError(WinDivertNative.LastError("Не удалось открыть WinDivert. Проверьте комплектность файлов и права администратора.").Message);return;}
        handle=h;
        try
        {
            var packet=new byte[65535];var addr=new byte[WinDivertNative.AddressSize];
            while(!token.IsCancellationRequested)
            {
                if(!WinDivertNative.WinDivertRecv(h,packet,(uint)packet.Length,out uint len,addr))
                {if(token.IsCancellationRequested)break;throw WinDivertNative.LastError("Ошибка чтения WinDivert");}
                Parse(packet,(int)len,addr);
            }
        }
        catch(Exception ex){if(!token.IsCancellationRequested)PostError(ex.Message);}
        finally{handle=IntPtr.Zero;WinDivertNative.WinDivertShutdown(h,WinDivertNative.ShutdownReceive);WinDivertNative.WinDivertClose(h);}
    }
    private void Parse(byte[] b,int n,byte[] a)
    {
        if(n<20)return;bool outbound=WinDivertNative.IsOutbound(a);int off;byte proto;string src,dst;
        int ver=b[0]>>4;
        if(ver==4){off=(b[0]&15)*4;if(off<20||n<off+8)return;int frag=(b[6]<<8)|b[7];if((frag&0x1fff)!=0)return;proto=b[9];src=new IPAddress(b.AsSpan(12,4)).ToString();dst=new IPAddress(b.AsSpan(16,4)).ToString();}
        else if(ver==6){if(n<40)return;src=new IPAddress(b.AsSpan(8,16)).ToString();dst=new IPAddress(b.AsSpan(24,16)).ToString();proto=b[6];off=40;for(int i=0;i<8&&proto!=6&&proto!=17;i++){if(proto==44){if(n<off+8)return;int fragField=(b[off+2]<<8)|b[off+3];if((fragField&0xfff8)!=0)return;proto=b[off];off+=8;}else if(proto==0||proto==43||proto==60||proto==135||proto==139||proto==140){if(n<off+2)return;int l=(b[off+1]+1)*8;if(n<off+l)return;proto=b[off];off+=l;}else if(proto==51){if(n<off+2)return;int l=(b[off+1]+2)*4;if(n<off+l)return;proto=b[off];off+=l;}else return;}}
        else return;
        if(proto!=6&&proto!=17||n<off+(proto==6?20:8))return;
        int sp=(b[off]<<8)|b[off+1],dp=(b[off+2]<<8)|b[off+3];string local=outbound?src:dst,remote=outbound?dst:src;int lp=outbound?sp:dp,rp=outbound?dp:sp;
        string key=$"{proto}|{local}|{lp}|{remote}|{rp}";var f=flows.GetOrAdd(key,_=>new Flow(proto,local,lp,remote,rp));f.Add(outbound,n);
    }
    private void RefreshRows()
    {
        var rows=flows.Values.OrderByDescending(x=>x.Last).Take(400).ToArray();grid.Rows.Clear();
        foreach(var f in rows){string name="—";try{if(f.Pid>0)name=Process.GetProcessById(f.Pid).ProcessName;}catch{}int i=grid.Rows.Add(name,f.Pid==0?"—":f.Pid,f.Protocol==6?"TCP":"UDP",$"{f.Local}:{f.LocalPort}",$"{f.Remote}:{f.RemotePort}",f.Direction,f.Packets,f.Bytes,f.Last.ToLocalTime().ToString("HH:mm:ss"));if(f.Protocol==17&&f.Out>0&&f.In==0&&(DateTime.UtcNow-f.LastOut).TotalSeconds>5)grid.Rows[i].DefaultCellStyle.BackColor=Color.MistyRose;}
        status.Text=$"Потоков: {flows.Count} · Пассивный режим";
    }
    private void Export()
    {
        using var d=new SaveFileDialog{Filter="Текстовый отчёт (*.txt)|*.txt",FileName=$"NetPilot-{DateTime.Now:yyyyMMdd-HHmmss}.txt"};if(d.ShowDialog()!=DialogResult.OK)return;
        var s=new StringBuilder("NetPilot 1.0.0 — пассивная диагностика\r\n");s.AppendLine($"Дата: {DateTime.Now:O}");s.AppendLine("Примечание: отсутствие ответа в локальном захвате не доказывает потерю пакетов или DPI-фильтрацию.\r\n");
        foreach(var f in flows.Values)s.AppendLine($"{(f.Protocol==6?"TCP":"UDP")} {f.Local}:{f.LocalPort} -> {f.Remote}:{f.RemotePort}; out={f.Out}; in={f.In}; packets={f.Packets}; bytes={f.Bytes}; last={f.Last:O}");
        File.WriteAllText(d.FileName,s.ToString(),Encoding.UTF8);status.Text="Отчёт сохранён";
    }
    private void PostError(string msg){if(IsDisposed)return;try{BeginInvoke(()=>{status.Text=msg;start.Enabled=true;stop.Enabled=false;});}catch{}}
    private void StopCapture(){cts?.Cancel();if(handle!=IntPtr.Zero)WinDivertNative.WinDivertShutdown(handle,WinDivertNative.ShutdownReceive);cts?.Dispose();cts=null;start.Enabled=true;stop.Enabled=false;status.Text="Остановлено";}
    private sealed class Flow(byte protocol,string local,int localPort,string remote,int remotePort)
    {
        private readonly object gate=new();public byte Protocol=>protocol;public string Local=>local;public int LocalPort=>localPort;public string Remote=>remote;public int RemotePort=>remotePort;public int Pid{get;private set;}public long Packets{get;private set;}public long Bytes{get;private set;}public long Out{get;private set;}public long In{get;private set;}public DateTime Last{get;private set;}=DateTime.UtcNow;public DateTime LastOut{get;private set;}public string Direction=>Out>0&&In>0?"Двусторонний":Out>0?"Исходящий":"Входящий";
        public void Add(bool outbound,int bytes){lock(gate){Packets++;Bytes+=bytes;Last=DateTime.UtcNow;if(outbound){Out++;LastOut=Last;}else In++;}}
    }
}
