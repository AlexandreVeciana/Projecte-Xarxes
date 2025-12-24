using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using BattleMages.Shared;

namespace BattleMages.Server
{
    class Program
    {
        static Socket serverSocket = null!;
        static Socket?[] clients = new Socket?[2];
        static Mage[] players = new Mage[2];
        static CharacterClass[] selectedClasses = new CharacterClass[2];
        static bool[] classSelected = new bool[2];
        static int connectedPlayers = 0;
        static Dictionary<string, Spell> spells = new Dictionary<string, Spell>();

        // Turn management
        static string?[] pendingSpells = new string?[2];
        static bool[] spellSubmitted = new bool[2];
        static object turnLock = new object();


        static void Main()
        {
            Console.WriteLine("═══════════════════════════════════");
            Console.WriteLine("    BATTLE MAGES SERVER v2.0");
            Console.WriteLine("═══════════════════════════════════\n");

            InitSpells();

            // Start UDP discovery
            Thread udpThread = new Thread(StartUdpDiscovery) { IsBackground = true };
            udpThread.Start();

            // Start TCP server
            serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            serverSocket.Bind(new IPEndPoint(IPAddress.Any, 9000));
            serverSocket.Listen(10);

            Console.WriteLine("✓ Server started successfully!");
            Console.WriteLine("✓ UDP Discovery running on port 9001");
            Console.WriteLine("✓ TCP Server listening on port 9000\n");
            Console.WriteLine("Local IP Addresses:");
            foreach (var ip in GetLocalIPAddresses())
                Console.WriteLine($"  → {ip}:9000");
            Console.WriteLine("\nWaiting for 2 players to connect...\n");

            while (true)
            {
                try
                {
                    Socket client = serverSocket.Accept();
                    HandleNewConnection(client);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ERROR] Accept failed: {ex.Message}");
                }
            }
        }

        static void StartUdpDiscovery()
        {
            using (UdpClient udp = new UdpClient(9001))
            {
                Console.WriteLine("[UDP] Discovery service started\n");
                while (true)
                {
                    try
                    {
                        IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                        byte[] data = udp.Receive(ref ep);
                        string msg = Encoding.UTF8.GetString(data);
                        
                        if (msg == "DISCOVER_BATTLE_MAGES")
                        {
                            Console.WriteLine($"[UDP] Discovery request from {ep.Address}");
                            byte[] reply = Encoding.UTF8.GetBytes("BATTLE_MAGES_HERE");
                            udp.Send(reply, reply.Length, ep);
                        }
                    }
                    catch { }
                }
            }
        }

        static void HandleNewConnection(Socket client)
        {
            if (connectedPlayers >= 2)
            {
                Console.WriteLine($"[REJECT] Connection from {client.RemoteEndPoint} (game full)");
                SendMessage(client, MessageType.Error, "Game is full");
                client.Close();
                return;
            }

            int playerIndex = connectedPlayers;
            clients[playerIndex] = client;
            connectedPlayers++;

            Console.WriteLine($"[CONNECT] Player {playerIndex + 1} connected from {client.RemoteEndPoint}");

            SendMessage(client, MessageType.Welcome, $"Welcome to Battle Mages!");
            SendMessage(client, MessageType.PlayerAssignment, $"{playerIndex + 1}");

            // Start client handler thread
            Thread clientThread = new Thread(() => ClientLoop(playerIndex)) { IsBackground = true };
            clientThread.Start();
        }

        static void ClientLoop(int playerIndex)
        {
            Socket client = clients[playerIndex];
            NetworkStream ns = new NetworkStream(client);
            StreamReader reader = new StreamReader(ns, Encoding.UTF8);

            try
            {
                while (true)
                {
                    string line = reader.ReadLine();
                    if (line == null) break;

                    var msg = NetworkMessage.Deserialize(line);
                    HandleClientMessage(playerIndex, msg);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DISCONNECT] Player {playerIndex + 1}: {ex.Message}");
            }
            finally
            {
                clients[playerIndex] = null;
                connectedPlayers--;
                classSelected[playerIndex] = false;
                
                int otherPlayer = 1 - playerIndex;
                if (clients[otherPlayer] != null)
                {
                    SendMessage(clients[otherPlayer], MessageType.OpponentDisconnected, "");
                    SendMessage(clients[otherPlayer], MessageType.Log, "Opponent disconnected. Waiting for reconnection...");
                }
                
                Console.WriteLine($"[GAME] Player {playerIndex + 1} disconnected. Game paused.");
            }
        }

