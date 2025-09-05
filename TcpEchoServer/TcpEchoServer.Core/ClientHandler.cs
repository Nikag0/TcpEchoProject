using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace TcpEchoServer.Core
{
    internal class ClientHandler
    {
        private const int MaxMessageLength = 65536;
        private readonly TcpClient _tcpClient;
        private readonly TcpEchoServerManager _server;
        private Thread _receiveThread;
        private Thread _processThread;
        private readonly Queue<string> _messageQueue = new();
        private readonly ManualResetEvent _runEvent = new(false);

        public bool IsConnected => _tcpClient?.Connected ?? false;

        public ClientHandler(TcpClient tcpClient, TcpEchoServerManager server)
        {
            _tcpClient = tcpClient;
            _server = server;
        }

        public void StartHandling()
        {
            if (_runEvent.WaitOne(0)) 
                return;
            _runEvent.Set();

            _receiveThread = new Thread(ReceiveLoop);
            _receiveThread.IsBackground = true;
            _receiveThread.Start();

            _processThread = new Thread(ProcessLoop);
            _processThread.IsBackground = true;
            _processThread.Start();
        }

        private void ReceiveLoop()
        {
            try
            {
                using NetworkStream stream = _tcpClient.GetStream();
                using StreamReader reader = new StreamReader(stream, Encoding.UTF8);

                // Без using. Не использует неуправляемые ресурсы (например, потоки, файлы, сетевые соединения).
                StringBuilder buffer = new StringBuilder();
                Encoding enc = Encoding.UTF8;

                while (_runEvent.WaitOne(0))
                {
                    string message;
                    try
                    {
                        message = reader.ReadLine();
                    }
                    // Ошибкд декодирования UTF-8
                    catch (DecoderFallbackException ex)
                    {
                        _server.RaiseFeedback($"Ошибка формата: {ex.Message}");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(message))
                    {
                        _server.RaiseFeedback($"Ошибка формата: {message}");
                        message = string.Empty;
                        continue;
                    }

                    int i = enc.GetByteCount(buffer + message);

                    if (i > MaxMessageLength)
                    {
                        message = string.Empty;
                        buffer.Clear();
                        _server.RaiseFeedback("Сообщение превысило максимальную длину.");
                        continue;
                    }

                    if (Regex.IsMatch(message, @"^(\\n|\s)*$") && buffer.Length <= 0)
                    {
                        _server.RaiseFeedback($"Ошибка формата: {message}");
                        message = string.Empty;
                        continue;
                    }

                    int index = message.IndexOf(@"\n");

                    while (index >= 0)
                    {
                        string clientMessage = message.Substring(0, index + 2); // Всё слева включая \n.
                        message = message.Substring(index + 2);

                        if (Regex.IsMatch(clientMessage, @"^(\\n|\s)*$") && buffer.Length <= 0)
                        {
                            _server.RaiseFeedback($"Ошибка формата: {clientMessage}");
                            clientMessage = string.Empty;
                        }

                        if ((buffer.Length + clientMessage.Length) > 0)
                        {
                            _messageQueue.Enqueue(buffer + clientMessage);
                        }

                        index = message.IndexOf(@"\n");
                        buffer.Clear();
                    }
                    buffer.Append(message);
                }
            }
            catch (Exception ex)
            {
                _server.RaiseFeedback($"ОШИБКА: {ex.GetType().Name} — {ex.Message}");
            }
            finally
            {
                Stop();
            }
        }

        private void ProcessLoop()
        {
            try
            {
                using NetworkStream stream = _tcpClient.GetStream();
                using StreamWriter writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

                while (_runEvent.WaitOne(0))
                {
                    if (_messageQueue.Count > 0)
                    {
                        string message = _messageQueue.Dequeue();

                        if (message.Contains("\\n"))
                        {
                            writer.WriteLine($"echo-{message}");
                        }
                    }
                    else
                    {
                        Thread.Sleep(10); // Пауза, если очередь пуста
                    }
                }
            }
            catch (Exception ex)
            {
                _server.RaiseFeedback($"ОШИБКА: {ex.GetType().Name} — {ex.Message}");
            }
            finally
            {
                Stop();
            }
        }

        public void Stop()
        {
            if (!_runEvent.WaitOne(0)) 
                return;

            _runEvent.Reset();
            _tcpClient?.Close();
            _server.RaiseFeedback($"Клиент отключен");
        }
    }
}