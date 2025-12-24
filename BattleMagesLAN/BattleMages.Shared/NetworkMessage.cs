using System;


namespace BattleMages.Shared
{
    public enum MessageType
    {
        // Connection
        Welcome,
        PlayerAssignment,
        OpponentConnected,
        OpponentDisconnected,
        CharacterSelect,
        CharacterConfirm,
        
        // Game Flow
        GameState,
        TurnRequest,
        SpellSubmit,
        TurnResolve,
        GameOver,
        
        // Utility
        Log,
        Error
    }


    public class NetworkMessage
    {
        public MessageType Type { get; set; }
        public string Data { get; set; }


        public NetworkMessage(MessageType type, string data = "")
        {
            Type = type;
            Data = data;
        }


        // Simple serialization (no JSON dependency needed)
        public string Serialize()
        {
            return $"{(int)Type}|{Data}";
        }


        public static NetworkMessage Deserialize(string raw)
        {
            var parts = raw.Split(new[] { '|' }, 2);
            var type = (MessageType)int.Parse(parts[0]);
            var data = parts.Length > 1 ? parts[1] : "";
            return new NetworkMessage(type, data);
        }
    }


    public class GameStateData
    {
        public int P1_HP;
        public int P1_MP;
        public int P2_HP;
        public int P2_MP;
        public int P1_UltCharge;
        public int P2_UltCharge;
        public int P1_MaxHP;
        public int P1_MaxMP;
        public int P2_MaxHP;
        public int P2_MaxMP;
        public int P1_Class;
        public int P2_Class;
        public bool WaitingForBothPlayers;

        public string Serialize()
        {
            return $"{P1_HP},{P1_MP},{P2_HP},{P2_MP},{P1_UltCharge},{P2_UltCharge},{P1_MaxHP},{P1_MaxMP},{P2_MaxHP},{P2_MaxMP},{P1_Class},{P2_Class},{WaitingForBothPlayers}";
        }

        public static GameStateData Deserialize(string data)
        {
            var parts = data.Split(',');
            return new GameStateData
            {
                P1_HP = int.Parse(parts[0]),
                P1_MP = int.Parse(parts[1]),
                P2_HP = int.Parse(parts[2]),
                P2_MP = int.Parse(parts[3]),
                P1_UltCharge = int.Parse(parts[4]),
                P2_UltCharge = int.Parse(parts[5]),
                P1_MaxHP = int.Parse(parts[6]),
                P1_MaxMP = int.Parse(parts[7]),
                P2_MaxHP = int.Parse(parts[8]),
                P2_MaxMP = int.Parse(parts[9]),
                P1_Class = int.Parse(parts[10]),
                P2_Class = int.Parse(parts[11]),
                WaitingForBothPlayers = bool.Parse(parts[12])
            };
        }
    }
}
