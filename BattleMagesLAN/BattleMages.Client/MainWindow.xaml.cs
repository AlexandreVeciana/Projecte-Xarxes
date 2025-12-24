using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using BattleMages.Shared;

namespace BattleMagesClientWPF
{
    public partial class MainWindow : Window
    {
        Socket tcpSocket;
        NetworkStream ns;
        StreamReader reader;
        StreamWriter writer;
        Thread receiveThread;

        int myPlayerNumber = 0;
        CharacterClass myClass;
        CharacterClass enemyClass;
        int myUltCost;
        int enemyUltCost;
        bool canCastSpell = false;
        bool spellAlreadyCast = false;

        public MainWindow(CharacterClass selectedClass)
        {
            InitializeComponent();
            myClass = selectedClass;
            myUltCost = GetUltimateCostForClass(selectedClass);
            SetupClassUI();
            Loaded += (s, e) => Connect();
        }

        int GetUltimateCostForClass(CharacterClass charClass)
        {
            switch (charClass)
            {
                case CharacterClass.Sorcerer:
                    return 3;
                case CharacterClass.Mage:
                    return 4;
                case CharacterClass.Warlock:
                    return 5;
                default:
                    return 5;
            }
        }

        void SetupClassUI()
        {
            // Update UI based on class
            txtMyClass.Text = $"YOU - {myClass.ToString().ToUpper()}";
            
            // Set max HP/MP based on class
            switch (myClass)
            {
                case CharacterClass.Mage:
                    HpMe.Maximum = 25;
                    MpMe.Maximum = 10;
                    UltMe.Maximum = 4;
                    btnUltimate.Content = "☄️ Meteor Swarm (4)";
                    btnUltimate.Tag = "MeteorSwarm";
                    break;
                case CharacterClass.Sorcerer:
                    HpMe.Maximum = 18;
                    MpMe.Maximum = 10;
                    UltMe.Maximum = 3;
                    btnUltimate.Content = "💥 Sorcerous Burst (3)";
                    btnUltimate.Tag = "SorcerousBurst";
                    break;
                case CharacterClass.Warlock:
                    HpMe.Maximum = 35;
                    MpMe.Maximum = 7;
                    UltMe.Maximum = 5;
                    btnUltimate.Content = "💀 Dark Nova (5)";
                    btnUltimate.Tag = "DarkNova";
                    break;
            }
        }

