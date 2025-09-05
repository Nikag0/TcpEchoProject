using System;
using System.Net.Sockets;
using System.Text;

class Program
{
    static void Main()
    {
        using TcpClient client = new TcpClient();
        client.Connect("127.0.0.1", 7777);
        Console.WriteLine("Клиент запущен.");

        using NetworkStream stream = client.GetStream();
        using StreamWriter writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
        using StreamReader reader = new StreamReader(stream, Encoding.UTF8);

        // Поток для чтения сообщений от сервера
        Thread readThread = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    if (stream.DataAvailable) // Проверяем, есть ли данные
                    {
                        string response = reader.ReadLine();
                        Console.WriteLine($"{response}");
                    }
                }
                catch (IOException)
                {
                    break;
                }
            }
        });

        readThread.IsBackground = true;
        readThread.Start();

        // Основной цикл для ввода пользователя
        while (true)
        {
            string message = Console.ReadLine();
            writer.WriteLine(message);
        }
    }
}