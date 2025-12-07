using System.Threading.Tasks;
using AlarmSharp.Core;

namespace AlarmSharp;

class Program
{
    static async Task Main(string[] args)
    {
        var app = new MainLoop();
        await app.Run();
    }
}