        static void HandleClientMessage(int playerIndex, NetworkMessage msg)
        {
            switch (msg.Type)
            {
                case MessageType.CharacterSelect:
                    HandleCharacterSelect(playerIndex, msg.Data);
                    break;
                    
                case MessageType.SpellSubmit:
                    HandleSpellSubmit(playerIndex, msg.Data);
                    break;
            }
        }

        static void HandleCharacterSelect(int playerIndex, string classData)
        {
            CharacterClass selectedClass = (CharacterClass)int.Parse(classData);
            selectedClasses[playerIndex] = selectedClass;
            classSelected[playerIndex] = true;
            
            Console.WriteLine($"[SELECT] Player {playerIndex + 1} selected {selectedClass}");
            
            // Check if both players selected
            if (classSelected[0] && classSelected[1])
            {
                Console.WriteLine("\n[GAME] Both players selected! Initializing...\n");
                InitPlayers();
                Thread.Sleep(500);
                
                SendToAll(MessageType.OpponentConnected, "");
                BroadcastGameState();
                RequestTurns();
            }
        }

        static void HandleSpellSubmit(int playerIndex, string spellName)
        {
            lock (turnLock)
            {
                if (spellSubmitted[playerIndex])
                {
                    Console.WriteLine($"[WARN] Player {playerIndex + 1} tried to submit spell twice");
                    return;
                }

                Console.WriteLine($"[TURN] Player {playerIndex + 1} cast {spellName}");
                
                pendingSpells[playerIndex] = spellName;
                spellSubmitted[playerIndex] = true;

                SendMessage(clients[playerIndex], MessageType.Log, "Waiting for opponent...");

                if (spellSubmitted[0] && spellSubmitted[1])
                {
                    Thread.Sleep(300);
                    ResolveTurn();
                }
            }
        }

