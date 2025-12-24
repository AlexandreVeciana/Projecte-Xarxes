using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Server
{
    class Program
    {
        static Socket? socket;
        static Socket? accept;
        static int port = 9000;
        static IPAddress? ip;
        static Thread? rec;
        static string? name;

        static string GetIp()
        {
            string strHostName = System.Net.Dns.GetHostName();
            IPHostEntry ipEntry = System.Net.Dns.GetHostEntry(strHostName);
            IPAddress[] addresses = ipEntry.AddressList;
            return addresses[addresses.Length - 1].ToString();
        }
        
        static void receive()
        {
           while(true)
            {
                Thread.Sleep(500);
                byte[] buffer = new byte[255];
                int rec = accept!.Receive(buffer, 0, buffer.Length, 0);
                Array.Resize(ref buffer, rec);
                Console.WriteLine(Encoding.UTF8.GetString(buffer));
            }
        }

        static void Main(string[] args)
        {
            rec = new Thread(receive);
            Console.WriteLine("Local IP: " + GetIp());
            Console.WriteLine("Enter Your Name:");
            name = Console.ReadLine();
            Console.WriteLine("Enter Host Port:");
            string? inputPort = Console.ReadLine();
            if (!int.TryParse(inputPort, out port))
            {
                port = 9000; // default if input is null or invalid
            }

            ip = IPAddress.Parse(GetIp());

            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socket.Bind(new IPEndPoint(ip,port));
            socket.Listen(0);
            accept = socket.Accept();
            rec.Start(); 

            while(true)
            {
                byte[] sendData = Encoding.UTF8.GetBytes("<"+name+">"+Console.ReadLine());
                accept.Send(sendData, 0, sendData.Length, 0);
            }
        }
    }
}