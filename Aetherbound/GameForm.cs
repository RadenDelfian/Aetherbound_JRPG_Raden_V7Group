using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Aetherbound
{
    public partial class GameForm : Form
    {
        private enum Screen { Title, World, Battle, Dialog, Inventory, Shop, Pause, Victory, Defeat }
        private Screen screen=Screen.Title;
        private GameState state;
        private readonly Art art=new Art();
        private readonly Random rng=new Random();
        private readonly List<Hit> hits=new List<Hit>();
        private readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
        private Timer timer;
        private readonly Color bg=Color.FromArgb(14,22,33), panel=Color.FromArgb(27,41,54), border=Color.FromArgb(65,83,96), ink=Color.FromArgb(236,239,224), muted=Color.FromArgb(163,183,187), teal=Color.FromArgb(105,216,199), gold=Color.FromArgb(240,191,107), red=Color.FromArgb(225,111,111);
        private const int W=1024,H=720,MapX=24,MapY=126,Tile=32;
        private float scale=1, offsetX,offsetY;
        private string notice="", dialogTitle="", dialogBody="";
        private Entity enemy;
        private int enemyHP, currentHero;
        private bool[] defending=new bool[2];
        private readonly List<string> battleLog=new List<string>();
        private long nextMove,nextAction;
        private PointF mouse=new PointF(-100,-100);
        private int frame;
        private class Hit { public RectangleF Rect; public Action Action; }

        public GameForm()
        {
            InitializeComponent();
            DoubleBuffered=true; KeyPreview=true;
            if (System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime) return;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            timer=new Timer(components); timer.Interval=45; timer.Tick+=(s,e)=>{frame++;Invalidate();}; timer.Start();
            KeyDown+=HandleKey; MouseMove+=(s,e)=>{mouse=ToLogical(e.Location);}; MouseLeave+=(s,e)=>{mouse=new PointF(-100,-100);}; MouseDown+=HandleMouse;
        }
        private void ReleaseGameResources() { art.Dispose(); foreach(Font f in fonts.Values)f.Dispose(); fonts.Clear(); }
        private PointF ToLogical(Point p) { return new PointF((p.X-offsetX)/scale,(p.Y-offsetY)/scale); }
        private long Clock { get { return DateTime.UtcNow.Ticks/TimeSpan.TicksPerMillisecond; } }
        private Font F(float size,bool bold=false,bool serif=false) {
            string key=size.ToString(System.Globalization.CultureInfo.InvariantCulture)+":"+bold+":"+serif; Font f;
            if(!fonts.TryGetValue(key,out f)){f=new Font(serif?"Georgia":"Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);fonts[key]=f;}return f;
        }
        private void Fill(Graphics g,Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
        private void Outline(Graphics g,Color c,float x,float y,float w,float h){using(var p=new Pen(c,1))g.DrawRectangle(p,x,y,w,h);}
        private void TextAt(Graphics g,string text,float x,float y,float size,Color color,bool bold=false,bool serif=false){using(var b=new SolidBrush(color))g.DrawString(text,F(size,bold,serif),b,x,y);}
        private void Wrapped(Graphics g,string text,RectangleF r,float size,Color color,bool bold=false,StringAlignment align=StringAlignment.Near){using(var b=new SolidBrush(color))using(var sf=new StringFormat{Alignment=align,LineAlignment=StringAlignment.Near,Trimming=StringTrimming.EllipsisWord})g.DrawString(text,F(size,bold),b,r,sf);}
        private void Box(Graphics g,float x,float y,float w,float h){Fill(g,panel,x,y,w,h);Outline(g,border,x,y,w,h);}
        private void Button(Graphics g,string label,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true)
        {
            RectangleF r=new RectangleF(x,y,w,h); bool hover=enabled&&r.Contains(mouse);
            Color c=!enabled?Color.FromArgb(39,47,55):primary?(hover?Color.FromArgb(67,157,144):Color.FromArgb(42,116,109)):(hover?Color.FromArgb(57,77,88):Color.FromArgb(36,53,65));
            Fill(g,c,x,y,w,h);Outline(g,primary&&enabled?teal:border,x,y,w,h);
            using(var b=new SolidBrush(enabled?ink:muted))using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(label,F(15,true),b,r,sf);
            if(enabled)hits.Add(new Hit{Rect=r,Action=action});
        }
        private void Bar(Graphics g,int value,int max,float x,float y,float w,float h,Color c){Fill(g,Color.FromArgb(10,20,29),x,y,w,h);float ratio=max<=0?0:Math.Max(0,Math.Min(1,(float)value/max));if(ratio>0)Fill(g,c,x,y,w*ratio,h);}
        private void Sprite(Graphics g,string name,float x,float y,float size){art.Draw(g,name,new RectangleF(x,y,size,size));}
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); Graphics g=e.Graphics; g.Clear(bg); scale=Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H); if(scale<=0)return;
            offsetX=(ClientSize.Width-W*scale)/2; offsetY=(ClientSize.Height-H*scale)/2;
            GraphicsState transform=g.Save();g.TranslateTransform(offsetX,offsetY);g.ScaleTransform(scale,scale);g.SetClip(new Rectangle(0,0,W,H));g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            hits.Clear();Fill(g,bg,0,0,W,H);
            if(screen==Screen.Title)DrawTitle(g);else if(screen==Screen.Battle)DrawBattle(g);else if(state!=null){DrawWorld(g);if(screen!=Screen.World){hits.Clear();DrawOverlay(g);}}
            g.Restore(transform);
        }
        private void DrawTitle(Graphics g)
        {
            art.Draw(g,"title",new RectangleF(0,0,W,H));
            using(var b=new LinearGradientBrush(new Rectangle(0,0,W,H),Color.FromArgb(150,8,19,33),Color.FromArgb(210,8,20,28),90f))g.FillRectangle(b,0,0,W,H);
            TextAt(g,"V7GROUP  /  ORIGINAL RPG",40,34,15,teal,true);TextAt(g,"CHAPTER I",40,58,13,muted);
            TextAt(g,"AETHERBOUND",58,148,70,ink,true,true);TextAt(g,"CAHAYA TERAKHIR",64,236,25,gold,true);Fill(g,gold,64,274,356,3);
            Wrapped(g,"Dua petualang. Satu kristal yang hilang.\nJelajahi Luminara dan hadapi penjaga kuno untuk memulihkan cahaya dunia.",new RectangleF(64,300,480,112),20,ink);
            Sprite(g,"hero",695,299,192);Sprite(g,"mage",801,327,160);Sprite(g,"crystal",782,160,72);
            Button(g,"[Enter]  Petualangan Baru",64,437,345,52,NewGame,true);
            Button(g,"[L]  Lanjutkan Petualangan",64,503,345,52,LoadGame,false,SaveStore.Exists);
            Button(g,"[Esc]  Keluar",64,569,345,44,Close);
            TextAt(g,"JRPG 2D   /   TURN-BASED   /   OFFLINE",64,653,14,muted,true);
            TextAt(g,"v1.0",916,655,14,muted);
        }
        private void DrawWorld(Graphics g)
        {
            WorldMap map=World.Maps[state.Map];
            TextAt(g,"AETHERBOUND",24,18,20,teal,true,true); TextAt(g,"DUNIA / "+map.Name.ToUpperInvariant(),24,47,13,muted,true);
            TextAt(g,map.Name,24,74,32,ink,true);Wrapped(g,map.Subtitle,new RectangleF(342,82,655,39),15,muted);
            Fill(g,border,22,124,644,452);
            for(int y=0;y<14;y++)for(int x=0;x<20;x++){
                string t=map.TileSprite(map.Tiles[x,y]);Sprite(g,t,MapX+x*Tile,MapY+y*Tile,Tile);
                if(map.Index==0&&map.Tiles[x,y]=='.'&&(x*11+y*7)%17==0)Sprite(g,"flower",MapX+x*Tile,MapY+y*Tile,Tile);
            }
            foreach(Entity entity in map.Visible(state).OrderBy(a=>a.Y)){
                int bob=(entity.Kind==EntityKind.Enemy||entity.Kind==EntityKind.Gate)?(int)(Math.Sin(frame*0.16+entity.X)*2):0;
                float px=MapX+entity.X*Tile,py=MapY+entity.Y*Tile+bob;
                Sprite(g,entity.Sprite,px,py,Tile);
                if(entity.Kind==EntityKind.NPC||entity.Kind==EntityKind.Shop||entity.Kind==EntityKind.Healer){Fill(g,Color.FromArgb(205,17,28,38),px+11,py-7,11,13);TextAt(g,entity.Kind==EntityKind.NPC?"!":entity.Kind==EntityKind.Shop?"$":"+",px+12,py-9,12,gold,true);}
            }
            // Party leader: bright outline ring makes location clear on the map.
            float hx=MapX+state.X*Tile,hy=MapY+state.Y*Tile;
            using(var pen=new Pen(teal,2))g.DrawEllipse(pen,hx+5,hy+23,22,7);
            Sprite(g,"hero",hx-2,hy-6,36);
            Entity near=Nearby();
            if(near!=null){string label="E  "+near.Name;float width=Math.Min(350,g.MeasureString(label,F(14,true)).Width+22);float lx=Math.Max(26,Math.Min(664-width,hx-18));float ly=Math.Max(128,hy-31);Fill(g,Color.FromArgb(225,13,24,34),lx,ly,width,25);Outline(g,teal,lx,ly,width,25);TextAt(g,label,lx+7,ly+2,14,ink,true);}
            Box(g,688,126,312,448);TextAt(g,"PARTY",705,141,13,muted,true);TextAt(g,"2 anggota",908,140,13,muted);
            for(int i=0;i<state.Party.Count;i++)DrawMember(g,state.Party[i],704,167+i*103,280,96,false);
            Fill(g,border,704,376,280,1);TextAt(g,"MISI UTAMA",705,391,13,gold,true);
            Wrapped(g,state.Objective,new RectangleF(705,416,278,66),18,ink,true);
            TextAt(g,"GOLD",705,492,12,muted,true);TextAt(g,state.Gold.ToString()+" G",705,511,24,gold,true);
            TextAt(g,"POTION / ETHER",840,492,12,muted,true);TextAt(g,state.Potions+"  /  "+state.Ethers,841,511,24,teal,true);
            Fill(g,panel,24,590,976,110);Outline(g,border,24,590,976,110);
            Wrapped(g,string.IsNullOrEmpty(notice)?"WASD / panah untuk berjalan. Dekati karakter atau portal, lalu tekan E.":notice,new RectangleF(38,601,948,37),16,ink);
            Button(g,"[I] Inventaris",38,650,180,36,()=>screen=Screen.Inventory);
            Button(g,"[F5] Simpan",230,650,170,36,()=>SaveGame(true));
            Button(g,"[F9] Muat",412,650,170,36,ConfirmLoad);
            Button(g,"[Esc] Menu",594,650,170,36,()=>screen=Screen.Pause);
            TextAt(g,"WASD  /  E",841,659,14,muted,true);
        }
        private void DrawMember(Graphics g,HeroState h,float x,float y,float w,float height,bool active)
        {
            Fill(g,active?Color.FromArgb(36,63,68):Color.FromArgb(20,32,43),x,y,w,height);Outline(g,active?teal:border,x,y,w,height);
            Sprite(g,h.Sprite,x+4,y+8,61);TextAt(g,h.Name+"  Lv."+h.Level,x+69,y+5,17,ink,true);TextAt(g,h.Job,x+69,y+28,12,muted);
            float bx=x+69,bw=w-81;
            TextAt(g,"HP  "+h.HP+"/"+h.MaxHP,bx,y+45,12,ink);Bar(g,h.HP,h.MaxHP,bx,y+61,bw,6,h.Alive?teal:red);
            TextAt(g,"MP  "+h.MP+"/"+h.MaxMP,bx,y+69,12,muted);Bar(g,h.MP,h.MaxMP,bx,y+85,bw,5,Color.FromArgb(144,151,231));
        }
        private void DrawBattle(Graphics g)
        {
            TextAt(g,enemy.Enemy.Boss?"BOSS ENCOUNTER":"BATTLE  /  TURN-BASED",24,18,14,gold,true);TextAt(g,enemy.Name,24,41,29,ink,true);TextAt(g,World.Maps[state.Map].Name,757,37,20,muted);
            art.Draw(g,state.Map==2?"battleruins":"battleforest",new RectangleF(24,84,976,350));Outline(g,border,24,84,976,350);
            float bob=(float)Math.Sin(frame*0.15)*3;
            using(var b=new SolidBrush(Color.FromArgb(125,10,20,24))){g.FillEllipse(b,83,349,180,21);g.FillEllipse(b,270,349,180,21);g.FillEllipse(b,680,349,225,25);}
            for(int i=0;i<state.Party.Count;i++){
                HeroState h=state.Party[i];float x=80+i*190;
                Sprite(g,h.Sprite,x,187+(h.Alive&&currentHero==i?bob:12),185);
                if(!h.Alive){Fill(g,Color.FromArgb(150,15,22,32),x+18,206,150,148);TextAt(g,"KO",x+65,272,25,red,true);}
                if(i==currentHero&&h.Alive){TextAt(g,"TURN",x+68,157,15,teal,true);Fill(g,teal,x+50,376,84,3);}
            }
            float es=enemy.Enemy.Boss?250:190;Sprite(g,enemy.Sprite,792-es/2,360-es+bob,es);
            Fill(g,Color.FromArgb(210,15,24,37),635,102,340,56);TextAt(g,enemy.Name,647,108,18,ink,true);TextAt(g,enemyHP+" / "+enemy.Enemy.HP+" HP",840,111,13,muted);Bar(g,enemyHP,enemy.Enemy.HP,648,140,314,9,red);
            for(int i=0;i<2;i++)DrawMember(g,state.Party[i],24+i*302,446,289,96,currentHero==i);
            Box(g,628,446,372,96);TextAt(g,"BATTLE LOG",640,452,11,gold,true);
            string log=string.Join("\n",battleLog.Skip(Math.Max(0,battleLog.Count-3)));Wrapped(g,log,new RectangleF(640,470,347,68),13,ink);
            Box(g,24,555,976,145);HeroState active=state.Party[currentHero];TextAt(g,"GILIRAN  /  "+active.Name.ToUpperInvariant(),38,564,14,teal,true);
            Button(g,"[1] Serang",38,592,295,43,()=>BattleAction(1),true);
            Button(g,currentHero==0?"[2] Tebasan (5 MP)":"[2] Api Aether (6 MP)",346,592,320,43,()=>BattleAction(2));
            Button(g,"[3] Potion ("+state.Potions+")",679,592,307,43,()=>BattleAction(3));
            Button(g,"[4] Bertahan",38,644,295,43,()=>BattleAction(4));
            Button(g,"[5] Ether ("+state.Ethers+")",346,644,320,43,()=>BattleAction(5));
            Button(g,"[6] Kabur",679,644,307,43,()=>BattleAction(6),false,!enemy.Enemy.Boss);
        }
        private void DrawOverlay(Graphics g)
        {
            Fill(g,Color.FromArgb(185,7,13,23),0,0,W,H);float x=176,y=151,w=672,h=418;
            Box(g,x,y,w,h);Fill(g,teal,x,y,w,3);TextAt(g,"AETHERBOUND  /  "+(screen==Screen.Inventory?"INVENTARIS":screen==Screen.Shop?"TOKO":screen==Screen.Pause?"MENU":"CERITA"),x+26,y+19,13,teal,true);
            if(screen==Screen.Dialog){TextAt(g,dialogTitle,x+26,y+54,30,ink,true);Wrapped(g,dialogBody,new RectangleF(x+26,y+108,w-52,224),20,ink);Button(g,"[Enter / E]  Lanjut",x+26,y+h-70,w-52,44,()=>screen=Screen.World,true);}
            else if(screen==Screen.Inventory){TextAt(g,"Tas Petualang",x+26,y+47,30,ink,true);TextAt(g,state.Gold+" G",x+w-160,y+54,24,gold,true);TextAt(g,"Potion +45 HP  |  Ether +20 MP",x+26,y+96,16,muted);for(int i=0;i<2;i++){int id=i;HeroState hero=state.Party[i];float rowY=y+137+i*99;DrawMember(g,hero,x+26,rowY,284,96,false);Button(g,"Potion ("+state.Potions+")",x+322,rowY+8,150,35,()=>UseItem(id,false),false,state.Potions>0&&hero.Alive&&hero.HP<hero.MaxHP);Button(g,"Ether ("+state.Ethers+")",x+484,rowY+8,150,35,()=>UseItem(id,true),false,state.Ethers>0&&hero.Alive&&hero.MP<hero.MaxMP);} Button(g,"[Esc / I] Tutup",x+26,y+h-60,w-52,38,()=>screen=Screen.World);}
            else if(screen==Screen.Shop){TextAt(g,"Toko Mira",x+26,y+50,30,ink,true);TextAt(g,state.Gold+" G",x+w-160,y+55,24,gold,true);Wrapped(g,"Siapkan bekal sebelum menghadapi Guardian. Barang akan langsung masuk ke tas.",new RectangleF(x+26,y+103,w-52,60),17,muted);TextAt(g,"Potion  /  45 HP",x+26,y+178,19,ink,true);TextAt(g,"12 G  |  Tas: "+state.Potions,x+26,y+208,15,muted);Button(g,"Beli Potion",x+435,y+178,211,44,()=>Buy(false),true,state.Gold>=12);TextAt(g,"Ether  /  20 MP",x+26,y+249,19,ink,true);TextAt(g,"15 G  |  Tas: "+state.Ethers,x+26,y+279,15,muted);Button(g,"Beli Ether",x+435,y+249,211,44,()=>Buy(true),true,state.Gold>=15);Button(g,"[Esc] Kembali",x+26,y+h-60,w-52,38,()=>screen=Screen.World);}
            else if(screen==Screen.Pause){TextAt(g,"Petualangan dijeda",x+26,y+54,30,ink,true);Wrapped(g,state.Objective,new RectangleF(x+26,y+105,w-52,45),17,muted);Button(g,"Lanjutkan permainan",x+26,y+162,w-52,45,()=>screen=Screen.World,true);Button(g,"Simpan permainan",x+26,y+219,w-52,45,()=>{SaveGame(true);screen=Screen.World;});Button(g,"Muat penyimpanan terakhir",x+26,y+276,w-52,45,ConfirmLoad,false,SaveStore.Exists);Button(g,"Simpan & kembali ke judul",x+26,y+333,w-52,45,()=>{if(SaveGame(false))screen=Screen.Title;});}
            else if(screen==Screen.Victory){Sprite(g,"crystal",x+w-131,y+46,90);TextAt(g,"Kristal telah kembali!",x+26,y+52,29,gold,true);Wrapped(g,"Guardian Aether telah dikalahkan. Raka dan Lyra mengembalikan cahaya bagi Luminara.\n\nMisi utama selesai. Kamu masih bisa menjelajahi dunia, menemui Tetua Ardan, atau menyimpan petualangan.",new RectangleF(x+26,y+120,w-52,205),19,ink);Button(g,"[Enter]  Lanjut eksplorasi",x+26,y+h-70,w-52,44,()=>screen=Screen.World,true);}
            else if(screen==Screen.Defeat){TextAt(g,"Party telah tumbang",x+26,y+53,30,red,true);Wrapped(g,"Nara membawamu kembali ke desa. HP dan MP dipulihkan, tetapi sebagian gold hilang. Persiapkan diri dan coba lagi.",new RectangleF(x+26,y+118,w-52,190),20,ink);Button(g,"[Enter]  Kembali ke desa",x+26,y+h-70,w-52,44,()=>screen=Screen.World,true);}
        }
        private void HandleMouse(object sender,MouseEventArgs e){if(e.Button!=MouseButtons.Left)return;PointF p=ToLogical(e.Location);Hit h=hits.LastOrDefault(a=>a.Rect.Contains(p));if(h!=null){h.Action();Invalidate();}}
        private void HandleKey(object sender,KeyEventArgs e)
        {
            Keys k=e.KeyCode;
            switch(screen){
                case Screen.Title: if(k==Keys.Enter)NewGame();else if(k==Keys.L&&SaveStore.Exists)LoadGame();else if(k==Keys.Escape)Close();break;
                case Screen.World:
                    if(k==Keys.W||k==Keys.Up)TryMove(0,-1);else if(k==Keys.S||k==Keys.Down)TryMove(0,1);else if(k==Keys.A||k==Keys.Left)TryMove(-1,0);else if(k==Keys.D||k==Keys.Right)TryMove(1,0);
                    else if(k==Keys.E||k==Keys.Enter)Interact();else if(k==Keys.I)screen=Screen.Inventory;else if(k==Keys.F5)SaveGame(true);else if(k==Keys.F9)ConfirmLoad();else if(k==Keys.Escape)screen=Screen.Pause;break;
                case Screen.Battle:
                    if((int)k>=(int)Keys.D1&&(int)k<=(int)Keys.D6)BattleAction((int)k-(int)Keys.D0);else if((int)k>=(int)Keys.NumPad1&&(int)k<=(int)Keys.NumPad6)BattleAction((int)k-(int)Keys.NumPad0);break;
                case Screen.Dialog:case Screen.Victory:case Screen.Defeat:if(k==Keys.Enter||k==Keys.E||k==Keys.Escape)screen=Screen.World;break;
                case Screen.Inventory:if(k==Keys.I||k==Keys.Escape)screen=Screen.World;break;
                case Screen.Shop:case Screen.Pause:if(k==Keys.Escape)screen=Screen.World;break;
            }
            e.Handled=true;e.SuppressKeyPress=true;Invalidate();
        }

        private void GameForm_Load(object sender, EventArgs e)
        {

        }

        private void NewGame(){if(SaveStore.Exists&&MessageBox.Show(this,"Mulai baru? Save lama akan ditimpa.","Petualangan Baru",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;state=GameState.NewGame();screen=Screen.World;notice="Temui Tetua Ardan (ikon !) untuk memulai misi. Gerak: WASD atau panah.";SaveGame(false);}
        private bool SaveGame(bool show){if(state==null||screen==Screen.Battle)return false;try{SaveStore.Save(state);if(show)notice="Permainan berhasil disimpan.";return true;}catch(Exception ex){notice="Gagal menyimpan: "+ex.Message;if(show)MessageBox.Show(this,notice,"Save",MessageBoxButtons.OK,MessageBoxIcon.Warning);return false;}}
        private void LoadGame(){try{state=SaveStore.Load();screen=Screen.World;notice="Petualangan berhasil dimuat.";}catch(Exception ex){MessageBox.Show(this,"Save tidak dapat dimuat: "+ex.Message,"Load",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
        private void ConfirmLoad(){if(!SaveStore.Exists){notice="Belum ada file penyimpanan.";return;}if(MessageBox.Show(this,"Muat penyimpanan terakhir? Kemajuan yang belum disimpan akan hilang.","Muat Game",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)LoadGame();}
        private Entity Nearby(){return World.Maps[state.Map].Visible(state).Where(e=>Math.Abs(e.X-state.X)+Math.Abs(e.Y-state.Y)<=1).OrderBy(e=>Math.Abs(e.X-state.X)+Math.Abs(e.Y-state.Y)).FirstOrDefault();}
        private void TryMove(int dx,int dy){if(Clock<nextMove)return;nextMove=Clock+90;int x=state.X+dx,y=state.Y+dy;WorldMap map=World.Maps[state.Map];if(!map.Walkable(x,y))return;Entity e=map.Visible(state).FirstOrDefault(a=>a.X==x&&a.Y==y);if(e!=null){if(e.Kind==EntityKind.Enemy||e.Kind==EntityKind.Gate||e.Kind==EntityKind.Chest)Activate(e);else notice="Tekan E untuk berbicara dengan "+e.Name+".";return;}state.X=x;state.Y=y;}
        private void Interact(){Entity e=Nearby();if(e!=null)Activate(e);else notice="Tidak ada objek di dekatmu. Dekati NPC, peti, monster, atau portal.";}
        private void Dialog(string title,string body){dialogTitle=title;dialogBody=body;screen=Screen.Dialog;}
        private void Activate(Entity e)
        {
            switch(e.Kind){
                case EntityKind.NPC:
                    if(state.CrystalRecovered)Dialog(e.Name,"Kalian telah menyelamatkan Luminara. Terima kasih, Raka dan Lyra!");
                    else if(!state.QuestAccepted){state.QuestAccepted=true;Dialog(e.Name,"Kristal Aether dicuri oleh Guardian kuno. Kalahkan tiga monster di Hutan Bisik untuk membuka jalan ke Reruntuhan Bulan.\n\nMira menjual ramuan, dan Nara dapat memulihkan party secara gratis.");SaveGame(false);}
                    else Dialog(e.Name,state.Objective+" Jangan lupa beristirahat bersama Nara jika HP atau MP mulai habis.");break;
                case EntityKind.Shop:screen=Screen.Shop;break;
                case EntityKind.Healer:state.HealAll();Dialog(e.Name,"Beristirahatlah sejenak. Semua HP dan MP dipulihkan. Anggota party yang tumbang kembali bangkit.");SaveGame(false);break;
                case EntityKind.Chest:state.Opened.Add(e.Id);state.Gold+=30;state.Potions+=2;state.Ethers++;Dialog(e.Name,"Kamu menemukan 30 gold, 2 Potion, dan 1 Ether!");SaveGame(false);break;
                case EntityKind.Gate:
                    if(e.TargetMap==1&&state.Map==0&&!state.QuestAccepted){Dialog("Gerbang Hutan","Temui Tetua Ardan terlebih dahulu untuk menerima misi utama.");break;}
                    if(e.TargetMap==2&&state.ForestWins<3){Dialog("Gerbang Reruntuhan","Segel belum terbuka. Kalahkan minimal 3 monster hutan ("+state.ForestWins+"/3).");break;}
                    state.Map=e.TargetMap;state.X=e.TargetX;state.Y=e.TargetY;notice="Memasuki "+World.Maps[state.Map].Name+".";SaveGame(false);break;
                case EntityKind.Enemy:StartBattle(e);break;
            }
        }
        private void Buy(bool ether){int price=ether?15:12;if(state.Gold<price)return;state.Gold-=price;if(ether)state.Ethers++;else state.Potions++;notice="Pembelian berhasil.";SaveGame(false);}
        private bool UseItem(int index,bool ether){HeroState h=state.Party[index];if(!h.Alive)return false;if(ether){if(state.Ethers<=0||h.MP==h.MaxMP)return false;state.Ethers--;h.MP=Math.Min(h.MaxMP,h.MP+20);}else{if(state.Potions<=0||h.HP==h.MaxHP)return false;state.Potions--;h.HP=Math.Min(h.MaxHP,h.HP+45);}notice=(ether?"Ether":"Potion")+" digunakan untuk "+h.Name+".";if(screen!=Screen.Battle)SaveGame(false);return true;}
        private void StartBattle(Entity e){enemy=e;enemyHP=e.Enemy.HP;currentHero=state.Party.FindIndex(h=>h.Alive);if(currentHero<0){RecoverDefeat();return;}defending=new bool[2];battleLog.Clear();Log("Musuh muncul: "+e.Name+"!");screen=Screen.Battle;nextAction=Clock+300;}
        private void Log(string s){battleLog.Add(s);if(battleLog.Count>30)battleLog.RemoveAt(0);}
        private void BattleAction(int action)
        {
            if(screen!=Screen.Battle||Clock<nextAction)return;HeroState h=state.Party[currentHero];bool used=true;int damage=0;nextAction=Clock+300;
            switch(action){
                case 1:damage=Math.Max(1,h.Attack+rng.Next(-2,4)-enemy.Enemy.Defense);Log(h.Name+" menyerang: "+damage+" damage.");break;
                case 2:int cost=currentHero==0?5:6;if(h.MP<cost){Log("MP tidak cukup.");used=false;break;}h.MP-=cost;damage=Math.Max(1,h.Attack+(currentHero==0?13:17)+rng.Next(0,5)-enemy.Enemy.Defense/2);Log(h.Name+" menggunakan skill: "+damage+" damage.");break;
                case 3:if(!UseItem(currentHero,false)){Log("Potion kosong atau HP penuh.");used=false;}else Log(h.Name+" meminum Potion.");break;
                case 4:defending[currentHero]=true;Log(h.Name+" bersiap bertahan.");break;
                case 5:if(!UseItem(currentHero,true)){Log("Ether kosong atau MP penuh.");used=false;}else Log(h.Name+" meminum Ether.");break;
                case 6:if(enemy.Enemy.Boss){Log("Tidak bisa kabur dari boss.");return;}if(rng.Next(100)<70){screen=Screen.World;notice="Party berhasil kabur!";return;}Log("Gagal kabur!");break;
                default:return;
            }
            if(!used)return;enemyHP=Math.Max(0,enemyHP-damage);if(enemyHP==0){FinishBattle();return;}
            int next=-1;for(int i=currentHero+1;i<state.Party.Count;i++)if(state.Party[i].Alive){next=i;break;}
            if(next>=0){currentHero=next;return;}
            EnemyTurn();if(screen==Screen.Battle)currentHero=state.Party.FindIndex(a=>a.Alive);
        }
        private void EnemyTurn()
        {
            List<int> living=Enumerable.Range(0,2).Where(i=>state.Party[i].Alive).ToList();int id=living[rng.Next(living.Count)];HeroState h=state.Party[id];int dmg=Math.Max(1,enemy.Enemy.Attack+rng.Next(-2,4)-h.Defense);if(defending[id])dmg=Math.Max(1,dmg/2);h.HP=Math.Max(0,h.HP-dmg);Log(enemy.Name+" menyerang "+h.Name+": "+dmg+".");if(!h.Alive)Log(h.Name+" tumbang!");defending=new bool[2];if(!state.Party.Any(a=>a.Alive))RecoverDefeat();
        }
        private void FinishBattle(){state.Defeated.Add(enemy.Id);state.Gold+=enemy.Enemy.Gold;string levels="";foreach(HeroState h in state.Party)levels+=h.GainXP(enemy.Enemy.XP);if(enemy.Enemy.Boss){state.CrystalRecovered=true;screen=Screen.Victory;notice="Misi utama selesai!";}else {Dialog("Kemenangan!",enemy.Name+" telah dikalahkan.\n\n+"+enemy.Enemy.XP+" XP per anggota party  /  +"+enemy.Enemy.Gold+" Gold."+levels+"\n\n"+state.Objective);notice="Pertarungan selesai.";}SaveGame(false);}
        private void RecoverDefeat(){state.Gold/=2;state.Map=0;state.X=4;state.Y=8;state.HealAll();screen=Screen.Defeat;notice="Party dipulihkan di Desa Luminara.";SaveGame(false);}
    }
}
