using System;
using System.Linq;

static class Program
{
    static int Main(string[] args)
    {
        switch (args.FirstOrDefault())
        {
            case "play": return Playtest.Run(args.Skip(1).ToArray());
            case "watch": return Pilot.Run(args.Length > 1 ? int.Parse(args[1]) : 0, args.Length > 2 ? int.Parse(args[2]) : 3);
            case "export": Export.Run(args[1], args.Skip(2)); return 0;
            case "swim": return Swimmers.Run(args.Skip(1).ToArray());
            case "sprites": return Sprites.Run(args.Skip(1).ToArray());
            case "listen": Listen.Run(args[1]); return 0;
            default:
                Console.WriteLine("play [name]                 run the scripted hunters\nwatch [first] [count]       let the watch mode play whole runs by itself\nswim [name]                 cross the crocodile's pool, or kill it, in several ways\nsprites [rules|watch]       check freed sprites, then 200 watch runs in each style\nlisten folder               write every machine sound as a WAV file\nexport file model...        write posed models for render.py, for example: export /tmp/a.bin giant@0,0,180{Anger=1} hunter@3,-4,0");
                return 1;
        }
    }
}
