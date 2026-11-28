using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;

namespace Aetherbound
{
    internal sealed class Art : IDisposable
    {
        private readonly Dictionary<string,Bitmap> images=new Dictionary<string,Bitmap>();
        public Bitmap Image(string name) {
            Bitmap img;
            if(!images.TryGetValue(name,out img)) {
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Aetherbound.Assets."+name+".png")) {
                    if(stream==null) throw new InvalidOperationException("Aset tidak ditemukan: "+name);
                    using(var decoded=new Bitmap(stream)) img=new Bitmap(decoded);
                }
                images.Add(name,img);
            }
            return img;
        }
        public void Draw(Graphics g,string name,RectangleF dest) { var old=g.InterpolationMode; var offset=g.PixelOffsetMode; g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(Image(name),dest);g.InterpolationMode=old;g.PixelOffsetMode=offset; }
        public void Dispose() { foreach(var img in images.Values) img.Dispose();images.Clear(); }
    }
}