        void Connect()
        {
            try
            {
                AddLog("🔍 Searching for server on LAN...");

                IPAddress serverIP = DiscoverServer();
                if (serverIP == null)
                {
                    AddLog("❌ Server not found!");
                    MessageBox.Show("Could not find Battle Mages server on LAN.\n\nMake sure the server is running!", 
                                    "Connection Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                AddLog($"✓ Server found at {serverIP}");
                AddLog("🔌 Connecting...");

                tcpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                tcpSocket.Connect(serverIP, 9000);

                ns = new NetworkStream(tcpSocket);
                reader = new StreamReader(ns, Encoding.UTF8);
                writer = new StreamWriter(ns, Encoding.UTF8) { AutoFlush = true };

                AddLog($"✓ Connected to {serverIP}:9000");

                receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
                receiveThread.Start();
                
                // Send character selection
                SendMessage(MessageType.CharacterSelect, ((int)myClass).ToString());
                AddLog($"✓ Selected {myClass}");
            }
            catch (Exception ex)
            {
                AddLog($"❌ Connection failed: {ex.Message}");
                MessageBox.Show($"Failed to connect to server:\n{ex.Message}", 
                                "Connection Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        void ReceiveLoop()
        {
            try
            {
                while (true)
                {
                    string line = reader.ReadLine();
                    if (line == null) break;

                    var msg = NetworkMessage.Deserialize(line);
                    Dispatcher.Invoke(() => HandleMessage(msg));
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    AddLog($"❌ Disconnected: {ex.Message}");
                    SetButtonsEnabled(false);
                });
            }
        }

        void HandleMessage(NetworkMessage msg)
        {
            switch (msg.Type)
            {
                case MessageType.Welcome:
                    AddLog($"📩 {msg.Data}");
                    break;

                case MessageType.PlayerAssignment:
                    myPlayerNumber = int.Parse(msg.Data);
                    AddLog($"✓ You are Player {myPlayerNumber}");
                    break;

                case MessageType.OpponentConnected:
                    AddLog("✓ Opponent connected! Game starting...");
                    break;

                case MessageType.OpponentDisconnected:
                    AddLog("⚠️ Opponent disconnected!");
                    SetButtonsEnabled(false);
                    break;

                case MessageType.GameState:
                    var state = GameStateData.Deserialize(msg.Data);
                    UpdateGameState(state);
                    break;

                case MessageType.TurnRequest:
                    canCastSpell = true;
                    spellAlreadyCast = false;
                    SetButtonsEnabled(true);
                    AddLog("🎯 YOUR TURN - Choose a spell!");
                    break;

                case MessageType.Log:
                    AddLog(msg.Data);
                    break;

                case MessageType.GameOver:
                    string winner = msg.Data;
                    bool iWon = (winner.Contains($"Player {myPlayerNumber}"));
                    
                    AddLog("");
                    AddLog("═══════════════════════════════");
                    AddLog(iWon ? "🎉 YOU WIN! 🎉" : "💀 YOU LOSE 💀");
                    AddLog("═══════════════════════════════");
                    AddLog("");
                    
                    MessageBox.Show(iWon ? "🎉 You are victorious!" : "💀 You have been defeated!", 
                                    "Game Over", MessageBoxButton.OK, 
                                    iWon ? MessageBoxImage.Information : MessageBoxImage.Warning);
                    break;

                case MessageType.Error:
                    AddLog($"❌ Error: {msg.Data}");
                    MessageBox.Show(msg.Data, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    break;
            }
        }

        void UpdateGameState(GameStateData state)
        {
            int myHP, myMP, myUlt, myMaxHP, myMaxMP;
            int enemyHP, enemyMP, enemyUlt, enemyMaxHP, enemyMaxMP;
            
            if (myPlayerNumber == 1)
            {
                myHP = state.P1_HP;
                myMP = state.P1_MP;
                myUlt = state.P1_UltCharge;
                myMaxHP = state.P1_MaxHP;
                myMaxMP = state.P1_MaxMP;
                enemyHP = state.P2_HP;
                enemyMP = state.P2_MP;
                enemyUlt = state.P2_UltCharge;
                enemyMaxHP = state.P2_MaxHP;
                enemyMaxMP = state.P2_MaxMP;
                enemyClass = (CharacterClass)state.P2_Class;
            }
            else
            {
                myHP = state.P2_HP;
                myMP = state.P2_MP;
                myUlt = state.P2_UltCharge;
                myMaxHP = state.P2_MaxHP;
                myMaxMP = state.P2_MaxMP;
                enemyHP = state.P1_HP;
                enemyMP = state.P1_MP;
                enemyUlt = state.P1_UltCharge;
                enemyMaxHP = state.P1_MaxHP;
                enemyMaxMP = state.P1_MaxMP;
                enemyClass = (CharacterClass)state.P1_Class;
            }

            // Update enemy class display
            enemyUltCost = GetUltimateCostForClass(enemyClass);
            txtEnemyClass.Text = $"OPPONENT - {enemyClass.ToString().ToUpper()}";

            // Update maximums
            HpEnemy.Maximum = enemyMaxHP;
            MpEnemy.Maximum = enemyMaxMP;
            UltEnemy.Maximum = enemyUltCost;

            // Update values
            HpMe.Value = myHP;
            MpMe.Value = myMP;
            UltMe.Value = myUlt;
            HpEnemy.Value = enemyHP;
            MpEnemy.Value = enemyMP;
            UltEnemy.Value = enemyUlt;

            // Update text
            HpMeText.Text = $"{myHP}/{myMaxHP}";
            MpMeText.Text = $"{myMP}/{myMaxMP}";
            UltMeText.Text = $"{myUlt}/{myUltCost}";
            HpEnemyText.Text = $"{enemyHP}/{enemyMaxHP}";
            MpEnemyText.Text = $"{enemyMP}/{enemyMaxMP}";
            UltEnemyText.Text = $"{enemyUlt}/{enemyUltCost}";
            
            // Update button states based on available mana
            UpdateSpellButtonsBasedOnMana(myMP, myUlt);
        }

        void CastSpell_Click(object sender, RoutedEventArgs e)
        {
            if (!canCastSpell || spellAlreadyCast)
                return;

            Button btn = sender as Button;
            if (btn == null) return;
            
            string spellName = btn.Tag.ToString();

            spellAlreadyCast = true;
            canCastSpell = false;
            SetButtonsEnabled(false);

            AddLog($"→ You cast {spellName}!");

            SendMessage(MessageType.SpellSubmit, spellName);
        }

        void SetButtonsEnabled(bool enabled)
        {
            if (enabled)
            {
                int currentMP = (int)MpMe.Value;
                int currentUlt = (int)UltMe.Value;
                UpdateSpellButtonsBasedOnMana(currentMP, currentUlt);
            }
            else
            {
                btnLightning.IsEnabled = false;
                btnFireball.IsEnabled = false;
                btnIceSpike.IsEnabled = false;
                btnArcaneBolt.IsEnabled = false;
                btnStaticSphere.IsEnabled = false;
                btnHeatShield.IsEnabled = false;
                btnIceBlock.IsEnabled = false;
                btnMagicBarrier.IsEnabled = false;
                btnMeditate.IsEnabled = false;
                btnUltimate.IsEnabled = false;
            }
        }

        void UpdateSpellButtonsBasedOnMana(int currentMP, int currentUlt)
        {
            // Attack spells
            btnLightning.IsEnabled = currentMP >= 4;
            btnFireball.IsEnabled = currentMP >= 3;
            btnIceSpike.IsEnabled = currentMP >= 2;
            btnArcaneBolt.IsEnabled = currentMP >= 1;
            
            // Parry spells
            btnStaticSphere.IsEnabled = currentMP >= 3;
            btnHeatShield.IsEnabled = currentMP >= 2;
            btnIceBlock.IsEnabled = currentMP >= 1;
            btnMagicBarrier.IsEnabled = currentMP >= 3;
            
            // Utility (always enabled when it's your turn)
            btnMeditate.IsEnabled = true;
            
            // Ultimate (requires class-specific charge)
            btnUltimate.IsEnabled = currentUlt >= myUltCost;
            
            // Update ultimate button visual feedback
            if (currentUlt >= myUltCost)
            {
                btnUltimate.Background = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(230, 126, 34)); // Orange
            }
            else
            {
                btnUltimate.Background = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(149, 165, 166)); // Gray
            }
        }

        void SendMessage(MessageType type, string data)
        {
            var msg = new NetworkMessage(type, data);
            writer.WriteLine(msg.Serialize());
        }

        void AddLog(string message)
        {
            Log.Items.Add(message);
            Log.ScrollIntoView(Log.Items[Log.Items.Count - 1]);
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            try
            {
                tcpSocket?.Close();
            }
            catch { }
        }

        IPAddress DiscoverServer()
        {
            const int MAX_ATTEMPTS = 5;
            const int TIMEOUT_MS = 2000;

            for (int attempt = 1; attempt <= MAX_ATTEMPTS; attempt++)
            {
                try
                {
                    using (UdpClient udp = new UdpClient())
                    {
                        udp.EnableBroadcast = true;
                        udp.Client.ReceiveTimeout = TIMEOUT_MS;

                        byte[] request = Encoding.UTF8.GetBytes("DISCOVER_BATTLE_MAGES");
                        IPEndPoint broadcastEP = new IPEndPoint(IPAddress.Broadcast, 9001);

                        udp.Send(request, request.Length, broadcastEP);

                        IPEndPoint serverEP = new IPEndPoint(IPAddress.Any, 0);
                        byte[] response = udp.Receive(ref serverEP);

                        string msg = Encoding.UTF8.GetString(response);
                        if (msg == "BATTLE_MAGES_HERE")
                            return serverEP.Address;
                    }
                }
                catch
                {
                    if (attempt < MAX_ATTEMPTS)
                    {
                        AddLog($"⏳ Attempt {attempt}/{MAX_ATTEMPTS} - Retrying...");
                        Thread.Sleep(500);
                    }
                }
            }

            return null;
        }
    }
}
