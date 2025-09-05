using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace TcpEchoServer.Core
{
    public class TcpEchoServerManager
    {
        private TcpListener _listener;
        private Thread _acceptThread;
        private bool _isRunning = false;

        private ClientHandler _client;

        public event Action<string> Feedback;

        public void Start()
        {
            if (_isRunning) 
                return;
            _isRunning = true;

            try
            {
                _listener = new TcpListener(IPAddress.Any, 7777);
                _listener.Start();

                Feedback?.Invoke("Сервер запущен. Порт: 7777\nДля остановки нажмите Enter ");

                _acceptThread = new Thread(AcceptLoop);
                _acceptThread.IsBackground = true;
                _acceptThread.Start();
            }
            catch (Exception ex)
            {
                Feedback?.Invoke($"{ex.GetType().Name} — {ex.Message}");
                _isRunning = false;
            }
        }

        private void AcceptLoop()
        {
            try
            {
                while (_isRunning)
                {
                    TcpClient tcpClient = _listener.AcceptTcpClient();

                    if (_client != null && _client.IsConnected)
                    {
                        Feedback?.Invoke("Новое подключение отклонено");
                        tcpClient.Close();
                        continue;
                    }

                    _client = new ClientHandler(tcpClient, this);
                    _client.StartHandling();

                    Feedback?.Invoke("Клиент подключен");
                }
            }
            catch (SocketException ex)
            {
                if (_isRunning)
                {
                    RaiseFeedback($"ОШИБКА:{ex.GetType().Name} — {ex.Message}");
                }
            }
        }

        public void Stop()
        {
            if (!_isRunning) 
                return;

            _isRunning = false;

            try
            {
                _listener?.Stop(); // выбросит исключение в AcceptTcpClient, что завершит поток
                _client?.Stop();

                if (_acceptThread != null && _acceptThread.IsAlive) // Защита от NullReferenceException и ThreadStateException
                {
                    _acceptThread.Join(500); 
                }
            }
            catch (Exception ex)
            {
                Feedback?.Invoke($"{ex.GetType().Name} — {ex.Message}");
            }
            finally
            {
                // Освобождаем ресурсы
                _listener = null;
                _client = null;
                _acceptThread = null;
                Feedback?.Invoke("Сервер остановлен");
            }
        }

        public void RaiseFeedback(string message)
        {
            Feedback?.Invoke(message);
        }
    }
}
