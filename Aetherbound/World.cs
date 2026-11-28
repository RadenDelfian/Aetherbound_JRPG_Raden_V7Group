using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherbound
{
    internal enum EntityKind { NPC, Shop, Healer, Enemy, Chest, Gate }
    internal class EnemyDef
    {
        public string Name, Sprite;
        public int HP, Attack, Defense, XP, Gold;
        public bool Boss;
        public EnemyDef(string name,string sprite,int hp,int atk,int def,int xp,int gold,bool boss=false) { Name=name; Sprite=sprite; HP=hp; Attack=atk; Defense=def; XP=xp; Gold=gold; Boss=boss; }
    }
    internal class Entity
    {
        public string Id, Name, Sprite;
        public int X,Y, TargetMap, TargetX, TargetY;
        public EntityKind Kind;
        public EnemyDef Enemy;
        public Entity(string id,string name,string sprite,int x,int y,EntityKind kind) { Id=id; Name=name; Sprite=sprite; X=x; Y=y; Kind=kind; }
    }
    internal class WorldMap
    {
        public readonly string Name, Subtitle;
        public readonly int Index;
        public readonly char[,] Tiles = new char[20,14];
        public readonly List<Entity> Entities=new List<Entity>();
        public WorldMap(int index,string name,string subtitle) { Index=index; Name=name; Subtitle=subtitle; for(int y=0;y<14;y++) for(int x=0;x<20;x++) Tiles[x,y]=(x==0||y==0||x==19||y==13)?(index==2?'#':'T'):'.'; }
        public bool Walkable(int x,int y) { if(x<0||x>=20||y<0||y>=14) return false; char c=Tiles[x,y]; return c!='T'&&c!='#'&&c!='~'&&c!='H'; }
        public void Fill(int x,int y,int width,int height,char c) { for(int j=y;j<y+height;j++) for(int i=x;i<x+width;i++) Tiles[i,j]=c; }
        public void Path(int x1,int y1,int x2,int y2) { for(int y=Math.Min(y1,y2);y<=Math.Max(y1,y2);y++) for(int x=Math.Min(x1,x2);x<=Math.Max(x1,x2);x++) Tiles[x,y]=':'; }
        public string TileSprite(char tile) {
            switch(tile) { case 'T': return Index==0?"tree":"foresttree"; case '#':return "wall"; case '~':return "water"; case 'H':return "house"; case ':':return Index==0?"path":Index==1?"forestpath":"stone"; default:return Index==0?"grass":Index==1?"forest":"ruins"; }
        }
        public IEnumerable<Entity> Visible(GameState s) { return Entities.Where(e => (e.Kind!=EntityKind.Enemy||!s.Defeated.Contains(e.Id)) && (e.Kind!=EntityKind.Chest||!s.Opened.Contains(e.Id))); }
    }
    internal static class World
    {
        public static readonly WorldMap[] Maps = Build();
        static Entity Gate(string id,string label,int x,int y,int map,int tx,int ty) { return new Entity(id,label,"portal",x,y,EntityKind.Gate) { TargetMap=map,TargetX=tx,TargetY=ty }; }
        static Entity Monster(string id,int x,int y,EnemyDef e) { return new Entity(id,e.Name,e.Sprite,x,y,EntityKind.Enemy){Enemy=e}; }
        static WorldMap[] Build()
        {
            WorldMap v=new WorldMap(0,"Desa Luminara","Tempat aman untuk beristirahat dan menyiapkan perjalanan.");
            v.Path(2,7,18,8); v.Path(4,4,4,11); v.Path(8,4,8,7); v.Path(12,4,12,7); v.Path(5,8,5,11); v.Fill(2,2,3,2,'H'); v.Fill(7,2,3,2,'H'); v.Fill(11,2,3,2,'H'); v.Fill(2,11,2,1,'H'); v.Fill(15,2,3,3,'~'); v.Fill(15,10,3,2,'T');
            v.Entities.Add(new Entity("elder","Tetua Ardan","elder",8,5,EntityKind.NPC)); v.Entities.Add(new Entity("merchant","Pedagang Mira","merchant",12,5,EntityKind.Shop)); v.Entities.Add(new Entity("healer","Penyembuh Nara","healer",5,10,EntityKind.Healer)); v.Entities.Add(Gate("forestgate","Ke Hutan Bisik",18,7,1,2,7));
            WorldMap f=new WorldMap(1,"Hutan Bisik","Kalahkan monster dan kumpulkan kekuatan sebelum menuju reruntuhan.");
            f.Path(1,7,18,7); f.Path(6,4,6,10);f.Path(10,4,10,10);f.Path(14,4,14,10);
            f.Fill(2,2,3,3,'T'); f.Fill(11,2,2,3,'T'); f.Fill(16,2,2,4,'T');f.Fill(3,10,2,2,'T'); f.Fill(7,11,3,1,'T');f.Fill(12,9,2,3,'~'); f.Fill(16,10,2,2,'T');
            f.Entities.Add(Gate("villagegate","Ke Desa Luminara",1,7,0,17,7));f.Entities.Add(Gate("ruinsgate","Ke Reruntuhan Bulan",18,7,2,2,7));
            f.Entities.Add(Monster("forest-slime",6,4,new EnemyDef("Moss Slime","slime",48,11,2,24,16)));f.Entities.Add(Monster("forest-wolf",10,10,new EnemyDef("Dire Wolf","wolf",68,15,3,30,22)));f.Entities.Add(Monster("forest-wisp",14,4,new EnemyDef("Moon Wisp","wisp",62,14,3,28,20)));f.Entities.Add(Monster("forest-alpha",15,10,new EnemyDef("Alpha Wolf","wolf",82,18,4,36,27))); f.Entities.Add(new Entity("forest-cache","Peti penjelajah","chest",8,2,EntityKind.Chest));
            WorldMap r=new WorldMap(2,"Reruntuhan Bulan","Kristal Aether tersembunyi di balik penjaga kuno.");
            r.Path(1,7,18,7);r.Path(8,3,11,11);r.Fill(3,2,3,3,'#');r.Fill(14,2,3,3,'#');r.Fill(4,9,2,2,'#');r.Fill(14,9,3,2,'#');r.Fill(2,10,1,2,'~');r.Fill(17,5,1,1,'#');
            r.Entities.Add(Gate("returnforest","Ke Hutan Bisik",1,7,1,17,7));r.Entities.Add(Monster("guardian",11,7,new EnemyDef("Aether Guardian","guardian",178,20,6,90,100,true)));r.Entities.Add(new Entity("ruins-cache","Peti kuno","chest",7,11,EntityKind.Chest));
            return new[]{v,f,r};
        }
    }
}
