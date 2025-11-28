using System.Threading.Tasks;
using AlarmRs.Core;

namespace AlarmRs;

class Program
{
    static async Task Main(string[] args)
    {
        var app = new MainLoop();
        await app.Run();
    }
}
