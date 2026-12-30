using System;
using System.Threading;
using System.Windows.Forms;

// Stand-in for the game: "FakeTslGame.exe game 300" has a window and uses 300 MB, "FakeTslGame.exe helper" is small.
static class FakeTslGame
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 0 || args[0] != "game") { Thread.Sleep(600000); return; }
        byte[] data = new byte[int.Parse(args[1]) * 1024 * 1024];
        for (int i = 0; i < data.Length; i += 4096) data[i] = 1;
        Form f = new Form();
        f.Text = "Fake game";
        Application.Run(f);
        GC.KeepAlive(data);
    }
}
