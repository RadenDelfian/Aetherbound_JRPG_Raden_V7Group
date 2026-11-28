using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace Aetherbound
{
    public class HeroState
    {
        public string Name { get; set; }
        public string Job { get; set; }
        public string Sprite { get; set; }
        public int Level { get; set; }
        public int XP { get; set; }
        public int HP { get; set; }
        public int MaxHP { get; set; }
        public int MP { get; set; }
        public int MaxMP { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; }
        [XmlIgnore] public bool Alive { get { return HP > 0; } }
        [XmlIgnore] public int NextXP { get { return 40 + (Level - 1) * 30; } }
        public string GainXP(int amount)
        {
            XP += amount;
            string message = "";
            while (XP >= NextXP)
            {
                XP -= NextXP; Level++; MaxHP += 14; MaxMP += 6; Attack += 4; Defense += 2;
                HP = MaxHP; MP = MaxMP;
                message += "  " + Name + " naik ke Lv. " + Level + "!";
            }
            return message;
        }
    }
    public class GameState
    {
        public int Map { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Gold { get; set; }
        public int Potions { get; set; }
        public int Ethers { get; set; }
        public bool QuestAccepted { get; set; }
        public bool CrystalRecovered { get; set; }
        public List<string> Defeated { get; set; }
        public List<string> Opened { get; set; }
        public List<HeroState> Party { get; set; }
        [XmlIgnore] public int ForestWins { get { return Defeated.Count(s => s.StartsWith("forest-", StringComparison.Ordinal)); } }
        public GameState() { Defeated = new List<string>(); Opened = new List<string>(); Party = new List<HeroState>(); }
        public static GameState NewGame()
        {
            GameState s = new GameState { Map = 0, X = 4, Y = 8, Gold = 35, Potions = 4, Ethers = 2 };
            s.Party.Add(new HeroState { Name="Raka", Job="Swordsman", Sprite="hero", Level=1, HP=90, MaxHP=90, MP=22, MaxMP=22, Attack=17, Defense=5 });
            s.Party.Add(new HeroState { Name="Lyra", Job="Mage", Sprite="mage", Level=1, HP=68, MaxHP=68, MP=34, MaxMP=34, Attack=14, Defense=3 });
            return s;
        }
        public void HealAll() { foreach (HeroState h in Party) { h.HP=h.MaxHP; h.MP=h.MaxMP; } }
        public string Objective
        {
            get {
                if (CrystalRecovered) return "Kristal Aether telah diselamatkan!";
                if (!QuestAccepted) return "Temui Tetua Ardan di desa.";
                if (ForestWins < 3) return "Kalahkan 3 monster hutan (" + ForestWins + "/3).";
                return "Masuki Reruntuhan Bulan dan kalahkan Guardian.";
            }
        }
    }
    internal static class SaveStore
    {
        public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "V7Group", "Aetherbound");
        public static readonly string FileName = Path.Combine(Folder, "save.xml");
        public static bool Exists { get { return File.Exists(FileName); } }
        public static void Save(GameState state)
        {
            Directory.CreateDirectory(Folder);
            string temp = FileName + ".tmp";
            using (FileStream f = File.Create(temp)) new XmlSerializer(typeof(GameState)).Serialize(f, state);
            if (File.Exists(FileName)) File.Replace(temp, FileName, null); else File.Move(temp, FileName);
        }
        public static GameState Load()
        {
            GameState s;
            using (FileStream f = File.OpenRead(FileName)) s=(GameState)new XmlSerializer(typeof(GameState)).Deserialize(f);
            if (s == null || s.Party == null || s.Party.Count != 2 || s.Defeated == null || s.Opened == null || s.Map < 0 || s.Map > 2 || !World.Maps[s.Map].Walkable(s.X,s.Y) || s.Gold < 0 || s.Potions < 0 || s.Ethers < 0) throw new InvalidDataException("Data save tidak valid.");
            if (s.Party.Any(h => h == null || h.MaxHP <= 0 || h.MaxMP < 0 || h.HP < 0 || h.HP > h.MaxHP || h.MP < 0 || h.MP > h.MaxMP || h.Level < 1 || h.Attack < 1 || h.Defense < 0 || h.XP < 0 || (h.Sprite != "hero" && h.Sprite != "mage"))) throw new InvalidDataException("Data karakter tidak valid.");
            if (!s.Party.Any(h => h.Alive)) { s.Map=0; s.X=4; s.Y=8; s.HealAll(); }
            return s;
        }
    }
}