        static void ResolveTurn()
        {
            Console.WriteLine($"\n[RESOLVE] Turn Resolution:");
            Console.WriteLine($"  Player 1: {pendingSpells[0]}");
            Console.WriteLine($"  Player 2: {pendingSpells[1]}");

            string[] results = new string[2];
            bool[] actionProcessed = new bool[2];

            for (int i = 0; i < 2; i++)
            {
                if (actionProcessed[i]) continue;
                
                int attacker = i;
                int defender = 1 - i;
                string attackerSpellName = pendingSpells[attacker];
                string defenderSpellName = pendingSpells[defender];

                if (!spells.ContainsKey(attackerSpellName))
                {
                    results[attacker] = $"{players[attacker].Name} cast an invalid spell!";
                    continue;
                }

                Spell attackerSpell = spells[attackerSpellName];
                Mage attackerMage = players[attacker];
                Mage defenderMage = players[defender];

                // Check if attacker has enough mana
                if (attackerMage.MP < attackerSpell.Cost)
                {
                    results[attacker] = $"{attackerMage.Name} lacks mana for {attackerSpellName}!";
                    continue;
                }

                // Deduct mana from attacker
                attackerMage.MP -= attackerSpell.Cost;

                // Handle ultimate spells
                if (attackerSpellName == "MeteorSwarm" || attackerSpellName == "SorcerousBurst" || attackerSpellName == "DarkNova")
                {
                    int ultCost = attackerMage.GetUltimateCost();
                    
                    if (attackerMage.UltimateCharge < ultCost)
                    {
                        results[attacker] = $"{attackerMage.Name} tried to cast ultimate but it's not ready! ({attackerMage.UltimateCharge}/{ultCost})";
                        continue;
                    }
                    
                    attackerMage.UltimateCharge = 0; // Consume ultimate charge
                    
                    int damage = 0;
                    if (attackerSpellName == "MeteorSwarm")
                    {
                        damage = 12;
                        results[attacker] = $"☄️ {attackerMage.Name} unleashed METEOR SWARM! ({damage} damage)";
                    }
                    else if (attackerSpellName == "SorcerousBurst")
                    {
                        damage = attackerMage.MP * 2;
                        attackerMage.MP = 0; // Spend all mana
                        results[attacker] = $"💥 {attackerMage.Name} unleashed SORCEROUS BURST! ({damage} damage)";
                    }
                    else if (attackerSpellName == "DarkNova")
                    {
                        damage = 10;
                        int manaSteal = Math.Min(3, defenderMage.MP);
                        defenderMage.MP -= manaSteal;
                        attackerMage.MP = Math.Min(attackerMage.MP + manaSteal, attackerMage.MaxMP);
                        results[attacker] = $"💀 {attackerMage.Name} unleashed DARK NOVA! ({damage} damage + stole {manaSteal} MP)";
                    }
                    
                    defenderMage.HP -= damage;
                }
                else if (attackerSpell.Type == SpellType.Utility)
                {
                    if (attackerSpellName == "Meditate")
                    {
                        int manaGain = 3 + attackerMage.GetManaRecoveryModifier();
                        manaGain = Math.Max(manaGain, 0);
                        attackerMage.MP = Math.Min(attackerMage.MP + manaGain, attackerMage.MaxMP);
                        results[attacker] = $"🧘 {attackerMage.Name} meditated and restored {manaGain} mana";
                    }
                }
                else if (attackerSpell.Type == SpellType.Attack)
                {
                    bool parried = false;
                    
                    if (spells.ContainsKey(defenderSpellName))
                    {
                        Spell defenderSpell = spells[defenderSpellName];
                        
                        if (defenderSpell.Type == SpellType.Parry && defenderMage.MP >= defenderSpell.Cost)
                        {
                            bool blocksAttack = false;
                            
                            if (defenderSpell.Name == "MagicBarrier")
                            {
                                blocksAttack = true;
                            }
                            else if (defenderSpell.ParriesElement != Element.None && 
                                    defenderSpell.ParriesElement == attackerSpell.ElementType)
                            {
                                blocksAttack = true;
                            }
                            
                            if (blocksAttack)
                            {
                                parried = true;
                                actionProcessed[defender] = true;
                                
                                defenderMage.MP -= defenderSpell.Cost;
                                
                                int manaRecovery = defenderSpell.ManaReward + defenderMage.GetManaRecoveryModifier();
                                manaRecovery = Math.Max(manaRecovery, 0);
                                defenderMage.MP = Math.Min(defenderMage.MP + manaRecovery, defenderMage.MaxMP);
                                
                                int netManaChange = manaRecovery - defenderSpell.Cost;
                                string manaText = netManaChange > 0 ? $"+{netManaChange} mana" : 
                                                netManaChange < 0 ? $"{netManaChange} mana" : "no mana";
                                
                                results[attacker] = $"🛡️ {defenderMage.Name} PARRIED {attackerMage.Name}'s {attackerSpellName} with {defenderSpellName}! ({manaText})";
                                results[defender] = "";
                            }
                        }
                    }
                    
                    if (!parried)
                    {
                        // Just deal damage (removed elemental counter)
                        int damage = attackerSpell.Damage + attackerMage.GetDamageModifier();
                        defenderMage.HP -= damage;
                        results[attacker] = $"💥 {attackerMage.Name} hit {defenderMage.Name} with {attackerSpellName} ({damage} damage)";
                    }
                }
                else if (attackerSpell.Type == SpellType.Parry && !actionProcessed[attacker])
                {
                    results[attacker] = $"🛡️ {attackerMage.Name} cast {attackerSpellName} but there was nothing to block!";
                }
            }

            // Increment ultimate charge for both players
            players[0].UltimateCharge = Math.Min(players[0].UltimateCharge + 1, players[0].GetUltimateCost());
            players[1].UltimateCharge = Math.Min(players[1].UltimateCharge + 1, players[1].GetUltimateCost());

            // Broadcast results
            foreach (var result in results)
            {
                if (!string.IsNullOrEmpty(result))
                {
                    Console.WriteLine($"  {result}");
                    SendToAll(MessageType.Log, result);
                }
            }

            // Check win condition
            if (players[0].HP <= 0 || players[1].HP <= 0)
            {
                string winner = players[0].HP > 0 ? players[0].Name : players[1].Name;
                Console.WriteLine($"\n[GAME OVER] {winner} WINS!\n");
                SendToAll(MessageType.GameOver, winner);
                Thread.Sleep(2000);
                ResetGame();
            }
            else
            {
                BroadcastGameState();
                Thread.Sleep(500);
                ResetTurnState();
                RequestTurns();
            }
        }

        static void ResetTurnState()
        {
            lock (turnLock)
            {
                pendingSpells[0] = null;
                pendingSpells[1] = null;
                spellSubmitted[0] = false;
                spellSubmitted[1] = false;
            }
        }

