using TcpEchoServer.Core;

class Program
{
    static void Main(string[] args)
    {
        TcpEchoServerManager server = new TcpEchoServerManager();

        server.Feedback += (msg) => Console.WriteLine($"{msg}");

        server.Start();

        Console.ReadLine();

        server.Stop();
    }
}