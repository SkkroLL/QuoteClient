using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class QuoteClient
{
    // сетевой модуль 
    class NetworkModule
    {
        private TcpClient client;
        private NetworkStream stream;

        public bool Connect(string ip, int port, out string error)
        {
            error = "";
            try
            {
                client = new TcpClient();
                client.Connect(ip, port);
                stream = client.GetStream();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public bool Authenticate(string login, string password, out string message)
        {
            message = "";
            try
            {
                // получаем приглашение на логин
                string loginPrompt = ReceiveMessage();
                Console.WriteLine(loginPrompt);

                // отправляем логин
                SendMessage(login);

                // получаем приглашение на пароль
                string passPrompt = ReceiveMessage();
                Console.WriteLine(passPrompt);

                // отправляем пароль
                SendMessage(password);

                // получаем результат аутентификации
                string authResult = ReceiveMessage();

                if (authResult == "AUTH_OK")
                {
                    message = "Аутентификация успешна!";
                    return true;
                }
                else if (authResult == "AUTH_FAIL")
                {
                    message = "Неверный логин или пароль!";
                    return false;
                }
                else if (authResult.Contains("SERVER_BUSY"))
                {
                    message = authResult;
                    return false;
                }

                message = authResult;
                return false;
            }
            catch (Exception ex)
            {
                message = $"Ошибка аутентификации: {ex.Message}";
                return false;
            }
        }

        public string GetQuote()
        {
            try
            {
                SendMessage("get");
                return ReceiveMessage();
            }
            catch (Exception ex)
            {
                return $"Ошибка получения цитаты: {ex.Message}";
            }
        }

        public void Disconnect()
        {
            try
            {
                SendMessage("exit");
                Thread.Sleep(100);
            }
            catch { }

            stream?.Close();
            client?.Close();
        }

        public bool IsConnected => client?.Connected == true;

        private void SendMessage(string message)
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            stream.Write(data, 0, data.Length);
        }

        private string ReceiveMessage()
        {
            byte[] buffer = new byte[256];
            int bytes = stream.Read(buffer, 0, buffer.Length);
            return Encoding.UTF8.GetString(buffer, 0, bytes);
        }
    }

   
    static void Main()
    {
        Console.WriteLine("=== КЛИЕНТ ГЕНЕРАТОРА ЦИТАТ ===");

        NetworkModule network = new NetworkModule();

        try
        {
            // подключение
            if (!network.Connect("127.0.0.1", 7777, out string error))
            {
                Console.WriteLine($"Ошибка подключения: {error}");
                return;
            }

            // аутентификация
            Console.Write("Логин: ");
            string login = Console.ReadLine();

            Console.Write("Пароль: ");
            string password = ReadPassword();

            Console.WriteLine();

            if (!network.Authenticate(login, password, out string authMessage))
            {
                Console.WriteLine(authMessage);
                return;
            }

            Console.WriteLine(authMessage);
            Console.WriteLine("Введите 'get' для получения цитаты, 'exit' для выхода");
            Console.WriteLine();

            // основной цикл
            while (network.IsConnected)
            {
                Console.Write("> ");
                string command = Console.ReadLine().ToLower();

                if (command == "exit")
                {
                    network.Disconnect();
                    Console.WriteLine("Отключение...");
                    break;
                }
                else if (command == "get")
                {
                    string quote = network.GetQuote();
                    Console.WriteLine($"\nЦИТАТА: {quote}\n");

                    if (quote.Contains("Лимит цитат"))
                    {
                        Console.WriteLine("Нажмите любую клавишу...");
                        break;
                    }
                }
                else
                {
                    Console.WriteLine("Неизвестная команда. Используйте 'get' или 'exit'");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }
        finally
        {
            network.Disconnect();
        }

        Console.WriteLine("Программа завершена. Нажмите любую клавишу...");
        Console.ReadKey();
    }

    static string ReadPassword()
    {
        string password = "";
        ConsoleKeyInfo key;

        do
        {
            key = Console.ReadKey(true);

            if (key.Key != ConsoleKey.Backspace && key.Key != ConsoleKey.Enter)
            {
                password += key.KeyChar;
                Console.Write("*");
            }
            else if (key.Key == ConsoleKey.Backspace && password.Length > 0)
            {
                password = password.Substring(0, password.Length - 1);
                Console.Write("\b \b");
            }
        }
        while (key.Key != ConsoleKey.Enter);

        return password;
    }
}