        static void RequestTurns()
        {
            SendToAll(MessageType.TurnRequest, "");
        }

        static void BroadcastGameState()
        {
            var state = new GameStateData
            {
                P1_HP = players[0].HP,
                P1_MP = players[0].MP,
                P2_HP = players[1].HP,
                P2_MP = players[1].MP,
                P1_UltCharge = players[0].UltimateCharge,
                P2_UltCharge = players[1].UltimateCharge,
                P1_MaxHP = players[0].MaxHP,
                P1_MaxMP = players[0].MaxMP,
                P2_MaxHP = players[1].MaxHP,
                P2_MaxMP = players[1].MaxMP,
                P1_Class = (int)players[0].Class,
                P2_Class = (int)players[1].Class,
                WaitingForBothPlayers = false
            };

            SendToAll(MessageType.GameState, state.Serialize());
        }


        static void ResetGame()
        {
            Console.WriteLine("[GAME] Resetting game...");
            InitPlayers();
            ResetTurnState();
            SendToAll(MessageType.Log, "═══ Game Reset ═══");
            BroadcastGameState();
            RequestTurns();
        }

        static void InitPlayers()
        {
            // Initialize based on selected classes
            for (int i = 0; i < 2; i++)
            {
                CharacterClass charClass = selectedClasses[i];
                string className = charClass.ToString();
                
                switch (charClass)
                {
                    case CharacterClass.Mage:
                        players[i] = new Mage($"Player {i + 1} (Mage)", 25, 10, charClass);
                        break;
                    case CharacterClass.Sorcerer:
                        players[i] = new Mage($"Player {i + 1} (Sorcerer)", 18, 10, charClass);
                        break;
                    case CharacterClass.Warlock:
                        players[i] = new Mage($"Player {i + 1} (Warlock)", 35, 7, charClass);
                        break;
                }
            }
        }

        static void InitSpells()
        {
            // Attack spells
            spells.Add("Lightning", new Spell("Lightning", 4, 7, Element.Lightning, Element.Arcane));
            spells.Add("Fireball", new Spell("Fireball", 3, 5, Element.Fire, Element.Ice));
            spells.Add("IceSpike", new Spell("IceSpike", 2, 3, Element.Ice, Element.Lightning));
            spells.Add("ArcaneBolt", new Spell("ArcaneBolt", 1, 1, Element.Arcane, Element.Fire));
            
            // Parry spells
            spells.Add("StaticSphere", new Spell("StaticSphere", 3, Element.Lightning, 5));
            spells.Add("HeatShield", new Spell("HeatShield", 2, Element.Fire, 4));
            spells.Add("IceBlock", new Spell("IceBlock", 1, Element.Ice, 3));
            spells.Add("MagicBarrier", new Spell("MagicBarrier", 3, Element.None, 0));
            
            // Utility
            spells.Add("Meditate", new Spell("Meditate", 0, 0, Element.None, Element.None, SpellType.Utility));
            
            // Ultimates (registered but charge checked separately)
            spells.Add("MeteorSwarm", new Spell("MeteorSwarm", 0, 12, Element.Fire, Element.None, SpellType.Attack));
            spells.Add("SorcerousBurst", new Spell("SorcerousBurst", 0, 0, Element.Arcane, Element.None, SpellType.Attack));
            spells.Add("DarkNova", new Spell("DarkNova", 0, 10, Element.Arcane, Element.None, SpellType.Attack));
        }

        static void SendToAll(MessageType type, string data)
        {
            for (int i = 0; i < 2; i++)
            {
                if (clients[i] != null)
                    SendMessage(clients[i], type, data);
            }
        }

        static void SendMessage(Socket client, MessageType type, string data)
        {
            try
            {
                var msg = new NetworkMessage(type, data);
                byte[] bytes = Encoding.UTF8.GetBytes(msg.Serialize() + "\n");
                client.Send(bytes);
            }
            catch { }
        }

        static List<string> GetLocalIPAddresses()
        {
            var ips = new List<string>();
            foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up)
                    continue;

                var ipProps = ni.GetIPProperties();
                foreach (var ua in ipProps.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork &&
                        !IPAddress.IsLoopback(ua.Address))
                    {
                        ips.Add(ua.Address.ToString());
                    }
                }
            }
            return ips;
        }
    }
}