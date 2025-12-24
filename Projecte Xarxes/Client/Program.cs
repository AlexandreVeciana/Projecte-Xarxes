using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Client
{
    class Program
    {
        static string name = "";
        static int port = 9000;
        static IPAddress? ip;
        static Socket? socket;
        static Thread? rec;

        static void receive()
        {
           while(true)
            {
                Thread.Sleep(500);
                byte[] buffer = new byte[255];
                int rec = socket!.Receive(buffer, 0, buffer.Length, 0);
                Array.Resize(ref buffer, rec);
                Console.WriteLine(Encoding.UTF8.GetString(buffer));
            }
        }

        static void Main(string[] args)
        {
            rec = new Thread(receive!);
            Console.WriteLine("Enter your name: ");
            name = Console.ReadLine() ?? "User";
            Console.WriteLine("Enter the IP of the server: ");
            string? inputIp = Console.ReadLine();
            ip = IPAddress.Parse(inputIp!);

            Console.WriteLine("Enter Port:");
            string? inputPort = Console.ReadLine();
            if (!int.TryParse(inputPort, out port))
            {
                port = 9000;
            }

            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socket.Connect(new IPEndPoint(ip, port));

            rec.Start();    
            byte[] conmsg = Encoding.UTF8.GetBytes("<"+name+">"+"Connected");
            socket.Send(conmsg, 0, conmsg.Length, 0);


            while(socket.Connected)
            {
                byte[] sendData = Encoding.UTF8.GetBytes("<"+name+">"+Console.ReadLine());
                socket.Send(sendData, 0, sendData.Length, 0);
            }
        }
    }
}