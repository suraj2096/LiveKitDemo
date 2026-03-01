using System.Diagnostics;
using System.Net.Http.Json;


# region Ingress 
class Program
{
    static Process ffmpegProcess;
    static async Task Main(string[] args)
    {
        string roomName = args.Length > 0 ? args[0] : "machine-1";

        Console.WriteLine($"Starting streaming for room: {roomName}");

        var ingress = await CreateIngress(roomName);

        Console.WriteLine("RTMP URL: " + ingress.rtmpUrl);
        Console.WriteLine("Stream Key: " + ingress.streamKey);

        StartFFmpeg(ingress.rtmpUrl, ingress.streamKey);

        Console.WriteLine("Streaming started. Press Enter to stop.");
        Console.ReadLine();
        StopFFmpeg();
    }

    static async Task<IngressResponse> CreateIngress(string room)
    {
        using var http = new HttpClient();
        var response = await http.GetFromJsonAsync<IngressResponse>(
            $"http://localhost:3000/createIngress?room={room}");

        return response;
    }

    static void StartFFmpeg(string rtmpUrl, string streamKey)
    {
        string fullUrl = $"{rtmpUrl}/{streamKey}";

        ffmpegProcess = new Process();
        ffmpegProcess.StartInfo.FileName = "ffmpeg";

        ffmpegProcess.StartInfo.Arguments =
            "-f gdigrab -framerate 8 -i desktop " +
            "-vf scale=960:540 " +                      // Lower resolution
            "-c:v libx264 " +
            "-preset ultrafast " +
            "-tune zerolatency " +
            "-profile:v baseline -level 3.0 " +
            "-threads 2 " +                             // Limit CPU threads
            "-b:v 800k -maxrate 800k -bufsize 1600k " + // Limit bitrate
            "-g 16 " +
            "-pix_fmt yuv420p " +
            "-f flv " +
            $"\"{fullUrl}\"";

        ffmpegProcess.StartInfo.UseShellExecute = false;
        ffmpegProcess.StartInfo.CreateNoWindow = true;
        ffmpegProcess.StartInfo.RedirectStandardInput = true;

        ffmpegProcess.Start();

        // VERY IMPORTANT — reduce priority
        ffmpegProcess.PriorityClass = ProcessPriorityClass.BelowNormal;
    }

    static void StopFFmpeg()
    {
        if (ffmpegProcess != null && !ffmpegProcess.HasExited)
        {
            ffmpegProcess.StandardInput.WriteLine("q");
            ffmpegProcess.WaitForExit();
            ffmpegProcess.Dispose();
        }
    }

    class IngressResponse
    {
        public string rtmpUrl { get; set; }
        public string streamKey { get; set; }
    }
}

#endregion

