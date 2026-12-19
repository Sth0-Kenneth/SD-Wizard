using System;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endif

namespace Sunspire
{
    // All Unity API calls stay on the main thread.
    public sealed class DuelSocket : IDisposable
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void SD_Open(string url);
        [DllImport("__Internal")] static extern void SD_Close();
        [DllImport("__Internal")] static extern void SD_Write(string message);
        [DllImport("__Internal")] static extern string SD_Read();
        public DuelSocket(string url) { SD_Open(url); }
        public void Dispose() { SD_Close(); }
        public string Read() { return SD_Read(); }
        public void Send(string message) { SD_Write(message); }
#else
        readonly ClientWebSocket client=new ClientWebSocket();
        readonly ConcurrentQueue<string> queue=new ConcurrentQueue<string>();
        readonly SemaphoreSlim gate=new SemaphoreSlim(1,1);
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        public DuelSocket(string url) { Task.Run(()=>Receive(new Uri(url))); }
        public string Read() { string msg; return queue.TryDequeue(out msg)?msg:null; }
        async Task Receive(Uri address)
        {
            try
            {
                await client.ConnectAsync(address,stop.Token).ConfigureAwait(false);
                queue.Enqueue("OPEN");
                var data=new byte[16384];
                while(!stop.IsCancellationRequested)
                {
                    int n=0;
                    WebSocketReceiveResult part;
                    do
                    {
                        if(n==data.Length) return;
                        part=await client.ReceiveAsync(new ArraySegment<byte>(data,n,data.Length-n),stop.Token).ConfigureAwait(false);
                        if(part.MessageType!=WebSocketMessageType.Text) return;
                        n+=part.Count;
                    } while(!part.EndOfMessage);
                    if(queue.Count>=120) return;
                    queue.Enqueue(Encoding.UTF8.GetString(data,0,n));
                }
            }
            catch(Exception) { }
            finally { queue.Enqueue("CLOSED"); }
        }
        public async void Send(string message)
        {
            try
            {
                await gate.WaitAsync(stop.Token).ConfigureAwait(false);
                try
                {
                    var bytes=new ArraySegment<byte>(Encoding.UTF8.GetBytes(message));
                    await client.SendAsync(bytes,WebSocketMessageType.Text,true,stop.Token).ConfigureAwait(false);
                }
                finally { gate.Release(); }
            }
            catch(Exception) { queue.Enqueue("CLOSED"); }
        }
        public void Dispose()
        {
            stop.Cancel();
            client.Dispose();
        }
#endif
    }
}
